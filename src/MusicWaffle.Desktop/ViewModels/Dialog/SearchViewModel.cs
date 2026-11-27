using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Core.Database.Library;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Core.Search;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services.App;
using MusicWaffle.Desktop.Services.GUI;
using MusicWaffle.Desktop.Services.Library;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.ViewModels.Dialog;

/// <summary>
/// Search window: the typed query, the query builder, the results and what can be done with them.
/// Searches the database copy (snapshot) taken when the window opened, not the live library: "Refresh" takes a new one
/// </summary>
internal partial class SearchViewModel : ViewModelBase, IDisposable
{
    public SearchTarget Target => (SearchTarget)Math.Clamp(TargetIndex, 0, 2);
    
    /// <summary>
    /// Field names of the current target (for the help panel)
    /// </summary>
    public string FieldsText => string.Join(", ", GetFieldNames(Target).Append("type"));
    
    /// <summary>
    /// "Add condition" works while the builder has room: when it does not, the button is off and its hint is on
    /// </summary>
    public bool CanAddCondition => Conditions.Count < MaxConditions;
    
    public ObservableCollection<SearchConditionViewModel> Conditions { get; } = [];
    public IReadOnlyList<string> TargetLabels { get; }
    public IReadOnlyList<SearchHelpItem> Syntax { get; }
    public IReadOnlyList<SearchHelpItem> Examples { get; }
    public SearchOptions Options { get; }
    
    [ObservableProperty] private string _queryText = string.Empty;
    [ObservableProperty] private int _targetIndex = 0;
    [ObservableProperty] private IReadOnlyList<IMediaItem> _rows = [];
    [ObservableProperty] private SearchTarget _rowsTarget = SearchTarget.Track;
    [ObservableProperty] private string _statusText = string.Empty;
    [ObservableProperty] private bool _hasError = false;
    [ObservableProperty] private bool _isBuilderOpen = false;
    [ObservableProperty] private bool _isHelpOpen = false;
    
    /// <summary>
    /// Pause after the last typed character before the search starts
    /// </summary>
    private const int TypingDelayMs = 250;
    
    /// <summary>
    /// The builder holds this many rows at most: a longer query is written in the text
    /// </summary>
    private const int MaxConditions = 9;
    
    private readonly string _playlistsDirectory;
    private SearchSnapshot _snapshot;
    private CancellationTokenSource? _cts = null;
    private IReadOnlyList<SearchBuilderField> _builderFields;
    
    /// <summary>
    /// The target switch follows a "type:" typed in the text: not a click, so no new search
    /// </summary>
    private bool _syncing = false;
    
    public SearchViewModel(SettingsService settingsService, string? initialText)
    {
        _playlistsDirectory = settingsService.Live.General.PlaylistsDirectory;
        _snapshot = new SearchSnapshot(_playlistsDirectory);
        Options = SearchOptionsService.Create(settingsService.Live.General.LocaleCode);
        TargetLabels =
        [
            LocalizationManager.Instance["Search_Target_Track"],
            LocalizationManager.Instance["Search_Target_Station"],
            LocalizationManager.Instance["Search_Target_Playlist"]
        ];
        Syntax = CreateSyntax();
        Examples = CreateExamples();
        _builderFields = CreateBuilderFields();
        _statusText = LocalizationManager.Instance["Search_Status_Idle"];
        
        // the first search of a target waits for the database: read it while the window opens
        var target = Target;
        var snapshot = _snapshot;
        _ = Task.Run(() => snapshot.Load(target));
        
        if (!string.IsNullOrWhiteSpace(initialText))
        {
            _queryText = initialText;
            SearchNow();
        }
        
        // add, remove and "clear" (a target switch) all pass here
        Conditions.CollectionChanged += (_, _) => OnPropertyChanged(nameof(CanAddCondition));
    }
    
    partial void OnQueryTextChanged(string value)
    {
        _ = RunAsync(TypingDelayMs);
    }
    
    partial void OnTargetIndexChanged(int value)
    {
        // the builder rows were made of the fields of the previous target. The text stays as typed
        Conditions.Clear();
        _builderFields = CreateBuilderFields();
        OnPropertyChanged(nameof(Target));
        OnPropertyChanged(nameof(FieldsText));
        
        if (!_syncing)
        {
            // the switch was clicked: it wins over "type:" typed in the text
            QueryText = TypeTokenRegex().Replace(QueryText, string.Empty).Trim();
            SearchNow();
        }
    }
    
    [GeneratedRegex(@"\btype:\S*\s*", RegexOptions.IgnoreCase)]
    private static partial Regex TypeTokenRegex();
    
    public void SearchNow()
    {
        _ = RunAsync(0);
    }
    
    public void Dispose()
    {
        _cts?.Cancel();
    }
    
    public async Task PlayAsync(IReadOnlyList<IMediaItem> items)
    {
        try
        {
            switch (items.FirstOrDefault())
            {
                case null:
                    break;
                case Playlist playlist:
                    await PlayPlaylistAsync(playlist);
                    break;
                case RadioStation station:
                    WeakReferenceMessenger.Default.Send(new Messages.QueueRequest(station, TableAction.PlayNow));
                    break;
                default:
                    var tracks = await OpenTracksAsync(items);
                    if (tracks.Count == 1)
                    {
                        WeakReferenceMessenger.Default.Send(new Messages.QueueRequest(tracks[0], TableAction.PlayNow));
                    }
                    else
                    {
                        if (tracks.Count > 1)
                        {
                            WeakReferenceMessenger.Default.Send(new Messages.QueueRebuildRequest(tracks, tracks[0]));
                        }
                    }
                    break;
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[SearchViewModel] Failed to play, ex: '{ex.Message}'");
        }
    }
    
    /// <summary>
    /// Tracks only (stations and playlists are not queue items)
    /// </summary>
    public async Task AddAsync(IReadOnlyList<IMediaItem> items, TableAction action)
    {
        try
        {
            var tracks = await OpenTracksAsync(items);
            
            // 'AddNext' puts every item right after the active one: sending in reverse keeps the order of the list
            var ordered = action == TableAction.AddNext 
                ? tracks.AsEnumerable().Reverse() 
                : tracks;
            foreach (var track in ordered)
            {
                WeakReferenceMessenger.Default.Send(new Messages.QueueRequest(track, action));
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[SearchViewModel] Failed to add to the queue, ex: '{ex.Message}'");
        }
    }
    
    /// <summary>
    /// Shows the item in the main window: a track in its folder, a station in the radio list
    /// </summary>
    public async Task LocateAsync(IMediaItem item)
    {
        try
        {
            if (item is RadioStation)
            {
                WeakReferenceMessenger.Default.Send(new Messages.LocateRequest(item));
            }
            else
            {
                var tracks = await OpenTracksAsync([item]);
                if (tracks.Count > 0)
                {
                    WeakReferenceMessenger.Default.Send(new Messages.LocateRequest(tracks[0]));
                }
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[SearchViewModel] Failed to locate '{item.Location}', ex: '{ex.Message}'");
        }
    }
    
    /// <summary>
    /// Copies of the tracks for the property editor: it edits copies and hands them back on save
    /// </summary>
    public async Task<List<Track>> OpenCopiesAsync(IReadOnlyList<IMediaItem> items)
    {
        try
        {
            var tracks = await OpenTracksAsync(items);
            
            // every copy re-reads its file: off the UI thread
            return await Task.Run(() => tracks.Where(IsEditable).Select(x => x.Clone()).ToList());
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[SearchViewModel] Failed to open the tracks, ex: '{ex.Message}'");
            return [];
        }
    }
    
    /// <summary>
    /// Marks the tracks as favorite (or not) in the database and in the snapshot rows, so the next search sees it
    /// </summary>
    public async Task SetFavoriteAsync(IReadOnlyList<IMediaItem> items, bool value)
    {
        try
        {
            var tracks = items.OfType<LibraryTrack>().ToList();
            var paths = tracks.Select(x => x.Location).ToList();
            
            await Task.Run(() => LibraryManager.Instance.SetFavorites(paths, value));
            
            // the snapshot rows are the very objects shown in the table
            foreach (var track in tracks)
            {
                track.IsFavorite = value;
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[SearchViewModel] Failed to change favorites, ex: '{ex.Message}'");
        }
    }
    
    [RelayCommand]
    private void AddCondition()
    {
        var row = new SearchConditionViewModel(_builderFields, RemoveCondition)
        {
            IsFirst = Conditions.Count == 0
        };
        row.Changed += RebuildQuery;
        Conditions.Add(row);
    }
    
    [RelayCommand]
    private void Refresh()
    {
        // a new copy of the library: changes made after the window opened become visible
        _snapshot = new SearchSnapshot(_playlistsDirectory);
        SearchNow();
    }
    
    private void RemoveCondition(SearchConditionViewModel row)
    {
        row.Changed -= RebuildQuery;
        Conditions.Remove(row);
        if (Conditions.Count > 0)
        {
            Conditions[0].IsFirst = true;
        }
        RebuildQuery();
    }
    
    /// <summary>
    /// The builder writes the query text. One way: text typed by hand is replaced on the next change of a row
    /// </summary>
    private void RebuildQuery()
    {
        var parts = Conditions
            .Select(x => (Part: x.ToQueryPart(), IsOr: x.IsOr))
            .Where(x => x.Part != null)
            .Select(x => (Part: x.Part!, IsOr: x.IsOr))
            .ToList();
        
        QueryText = SearchQueryBuilder.Join(parts);
    }
    
    private async Task RunAsync(int delayMs)
    {
        // typing: only the last pause is searched
        _cts?.Cancel();
        var cts = new CancellationTokenSource();
        _cts = cts;
        
        var text = QueryText;
        var target = Target;
        var snapshot = _snapshot;
        var options = Options;
        
        try
        {
            if (delayMs > 0)
            {
                await Task.Delay(delayMs, cts.Token);
            }
            
            if (!string.IsNullOrWhiteSpace(text) && !snapshot.IsLoaded(target))
            {
                HasError = false;
                StatusText = LocalizationManager.Instance["Search_Status_Loading"];
            }
            
            var result = await Task.Run(() => snapshot.Search(text, target, options, cts.Token), cts.Token);
            if (!cts.IsCancellationRequested)
            {
                Apply(result);
            }
        }
        catch (OperationCanceledException)
        {
            // a newer search took over
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[SearchViewModel] Search failed: '{ex.Message}'");
            if (!cts.IsCancellationRequested)
            {
                HasError = true;
                StatusText = LocalizationManager.Instance["Search_Status_LoadFailed"];
            }
        }
    }
    
    private void Apply(SearchResult result)
    {
        if (result.Target != Target)
        {
            // "type:station" typed in the text: the switch shows what is searched
            _syncing = true;
            TargetIndex = (int)result.Target;
            _syncing = false;
        }
        
        if (!result.IsValid)
        {
            // the list stays as it was: typing a query passes through many half-written states
            if (result.Target != RowsTarget)
            {
                Rows = [];
                RowsTarget = result.Target;
            }
            
            HasError = true;
            StatusText = Format(result.Errors[0]);
        }
        else
        {
            // columns are built when the target changes: they must be there before the rows
            Rows = [];
            RowsTarget = result.Target;
            Rows = result.Items;
            
            HasError = false;
            StatusText = result.IsEmpty
                ? LocalizationManager.Instance["Search_Status_Idle"]
                : $"{result.Items.Count} {LocalizationManager.Instance["Data_Item_s"]}";
        }
    }
    
    private async Task PlayPlaylistAsync(Playlist playlist)
    {
        // missing and unsupported files are skipped (they stay in the playlist file)
        var files = playlist.Entries
            .Select(x => new FileInfo(x.Location))
            .Where(x => x.Exists && SupportedFormats.Audio.Contains(x.Extension.ToLowerInvariant()))
            .ToArray();
        
        // reads every file: off the UI thread
        var tracks = await Task.Run(() => TrackManagerService.GetByLocations(files));
        if (tracks.Count > 0)
        {
            WeakReferenceMessenger.Default.Send(new Messages.QueueRebuildRequest(tracks, tracks[0]));
        }
    }
    
    /// <summary>
    /// Rows of the database -> tracks that can be played (reads the files). Files that are gone are skipped
    /// </summary>
    private async Task<List<Track>> OpenTracksAsync(IEnumerable<IMediaItem> items)
    {
        var locations = items.OfType<LibraryTrack>().Select(x => x.Location).ToArray();
        
        var opened = await Task.Run(() =>
        {
            var files = locations.Select(x => new FileInfo(x)).Where(x => x.Exists).ToArray();
            return (Tracks: TrackManagerService.GetByLocations(files), Missing: locations.Length - files.Length);
        });
        
        if (opened.Missing > 0)
        {
            HasError = false;
            StatusText = LocalizationManager.Instance["Search_Status_FileMissing"];
        }
        
        return opened.Tracks;
    }
    
    private IReadOnlyList<SearchBuilderField> CreateBuilderFields()
    {
        var fields = new List<SearchBuilderField>
        {
            new(null, SearchFieldKind.Text, LocalizationManager.Instance["Search_Field_AnyText"], string.Empty)
        };
        
        var schema = Target switch
        {
            SearchTarget.Station => SearchSchemas.Stations.Fields.Select(x => (x.Name, x.Kind, x.Example)),
            SearchTarget.Playlist => SearchSchemas.Playlists.Fields.Select(x => (x.Name, x.Kind, x.Example)),
            _ => SearchSchemas.Tracks.Fields.Select(x => (x.Name, x.Kind, x.Example))
        };
        
        // is: / has: are typed, not built
        fields.AddRange(schema
            .Where(x => x.Kind != SearchFieldKind.Flag)
            .Select(x => new SearchBuilderField(x.Name, x.Kind, SearchOptionsService.GetLabel(x.Name), x.Example)));
        
        return fields;
    }
    
    private IReadOnlyList<SearchHelpItem> CreateSyntax()
    {
        return
        [
            new SearchHelpItem("queen", "Search_Help_Words"),
            new SearchHelpItem("\"under pressure\"", "Search_Help_Phrase"),
            new SearchHelpItem("artist:queen", "Search_Help_Contains"),
            new SearchHelpItem("artist=Queen", "Search_Help_Is"),
            new SearchHelpItem("title like \"love*\"", "Search_Help_Like"),
            new SearchHelpItem("year>=1990", "Search_Help_Compare"),
            new SearchHelpItem("year:1980..1989", "Search_Help_Range"),
            new SearchHelpItem("rock OR pop", "Search_Help_Or"),
            new SearchHelpItem("NOT live  /  -live", "Search_Help_Not"),
            new SearchHelpItem("(rock OR pop) year>2000", "Search_Help_Brackets"),
            new SearchHelpItem("type:station", "Search_Help_Type"),
            new SearchHelpItem("is:favorite  has:lyrics", "Search_Help_Flags")
        ];
    }
    
    private IReadOnlyList<SearchHelpItem> CreateExamples()
    {
        return
        [
            new SearchHelpItem("queen", "Search_Example_Word", Use),
            new SearchHelpItem("artist:queen year<1980", "Search_Example_ArtistYear", Use),
            new SearchHelpItem("genre:rock rating>=4", "Search_Example_GenreRating", Use),
            new SearchHelpItem("(rock OR pop) year:1990..1999", "Search_Example_Decade", Use),
            new SearchHelpItem("duration>6:00", "Search_Example_Long", Use),
            new SearchHelpItem("size>10mb", "Search_Example_Large", Use),
            new SearchHelpItem("added>=2026-11-01 NOT is:favorite", "Search_Example_Recent", Use),
            new SearchHelpItem("lyrics:\"real life\"", "Search_Example_Lyrics", Use),
            new SearchHelpItem("type:station jazz", "Search_Example_Station", Use),
            new SearchHelpItem("type:playlist items>=30", "Search_Example_Playlist", Use)
        ];
        
        void Use(string text) => QueryText = text;
    }
    
    private static IEnumerable<string> GetFieldNames(SearchTarget target)
    {
        return target switch
        {
            SearchTarget.Station => SearchSchemas.Stations.Fields.Select(x => x.Name),
            SearchTarget.Playlist => SearchSchemas.Playlists.Fields.Select(x => x.Name),
            _ => SearchSchemas.Tracks.Fields.Select(x => x.Name)
        };
    }
    
    private static string Format(SearchError error)
    {
        // the localized text has no placeholders: the values go after it
        return error.Args.Count == 0
            ? LocalizationManager.Instance[error.Key]
            : $"{LocalizationManager.Instance[error.Key]} {string.Join(" ", error.Args)}";
    }
    
    private static bool IsEditable(Track track) => track is { Inaccessible: false, Data: not null, Lyrics: not null };
}
