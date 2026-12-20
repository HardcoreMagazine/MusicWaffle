using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Models.Playback;
using MusicWaffle.Core.Database.Models;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.Settings;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services.App;
using MusicWaffle.Desktop.Services.Library;
using PlayerService = MusicWaffle.Desktop.Services.Playback.PlayerService;

namespace MusicWaffle.Desktop.ViewModels.Main.Body;

internal partial class BodyViewModel : ViewModelBase, 
    IRecipient<Messages.LocateRequest>, 
    IRecipient<Messages.RadioStationsChanged>,
    IRecipient<Messages.LibraryChanged>,
    IRecipient<Messages.FolderContentChanged>,
    IRecipient<Messages.RefreshRequested>,
    IRecipient<Messages.QueueRequest>,
    IRecipient<Messages.AlbumRatingChanged>,
    IRecipient<Messages.TrackMoved>
{
    public AppSettings.GUISettings GUISettings => SettingsService.Live.GUI;
    
    public NavigationViewModel Navigation { get; }
    public ContentTableViewModel ContentTable { get; }
    public QueueViewModel Queue { get; }
    
    private static readonly StringComparison SCM = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
    private SettingsService SettingsService { get; init; }
    private int _requestId = 0;
    private IMediaItem? _pendingLocate;
    
    public BodyViewModel(PlayerService playerService, SettingsService settingsService)
    {
        SettingsService = settingsService;
        
        Navigation = new NavigationViewModel(settingsService);
        ContentTable = new ContentTableViewModel(settingsService);
        Queue = new QueueViewModel(playerService, settingsService);
        Queue.StationOrder = ContentTable.GetStationOrder;
        
        Navigation.Navigated += OnNavigated;
        Navigation.Cleared += OnNavigationCleared;
        Navigation.Explorer.FilesLoaded += OnFilesLoaded;
        Queue.PropertyChanged += OnQueuePropertyChanged;
        
        WeakReferenceMessenger.Default.RegisterAll(this);
    }
    
    public void Receive(Messages.LocateRequest message)
    {
        _ = LocateAsync(message.Item);
    }
    
    public void Receive(Messages.RadioStationsChanged message)
    {
        // stations are listed under one target only: elsewhere there is nothing to refresh
        if (ContentTable.Target == NavigationTarget.OnlineRadio)
        {
            _ = ShowAsync(NavigationTarget.OnlineRadio, () => LoadRows(NavigationTarget.OnlineRadio), ++_requestId);
        }
    }
    
    public void Receive(Messages.LibraryChanged message)
    {
        // only the tables that can list a file that was just added: the others have nothing to refresh
        if (ContentTable.Target is { } target 
            && target is NavigationTarget.Music or NavigationTarget.RecentlyAdded or NavigationTarget.RecentlyModified)
        {
            _ = ShowAsync(target, () => LoadRows(target), ++_requestId);
        }
        else
        {
            // a folder lists the files on the disk: new ones can be in it
            if (ContentTable.Target == NavigationTarget.LocalComputer && Navigation.Explorer.SelectedNode is { } node)
            {
                Navigation.Explorer.Refresh(node.FullPath);
            }
        }
    }
    
    public void Receive(Messages.FolderContentChanged message)
    {
        // only when the table still shows a folder: another tab must not be replaced by a folder reload
        if (ContentTable.Target == NavigationTarget.LocalComputer)
        {
            Navigation.Explorer.Refresh(message.Directory);
        }
        else
        {
            if (ContentTable.Target == NavigationTarget.PlaylistExplorer)
            {
                // a playlist was saved while the playlist table is open
                _ = ShowAsync(NavigationTarget.PlaylistExplorer, () => LoadRows(NavigationTarget.PlaylistExplorer), ++_requestId);
            }
        }
    }
    
    public void Receive(Messages.RefreshRequested message)
    {
        // the table lists what lies on the disk: it is read again, as when the user leaves the folder and comes back
        if (ContentTable.Target == NavigationTarget.LocalComputer)
        {
            if (Navigation.Explorer.SelectedNode is { } node)
            {
                Navigation.Explorer.Refresh(node.FullPath);
            }
        }
        else
        {
            if (ContentTable.Target == NavigationTarget.PlaylistExplorer)
            {
                _ = ShowAsync(NavigationTarget.PlaylistExplorer, () => LoadRows(NavigationTarget.PlaylistExplorer), ++_requestId);
            }
        }
    }
    
    public void Receive(Messages.QueueRequest message)
    {
        // table rows of the same file follow the updated track and re-read its values
        if (message.Action == TableAction.UpdateItem && message.Item is Track updated)
        {
            foreach (var row in ContentTable.Rows)
            {
                if (row is Track track && string.Equals(track.Data?.Location, updated.Data?.Location, SCM))
                {
                    if (!ReferenceEquals(track, updated))
                    {
                        track.CopyFrom(updated);
                    }
                    track.RefreshData();
                }
            }
        }
    }
    
    public void Receive(Messages.AlbumRatingChanged message)
    {
        // rows on screen only: nothing is read from the database (an album can be hundreds of tracks)
        if (message.Track.Data is { } source)
        {
            foreach (var row in ContentTable.Rows)
            {
                if (row is Track track 
                    && track.Data != null 
                    && !ReferenceEquals(track, message.Track) 
                    && source.IsSameAlbum(track.Data))
                {
                    track.Data.AlbumRating = source.AlbumRating;
                    track.RefreshData();
                }
            }
        }
    }
    
    public void Receive(Messages.TrackMoved message)
    {
        // the library tables hold objects of their own: a row of the moved file follows it
        foreach (var row in ContentTable.Rows)
        {
            if (row is Track track
                && !ReferenceEquals(track, message.Track)
                && string.Equals(track.Data?.Location, message.OldLocation, SCM))
            {
                track.CopyFrom(message.Track);
            }
        }
    }
    
    private async Task LocateAsync(IMediaItem item)
    {
        try
        {
            switch (item)
            {
                case Track track:
                    // any local track is located at its source (the disk), whichever tab it came from
                    _pendingLocate = item;
                    var openFolder = Navigation.Explorer.SelectedNode;
                    if (!await Navigation.Explorer.TryLocateAsync(track))
                    {
                        _pendingLocate = null;
                    }
                    else
                    {
                        if (ReferenceEquals(openFolder, Navigation.Explorer.SelectedNode))
                        {
                            // folder was already open: no load follows, select right away
                            _pendingLocate = null;
                            ContentTable.Select(track);
                        }
                    }
                    break;
                case RadioStation station: // stations are listed under the OnlineRadio target
                    if (ContentTable.Target == NavigationTarget.OnlineRadio)
                    {
                        ContentTable.Select(station);
                    }
                    else
                    {
                        _pendingLocate = station; // selected as soon as the tab has loaded its rows
                        Navigation.RequestTarget(NavigationTarget.OnlineRadio);
                    }
                    break;
                default:
                    break;
            }
        }
        catch (Exception ex)
        {
            _pendingLocate = null;
            Log.Write(LogType.INFO, $"[BodyViewModel] Failed to locate '{item.Location}': '{ex.Message}'");
        }
    }
    
    private void OnNavigated(NavigationTarget target)
    {
        if (target != NavigationTarget.LocalComputer)
        {
            _ = ShowAsync(target, () => LoadRows(target), ++_requestId);
        }
    }
    
    private void OnNavigationCleared()
    {
        // nothing is open: a folder that is still being read must not fill the table afterwards
        _requestId++;
        _pendingLocate = null;
        ContentTable.Clear();
    }
    
    private void OnQueuePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // the table marks the row of the item the queue is on
        if (e.PropertyName == nameof(QueueViewModel.Active))
        {
            ContentTable.SetActiveItem(Queue.Active?.Item);
        }
    }
    
    private void OnFilesLoaded(FileInfo[] files)
    {
        // the folder is noted with the request: files dropped onto the table go into it
        var folder = Navigation.Explorer.SelectedNode?.FullPath;
        _ = ShowAsync(NavigationTarget.LocalComputer, () => TrackManagerService.GetByLocations(files), ++_requestId, folder);
    }
    
    private async Task ShowAsync(NavigationTarget target, Func<IReadOnlyList<IMediaItem>> load, int id, string? folder = null)
    {
        try
        {
            var rows = await Task.Run(load);
            if (id == _requestId)
            {
                var group = SettingsService.Live.GUI.ColumnGroups.FirstOrDefault(x => x.Target == target);
                ContentTable.SetContent(target, group, rows, folder);
                
                if (_pendingLocate != null)
                {
                    ContentTable.Select(_pendingLocate);
                    _pendingLocate = null;
                }
            }
            else
            {
                // a newer request took over: ignore this one
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[BodyViewModel] Failed to load content for '{target}': '{ex.Message}'");
        }
    }
    
    private IReadOnlyList<IMediaItem> LoadRows(NavigationTarget target)
    {
        return target switch
        {
            NavigationTarget.Music => TrackManagerService.GetAll(),
            NavigationTarget.PlaybackHistory => TrackManagerService.GetRecentlyPlayed(),
            NavigationTarget.RecentlyAdded => TrackManagerService.GetRecentlyAdded(),
            NavigationTarget.RecentlyModified => TrackManagerService.GetRecentlyModified(),
            NavigationTarget.MostPlayed => TrackManagerService.GetMostPlayed(),
            NavigationTarget.FavoriteMusic => TrackManagerService.GetFavorites(),
            NavigationTarget.OnlineRadio => RadioStationManagerService.GetAll(),
            NavigationTarget.PlaylistExplorer => PlaylistManagerService.GetAll(SettingsService.Live.General.PlaylistsDirectory),
            // NavigationTarget.Podcasts => expr,
            // NavigationTarget.Audiobooks => expr,
            // NavigationTarget.SoundCloudSearch => expr,
            // NavigationTarget.SpotifySearch => expr,
            _ => []
        };
    }
}