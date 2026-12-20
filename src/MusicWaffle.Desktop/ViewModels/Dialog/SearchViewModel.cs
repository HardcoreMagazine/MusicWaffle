using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio;
using MusicWaffle.Core.Audio.Models.Playback;
using MusicWaffle.Core.Database.Library;
using MusicWaffle.Core.Database.Models;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Core.Search;
using MusicWaffle.Core.Search.Models;
using MusicWaffle.Core.Search.Models.Builder;
using MusicWaffle.Desktop.Models.Files;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services.App;
using MusicWaffle.Desktop.Services.Files;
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
    /// <summary>
    /// Rows went out of reach or came back (a drive was disconnected or connected)
    /// </summary>
    public event Action? AvailabilityChanged;
    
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
    
    /// <summary>
    /// Rows removed from the library in this window: the snapshot is a copy and still has them, so searches hide them
    /// </summary>
    private readonly HashSet<string> _removed = [];
    
    /// <summary>
    /// Locations of the rows shown whose file is out of reach: a track file, or a playlist file whose entries are all out of reach
    /// (read and changed on the UI thread only)
    /// </summary>
    private readonly HashSet<string> _unreachable = [];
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
        
        DriveMonitorService.Changed += OnDrivesChanged;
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
        DriveMonitorService.Changed -= OnDrivesChanged;
        _cts?.Cancel();
    }
    
    /// <summary>
    /// The file of the row (the files of the entries, for a playlist) is out of reach, its drive may be disconnected: the row is shown dimmed
    /// </summary>
    public bool IsUnreachable(IMediaItem item)
    {
        return _unreachable.Contains(item.Location);
    }
    
    /// <summary>
    /// Looks at the disk again for a row that was out of reach (its drive may be back). Returns false while the file is still out of reach
    /// </summary>
    public bool TryRestore(IMediaItem item)
    {
        if (_unreachable.Contains(item.Location) && !IsGone(item))
        {
            _unreachable.Remove(item.Location);
            AvailabilityChanged?.Invoke();
        }
        return !IsUnreachable(item);
    }
    
    /// <summary>
    /// Removes the track from the library (the file is not touched), from the table and from the queue
    /// </summary>
    public void RemoveFromLibrary(LibraryTrack track)
    {
        try
        {
            // the queue lets go of the track: when it was the active one, playback stops and nothing stays marked
            WeakReferenceMessenger.Default.Send(new Messages.ItemDeleted(track));
            TrackManagerService.Delete(track.Location);
            
            _removed.Add(track.Location);
            _unreachable.Remove(track.Location);
            Rows = Rows.Where(x => !ReferenceEquals(x, track)).ToList();
            StatusText = $"{Rows.Count} {LocalizationManager.Instance["Data_Item_s"]}";
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[SearchViewModel] Failed to remove '{track.Location}' from the library, ex: '{ex.Message}'");
        }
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
        // a new copy of the library: changes made after the window opened become visible (the removed rows are not in it)
        _removed.Clear();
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
        var parts = new List<SearchQueryPart>();
        foreach (var condition in Conditions)
        {
            var part = condition.ToQueryPart();
            if (part != null)
            {
                parts.Add(new SearchQueryPart(part, condition.IsOr));
            }
        }
        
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
                Apply(result, cts.Token);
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
    
    private void Apply(SearchResult result, CancellationToken token)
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
            var items = HideRemoved(result.Items);
            
            // columns are built when the target changes: they must be there before the rows
            Rows = [];
            RowsTarget = result.Target;
            Rows = items;
            
            HasError = false;
            StatusText = result.IsEmpty
                ? LocalizationManager.Instance["Search_Status_Idle"]
                : $"{items.Count} {LocalizationManager.Instance["Data_Item_s"]}";
            
            // the rows are shown first: the dimming follows when the disk has answered
            _ = CheckAvailabilityAsync(items, token);
        }
    }
    
    private IReadOnlyList<IMediaItem> HideRemoved(IReadOnlyList<IMediaItem> items)
    {
        if (_removed.Count == 0)
        {
            return items;
        }
        return items.Where(x => x is not LibraryTrack track || !_removed.Contains(track.Location)).ToList();
    }
    
    private async Task CheckAvailabilityAsync(IReadOnlyList<IMediaItem> items, CancellationToken token)
    {
        try
        {
            var locations = items.OfType<LibraryTrack>().Select(x => x.Location).ToList();
            
            // the entries are copied here: the lists belong to the UI thread, the files are looked at off it
            var playlists = items.OfType<Playlist>()
                .Select(x => new PlaylistFiles(x.Location, PlaylistManagerService.GetEntryLocations(x)))
                .ToList();
            
            // the disk is asked off the UI thread: a drive that is gone can answer slowly
            var gone = await Task.Run(() => FindMissing(locations, playlists, token), token);
            if (!token.IsCancellationRequested)
            {
                _unreachable.Clear();
                _unreachable.UnionWith(gone);
                AvailabilityChanged?.Invoke();
            }
        }
        catch (OperationCanceledException)
        {
            // a newer search took over
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[SearchViewModel] Failed to check the files of the rows: '{ex.Message}'");
        }
    }
    
    /// <summary>
    /// The track files that are not there, and the playlists none of whose files is there
    /// </summary>
    private static List<string> FindMissing(IEnumerable<string> locations, IEnumerable<PlaylistFiles> playlists, CancellationToken token)
    {
        var gone = new List<string>();
        foreach (var location in locations)
        {
            token.ThrowIfCancellationRequested();
            if (!DriveMonitorService.IsReachable(location))
            {
                gone.Add(location);
            }
        }
        foreach (var playlist in playlists)
        {
            token.ThrowIfCancellationRequested();
            if (PlaylistManagerService.IsOutOfReach(playlist.Files))
            {
                gone.Add(playlist.Location);
            }
        }
        return gone;
    }
    
    private static bool IsGone(IMediaItem item)
    {
        return item switch
        {
            LibraryTrack track => !DriveMonitorService.IsReachable(track.Location),
            Playlist playlist => PlaylistManagerService.IsOutOfReach(PlaylistManagerService.GetEntryLocations(playlist)),
            _ => false
        };
    }
    
    private void OnDrivesChanged(IReadOnlyList<string> mounts)
    {
        // the monitor runs on its own thread: the rows are touched on the UI one
        Dispatcher.UIThread.Post(() => _ = RefreshAvailabilityAsync(mounts));
    }
    
    private async Task RefreshAvailabilityAsync(IReadOnlyList<string> mounts)
    {
        try
        {
            // the rows that live on the drives that came or went (a playlist: the ones that hold a file there)
            var tracks = Rows.OfType<LibraryTrack>()
                .Select(x => x.Location)
                .Where(x => DriveMonitorService.IsOn(x, mounts))
                .ToList();
            var playlists = Rows.OfType<Playlist>()
                .Where(x => x.Entries.Any(entry => DriveMonitorService.IsOn(entry.Location, mounts)))
                .Select(x => new PlaylistFiles(x.Location, PlaylistManagerService.GetEntryLocations(x)))
                .ToList();
            
            if (tracks.Count > 0 || playlists.Count > 0)
            {
                var gone = await Task.Run(() => FindMissing(tracks, playlists, CancellationToken.None));
                _unreachable.ExceptWith(tracks);
                _unreachable.ExceptWith(playlists.Select(x => x.Location));
                _unreachable.UnionWith(gone);
                AvailabilityChanged?.Invoke();
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[SearchViewModel] Failed to refresh the availability of the rows: '{ex.Message}'");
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
        var missing = 0;
        
        var tracks = await Task.Run(() =>
        {
            var files = locations.Select(x => new FileInfo(x)).Where(x => x.Exists).ToArray();
            missing = locations.Length - files.Length;
            return TrackManagerService.GetByLocations(files);
        });
        
        if (missing > 0)
        {
            HasError = false;
            StatusText = LocalizationManager.Instance["Search_Status_FileMissing"];
        }
        
        return tracks;
    }
    
    private IReadOnlyList<SearchBuilderField> CreateBuilderFields()
    {
        var fields = new List<SearchBuilderField>
        {
            new(null, SearchFieldKind.Text, LocalizationManager.Instance["Search_Field_AnyText"], string.Empty)
        };
        
        switch (Target)
        {
            case SearchTarget.Station:
                AddBuilderFields(fields, SearchSchemas.Stations.Fields);
                break;
            case SearchTarget.Playlist:
                AddBuilderFields(fields, SearchSchemas.Playlists.Fields);
                break;
            default:
                AddBuilderFields(fields, SearchSchemas.Tracks.Fields);
                break;
        }
        
        return fields;
    }
    
    private static void AddBuilderFields<T>(List<SearchBuilderField> fields, IReadOnlyList<SearchField<T>> schema)
    {
        // the "is:" and "has:" filters are typed in the query text; the builder does not build them
        fields.AddRange(schema
            .Where(x => x.Kind != SearchFieldKind.Flag)
            .Select(x => new SearchBuilderField(x.Name, x.Kind, SearchOptionsService.GetLabel(x.Name), x.Example)));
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
