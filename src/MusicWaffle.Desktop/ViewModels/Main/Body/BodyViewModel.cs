using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services;

namespace MusicWaffle.Desktop.ViewModels.Main.Body;

internal partial class BodyViewModel : ViewModelBase
{
    public NavigationViewModel Navigation { get; }
    public ContentTableViewModel ContentTable { get; }
    public QueueViewModel Queue { get; }
    
    private int _requestId = 0;
    
    public BodyViewModel()
    {
        Navigation = new NavigationViewModel();
        ContentTable = new ContentTableViewModel();
        Queue = new QueueViewModel(); // empty for now
        
        Navigation.TargetSelected += OnTargetSelected;
        Navigation.Explorer.FilesLoaded += OnFilesLoaded;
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