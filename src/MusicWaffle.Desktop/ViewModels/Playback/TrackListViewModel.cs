using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Models.TreeDataGrid;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Desktop.Models;
using MusicWaffle.Desktop.Services;

namespace MusicWaffle.Desktop.ViewModels.Playback;

/// <summary>
/// Manages active album (folder)
/// </summary>
internal partial class TrackListViewModel : ObservableObject
{
    //TODO column settings:
    //Collections:
    //2) active columns width
    public FlatTreeDataGridSource<Track> MainTableData { get; private set; }
    public ObservableCollection<Track> ActiveAlbum { get; private set; } = new();
    
    public IEnumerable<Track> SortedActiveAlbum => MainTableData.Rows.Select(x => (Track)x.Model);

    public string AlbumSuffix => ActiveAlbum.Count == 1 ? "" : "s";
    
    public string AlbumSizeTotal => BytesConverterService.BytesToNamedString(ActiveAlbum.Sum(x => x.Size));
    
    public string AlbumPlaytimeTotal => TimeConverterService.DoubleToTimeString(ActiveAlbum.Sum(track => track.Duration));

    private static readonly GridLength StarWidth = new GridLength(1, GridUnitType.Star); // => 1*
    
    private readonly AppSettingsService _appSettingsService;
    private AppSettings.GUISettings _guiSettings => _appSettingsService.Current.GUI;
    
    public TrackListViewModel(AppSettingsService appSettings)
    {
        _appSettingsService = appSettings;
        
        // initialize table on startup
        MainTableData = new FlatTreeDataGridSource<Track>(ActiveAlbum);
        
        // initialize last sort on startup
        BuildTableColumns(_guiSettings.ActiveColumns.ToList());
        
        RestoreSort();
        
        // subscribe calculated properties to changes in ActiveAlbum
        ActiveAlbum.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(AlbumSizeTotal));
            OnPropertyChanged(nameof(AlbumPlaytimeTotal));
            OnPropertyChanged(nameof(AlbumSuffix));
        };
    }

    public void SyncActiveTrack(Track track)
    {
        Dispatcher.UIThread.Post(() =>
        {
            foreach (var t in ActiveAlbum)
            {
                if (t.FullPath == track.FullPath)
                {
                    t.IsActive = true;
                }
                else
                {
                    t.IsActive = false;
                }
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
    
    private void OnColumnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(IColumn.SortDirection) && sender is IColumn<Track> column && column.SortDirection.HasValue)
        {
            var index = MainTableData.Columns.IndexOf(column);
            if (index >= 0 && index < _guiSettings.ActiveColumns.Count())
            {
                _appSettingsService.Current.GUI.TableSortColumn = _guiSettings.ActiveColumns[index];
                _appSettingsService.Current.GUI.TableSortDirection = column.SortDirection.Value;
            }
        }
    }
    
    [RelayCommand]
    private void MainTableCustomizeColumns(List<ColumnItem> newActive)
    {
        // we only need to check one collection - items don't just disappear from these lists
        if (!_appSettingsService.Current.GUI.ActiveColumns.Except(newActive).Any()) // if collection A contains all items of collection B
        {
            BuildTableColumns(newActive);
            RestoreSort();

            _appSettingsService.ApplyInterface(_appSettingsService.Current);
        }
    }
    
    private void RestoreSort()
    {
        if (_guiSettings.TableSortColumnIndex >= 0 && _guiSettings.TableSortColumnIndex < MainTableData.Columns.Count)
        {
            MainTableData.SortBy(MainTableData.Columns[_guiSettings.TableSortColumnIndex], _guiSettings.TableSortDirection);
        }
        else
        {
            // fallback
            _appSettingsService.Current.GUI.TableSortColumn = _guiSettings.ActiveColumns[0];
            _appSettingsService.Current.GUI.TableSortDirection = ListSortDirection.Ascending;
            
            MainTableData.SortBy(MainTableData.Columns[0], _guiSettings.TableSortDirection);
        }
    }
    
    private void BuildTableColumns(List<ColumnItem> columns)
    {
        if (MainTableData.Columns.Count > 0)
        {
            // unsubscribe existing listeners
            foreach (var ic in MainTableData.Columns)
            {
                if (ic is INotifyPropertyChanged cs)
                {
                    cs.PropertyChanged -= OnColumnPropertyChanged;
                }
            }
            MainTableData.Columns.Clear();
        }

        foreach (var ci in columns)
        {
            var column = GetColumn(ci);
            if (column != null)
            {
                MainTableData.Columns.Add(column);

                // attach listener for header click sort toggles
                if (column is INotifyPropertyChanged cs)
                {
                    cs.PropertyChanged += OnColumnPropertyChanged;
                }
            }
        }
    }

    private static IColumn<Track>? GetColumn(ColumnItem ci)
    {
        return ci.Key switch
        {
            nameof(Track.Filename) => new TextColumn<Track,string>(ci.Header, 
                t => t.Filename, StarWidth),
            
            nameof(Track.FullPath) => new TextColumn<Track,string>(ci.Header, 
                t => t.FullPath, StarWidth),
            
            nameof(Track.Title) => new TextColumn<Track,string>(ci.Header, 
                t => t.Title, StarWidth),
            
            nameof(Track.Artist) => new TextColumn<Track,string>(ci.Header, 
                t => t.Artist, StarWidth),
            
            nameof(Track.Album) => new TextColumn<Track,string>(ci.Header, 
                t => t.Album, StarWidth),
            
            nameof(Track.Duration) => new TextColumn<Track,string>(ci.Header, 
                t => TimeConverterService.DoubleToTimeString(t.Duration), StarWidth),
            
            nameof(Track.PlayCount) => new TextColumn<Track,int>(ci.Header, 
                t => t.PlayCount, StarWidth),
            
            nameof(Track.HasLyrics) => new TextColumn<Track,string>(ci.Header, 
                t => t.HasLyrics, StarWidth),
            
            nameof(Track.Size) => new TextColumn<Track,string>(ci.Header, 
                t => BytesConverterService.BytesToNamedString(t.Size), StarWidth),
            
            nameof(Track.DateCreated) => new TextColumn<Track,string>(ci.Header, 
                t => t.DateCreated, StarWidth),
            
            _ => null
        };
    }
}