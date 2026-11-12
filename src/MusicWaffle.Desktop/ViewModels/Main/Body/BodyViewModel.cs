using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Core.Database.Library;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.Settings;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services;

namespace MusicWaffle.Desktop.ViewModels.Main.Body;

internal partial class BodyViewModel : ViewModelBase, 
    IRecipient<Messages.LocateRequest>, 
    IRecipient<Messages.TrackTwoStageUpdate>,
    IRecipient<Messages.RadioStationsChanged>,
    IRecipient<Messages.FolderContentChanged>,
    IRecipient<Messages.QueueRequest>
{
    public NavigationViewModel Navigation { get; }
    public ContentTableViewModel ContentTable { get; }
    public QueueViewModel Queue { get; }
    public AppSettings.GUISettings GUISettings => SettingsService.Live.GUI;
    
    private SettingsService SettingsService { get; init; }
    private static readonly StringComparison SCM = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
    private int _requestId = 0;
    private IMediaItem? _pendingLocate;
    
    public BodyViewModel(PlayerService playerService, SettingsService settingsService)
    {
        SettingsService = settingsService;
        
        Navigation = new NavigationViewModel(settingsService);
        ContentTable = new ContentTableViewModel();
        Queue = new QueueViewModel(playerService, settingsService);
        
        Navigation.Navigated += OnNavigated;
        Navigation.Explorer.FilesLoaded += OnFilesLoaded;
        
        WeakReferenceMessenger.Default.RegisterAll(this);
    }
    
    public void Receive(Messages.LocateRequest message)
    {
        _ = LocateAsync(message.Item);
    }
    
    public void Receive(Messages.TrackTwoStageUpdate message)
    {
        // only 'update finished'
        if (!message.Begin)
        {
            // the saved instance is already up to date, other instances of the same file follow it
            foreach (var row in ContentTable.Rows)
            {
                SyncTrack(row, message.Track);
            }
            foreach (var queueItem in Queue.Items)
            {
                SyncTrack(queueItem.Item, message.Track);
            }
        }
        //TODO: low: this method has to be extended to cover for other IMediaItem objects later
        // BUT ONLY ITEMS SIMILAR TO 'Track' (e.g. audiobooks)
    }
    
    public void Receive(Messages.RadioStationsChanged message)
    {
        // stations are listed under one target only: elsewhere there is nothing to refresh
        if (ContentTable.Target == NavigationTarget.OnlineRadio)
        {
            _ = ShowAsync(NavigationTarget.OnlineRadio, () => LoadRows(NavigationTarget.OnlineRadio), ++_requestId);
        }
    }
    
    public void Receive(Messages.FolderContentChanged message)
    {
        // only when the table still shows a folder: another tab must not be replaced by a folder reload
        if (ContentTable.Target == NavigationTarget.LocalComputer)
        {
            Navigation.Explorer.Refresh(message.Directory);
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
    
    private static void SyncTrack(IMediaItem item, Track saved)
    {
        if (item is Track track && !ReferenceEquals(track, saved) && string.Equals(track.Data?.Location, saved.Data?.Location, SCM))
        {
            track.CopyFrom(saved);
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
                case RadioStation station: // NavigationTarget.OnlineRadio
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
    
    private void OnFilesLoaded(FileInfo[] files)
    {
        _ = ShowAsync(NavigationTarget.LocalComputer, () => LibraryTrackManagerService.GetByLocations(files), ++_requestId);
    }
    
    private async Task ShowAsync(NavigationTarget target, Func<IReadOnlyList<IMediaItem>> load, int id)
    {
        try
        {
            var rows = await Task.Run(load);
            if (id == _requestId)
            {
                var group = SettingsService.Live.GUI.ColumnGroups.FirstOrDefault(x => x.Target == target);
                ContentTable.SetContent(target, group, rows);
                
                if (_pendingLocate != null)
                {
                    ContentTable.Select(_pendingLocate);
                    _pendingLocate = null;
                }
            }
            else
            {
                // ignored / stale request
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[BodyViewModel] Failed to load content for '{target}': '{ex.Message}'");
        }
    }
    
    private static IReadOnlyList<IMediaItem> LoadRows(NavigationTarget target)
    {
        return target switch
        {
            NavigationTarget.Music => LibraryTrackManagerService.GetAll(),
            NavigationTarget.PlaybackHistory => LibraryTrackManagerService.GetRecentlyPlayed(),
            NavigationTarget.RecentlyAdded => LibraryTrackManagerService.GetRecentlyAdded(),
            NavigationTarget.RecentlyModified => LibraryTrackManagerService.GetRecentlyModified(),
            NavigationTarget.MostPlayed => LibraryTrackManagerService.GetMostPlayed(),
            NavigationTarget.OnlineRadio => RadioStationManagerService.GetAll(),
            // NavigationTarget.Podcasts => expr,
            // NavigationTarget.Audiobooks => expr,
            // NavigationTarget.PlaylistExplorer => expr,
            // NavigationTarget.SoundCloudSearch => expr,
            // NavigationTarget.SpotifySearch => expr,
            _ => []
        };
    }
}