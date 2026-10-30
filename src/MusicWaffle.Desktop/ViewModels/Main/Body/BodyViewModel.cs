using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Core.Database.Library;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services;

namespace MusicWaffle.Desktop.ViewModels.Main.Body;

internal partial class BodyViewModel : ViewModelBase, IRecipient<Messages.LocateRequest>
{
    public NavigationViewModel Navigation { get; }
    public ContentTableViewModel ContentTable { get; }
    public QueueViewModel Queue { get; }
    
    private int _requestId = 0;
    private IMediaItem? _pendingLocate;
    
    public BodyViewModel()
    {
        Navigation = new NavigationViewModel();
        ContentTable = new ContentTableViewModel();
        Queue = new QueueViewModel(); // empty for now
        
        Navigation.TargetSelected += OnTargetSelected;
        Navigation.Explorer.FilesLoaded += OnFilesLoaded;
        
        WeakReferenceMessenger.Default.RegisterAll(this);
    }
    
    public void Receive(Messages.LocateRequest message)
    {
        _ = LocateAsync(message.Item);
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
                    await Navigation.Explorer.TryLocateAsync(track);
                    break;
                case RadioStation: //NavigationTarget.OnlineRadio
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
    
    private void OnTargetSelected(NavigationTarget target)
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
                var columns = ColumnSets.Get(target);
                ContentTable.SetContent(target, columns, rows);
                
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
            // NavigationTarget.Podcasts => expr,
            // NavigationTarget.Audiobooks => expr,
            // NavigationTarget.OnlineRadio => expr,
            // NavigationTarget.PlaylistExplorer => expr,
            // NavigationTarget.SoundCloudSearch => expr,
            // NavigationTarget.SpotifySearch => expr,
            _ => []
        };
    }
}