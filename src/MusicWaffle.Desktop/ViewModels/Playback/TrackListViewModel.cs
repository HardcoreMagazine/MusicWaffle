using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Models.TreeDataGrid;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Desktop.Models;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.ViewModels.Playback;

/// <summary>
/// Manages active album (folder)
/// </summary>
internal partial class TrackListViewModel : ObservableObject
{
    //TODO column settings:
    //Collections:
    //1) active columns
    //2) active columns width
    //3) available columns
    //Properties:
    //sortByColumn, ASC/DESC
    public FlatTreeDataGridSource<Track> MainTableData { get; private set; }
    public ObservableCollection<Track> ActiveAlbum { get; private set; } = new();
    
    public IEnumerable<Track> SortedActiveAlbum => MainTableData.Rows.Select(x=>(Track)x.Model);

    public string AlbumSuffix => ActiveAlbum.Count == 1 ? "" : "s";
    
    public string AlbumSizeTotal => BytesConverterService.BytesToNamedString(ActiveAlbum.Sum(x => x.Size));
    
    public string AlbumPlaytimeTotal => TimeConverterService.DoubleToTimeString(ActiveAlbum.Sum(track => track.Duration));

    private readonly int _sortColumnIndex;
    private readonly ListSortDirection _sortDirection;
    
    private static readonly GridLength StarWidth = new GridLength(1, GridUnitType.Star); // => 1*
    
    public TrackListViewModel()
    {
        _sortColumnIndex = 0;
        _sortDirection = ListSortDirection.Ascending;
        
        // initialize table on startup
        MainTableData = new FlatTreeDataGridSource<Track>(ActiveAlbum)
        {
            Columns =
            {
                new TextColumn<Track, string>(LocalizationManager.Instance["Filename"], t => t.Filename, StarWidth),
                new TextColumn<Track, string>(LocalizationManager.Instance["Title"], t => t.Title, StarWidth),
                new TextColumn<Track, string>(LocalizationManager.Instance["Artist"], t => t.Artist, StarWidth),
                new TextColumn<Track, string>(LocalizationManager.Instance["Album"], t => t.Album, StarWidth),
                new TextColumn<Track, string>(LocalizationManager.Instance["Time"], t 
                    => TimeConverterService.DoubleToTimeString(t.Duration), StarWidth),
                new TextColumn<Track, string>(LocalizationManager.Instance["Lyrics"], t => t.HasLyrics, StarWidth),
                new TextColumn<Track, int>(LocalizationManager.Instance["PlayCount"], t => t.PlayCount, StarWidth),
                new TextColumn<Track, string>(LocalizationManager.Instance["DateCreated"], t => t.DateCreated, StarWidth),
            }
        };
        // initialize default sort on startup
        MainTableData.SortBy(MainTableData.Columns[_sortColumnIndex], _sortDirection);
        
        // subscribe calculated properties to changes in ActiveAlbum
        ActiveAlbum.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(AlbumSizeTotal));
            OnPropertyChanged(nameof(AlbumPlaytimeTotal));
            OnPropertyChanged(nameof(AlbumSuffix));
        };
    }

    public void SetActiveTrack(Track track)
    {
        Dispatcher.UIThread.Post(() => 
        {
            var scm = OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            
            // deactivate old item
            var ica = ActiveAlbum.ToList().FindIndex(x => x.IsActive);
            if (ica >= 0)
            {
                ActiveAlbum[ica].IsActive = false;
            }
            // activate new item
            var ina = ActiveAlbum.ToList().FindIndex(x => string.Equals(x.FullPath, track.FullPath, scm));
            if (ina >= 0)
            {
                ActiveAlbum[ina].IsActive = true;
            }
        });
    }
    
    public void PopulateMainTable(List<Track> tracks)
    {
        // notify UI update
        Dispatcher.UIThread.Post(() =>
        {
            // properly clean up old stuff
            ActiveAlbum.Clear();
            
            // re-populate active album
            foreach (var track in tracks)
            {
                ActiveAlbum.Add(track);
            }
        });
        // no need to manually update the table, it's subscribed to ActiveAlbum
    }
}