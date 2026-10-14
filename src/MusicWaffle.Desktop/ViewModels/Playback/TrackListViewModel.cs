using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Models.TreeDataGrid;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Localization;
using AppSettings = MusicWaffle.Desktop.Models.Settings.AppSettings;
using Track = MusicWaffle.Desktop.Models.Player.Track;

namespace MusicWaffle.Desktop.ViewModels.Playback;

/// <summary>
/// Manages active album (folder)
/// </summary>
internal partial class TrackListViewModel : ObservableObject
{
    public FlatTreeDataGridSource<Track> MainTableData { get; private set; }
    public ObservableCollection<Track> ActiveAlbum { get; private set; } = [];
    
    public List<Track> SortedActiveAlbum => MainTableData.Rows.Select(x => new Track(((Track)x.Model).FullPath)).ToList();
    
    public string AlbumFileString => ActiveAlbum.Count == 1 
        ? LocalizationManager.Instance["Data_File"] 
        : LocalizationManager.Instance["Data_Files"];
    
    public string AlbumSizeTotal => BytesConverterService.BytesToNamedString(ActiveAlbum.Sum(x => x.Size));
    
    public string AlbumPlaytimeTotal => TimeConverterService.DoubleToTimeString(ActiveAlbum.Sum(track => track.Duration));
    
    private string _sortingColumnKey = string.Empty;
    
    private readonly AppSettingsService _appSettingsService;
    private AppSettings.GUISettings _guiSettings => _appSettingsService.Current.GUI;
    
    private readonly DispatcherTimer _resizeDebounceTimer;
    
    private bool _isNormalizing;
    
    public TrackListViewModel(AppSettingsService appSettings)
    {
        _appSettingsService = appSettings;
        
        MainTableData = new FlatTreeDataGridSource<Track>(ActiveAlbum);
        
        BuildTableColumns(_guiSettings.ActiveColumns);
        
        RestoreSort();
        
        // subscribe calculated properties to changes in ActiveAlbum
        ActiveAlbum.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(AlbumSizeTotal));
            OnPropertyChanged(nameof(AlbumPlaytimeTotal));
            OnPropertyChanged(nameof(AlbumFileString));
        };
        
        _resizeDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
        _resizeDebounceTimer.Tick += OnResizeDebounceTimerTick;
    }
    
    public string GetValueByCurrentSortingColumn(Track value)
    {
        return _sortingColumnKey switch
        {
            nameof(Track.FullPath) => value.FullPath,
            nameof(Track.Size) => BytesConverterService.BytesToNamedString(value.Size),
            nameof(Track.DateCreated) => value.DateCreated,
            nameof(Track.DateModified) => value.DateModified,
            nameof(Track.AlbumArtist) => value.AlbumArtist,
            nameof(Track.Publisher) => value.Publisher,
            nameof(Track.Composer) => value.Composer,
            nameof(Track.Conductor) => value.Conductor,
            nameof(Track.Genre) => value.Genre,
            // nameof(Track.TrackRating) => value.TrackRating.ToString(),
            // nameof(Track.AlbumRating) => value.AlbumRating.ToString(),
            nameof(Track.Number) => value.Number,
            nameof(Track.NumberOfTotal) => value.NumberOfTotal,
            nameof(Track.Year) => value.Year,
            nameof(Track.Filename) => value.Filename,
            nameof(Track.Title) => value.Title,
            nameof(Track.Artist) => value.Artist,
            nameof(Track.Album) => value.Album,
            nameof(Track.Duration) => TimeConverterService.DoubleToTimeString(value.Duration),
            nameof(Track.PlayCount) => value.PlayCount.ToString(),
            nameof(Track.Lyrics.HasLyrics) => value.Lyrics.HasLyrics,
            _ => string.Empty,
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
    
    public void VisualSelectTrack(Track track)
    {
        var scm = OperatingSystem.IsWindows() 
            ? StringComparison.OrdinalIgnoreCase 
            : StringComparison.Ordinal;
        
        for (var i = 0; i < ActiveAlbum.Count; i++)
        {
            if (string.Equals(ActiveAlbum[i].FullPath, track.FullPath, scm))
            {
                MainTableData.RowSelection?.Select(new IndexPath(i));
                return;
            }
        }
    }
    
    private void OnColumnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!_isNormalizing) // do not attempt to change columns while user is dragging column resize bar 
        {
            if (sender is IColumn<Track> column)
            {
                var index = MainTableData.Columns.IndexOf(column);
                if (index >= 0 && index < _guiSettings.ActiveColumns.Length)
                {
                    switch (e.PropertyName)
                    {
                        case nameof(IColumn.SortDirection):
                            if (column.SortDirection.HasValue)
                            {
                                // event: sorting column changed (restored/user clicked)
                                _sortingColumnKey = _guiSettings.ActiveColumns[index].Key;
                                
                                _appSettingsService.Current.GUI.TableSortColumn = _guiSettings.ActiveColumns[index];
                                _appSettingsService.Current.GUI.TableSortDirection = column.SortDirection.Value;
                            }
                            break;
                        case nameof(IColumn.ActualWidth):
                            if (column.Width.IsAbsolute)
                            {
                                // event: column width changed
                                _resizeDebounceTimer.Stop();
                                _resizeDebounceTimer.Start();
                            }
                            break;
                        default:
                            break;
                    }
                }
            }
        }
    }
    
    private void OnResizeDebounceTimerTick(object? sender, EventArgs e)
    {
        //TODO: low, critical: this resize logic works, but its clanky and flawed; needs to be replaced long-term
        _resizeDebounceTimer.Stop();
        
        var totalWidth = 0d;
        foreach (var col in MainTableData.Columns)
        {
            totalWidth += col.ActualWidth;
        }

        if (totalWidth > 0)
        {
            _isNormalizing = true;
            try
            {
                for (var i = 0; i < MainTableData.Columns.Count; i++)
                {
                    if (i < _guiSettings.ActiveColumns.Length)
                    {
                        var col = MainTableData.Columns[i];
                            
                        var starRatio = Math.Round(col.ActualWidth / totalWidth, 4);
                        var newStarWidth = new GridLength(starRatio, GridUnitType.Star);
                        
                        MainTableData.Columns.SetColumnWidth(i, newStarWidth);
                        _appSettingsService.Current.GUI.ActiveColumns[i].Width = newStarWidth;
                    }
                }
            }
            finally
            {
                _isNormalizing = false;
            }
        }
    }
    
    [RelayCommand]
    private void MainTableCustomizeColumns(ColumnItem[] active)
    {
        // if collection A contains all items of collection B:
        if (!_appSettingsService.Current.GUI.ActiveColumns.Except(active).Any())
        {
            BuildTableColumns(active);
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
            // fallback|reset
            _appSettingsService.Current.GUI.TableSortColumn = _guiSettings.ActiveColumns[0];
            _appSettingsService.Current.GUI.TableSortDirection = ListSortDirection.Ascending;
            
            MainTableData.SortBy(MainTableData.Columns[0], _guiSettings.TableSortDirection);
        }
    }
    
    private void BuildTableColumns(ColumnItem[] columns)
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
                t => t.Filename, ci.Width),
            
            nameof(Track.FullPath) => new TextColumn<Track,string>(ci.Header, 
                t => t.FullPath, ci.Width),
            
            nameof(Track.Title) => new TextColumn<Track,string>(ci.Header, 
                t => t.Title, ci.Width),
            
            nameof(Track.Artist) => new TextColumn<Track,string>(ci.Header, 
                t => t.Artist, ci.Width),
            
            nameof(Track.Album) => new TextColumn<Track,string>(ci.Header, 
                t => t.Album, ci.Width),
            
            nameof(Track.Duration) => new TextColumn<Track,string>(ci.Header, 
                t => TimeConverterService.DoubleToTimeString(t.Duration), ci.Width),
            
            nameof(Track.PlayCount) => new TextColumn<Track,int>(ci.Header, 
                t => t.PlayCount, ci.Width),
            
            nameof(Track.Lyrics.HasLyrics) => new TextColumn<Track,string>(ci.Header, 
                t => t.Lyrics.HasLyrics, ci.Width),
            
            nameof(Track.Size) => new TextColumn<Track,string>(ci.Header, 
                t => BytesConverterService.BytesToNamedString(t.Size), ci.Width),
            
            nameof(Track.DateCreated) => new TextColumn<Track,string>(ci.Header, 
                t => t.DateCreated, ci.Width),
            
            nameof(Track.DateModified) => new TextColumn<Track,string>(ci.Header, 
                t => t.DateCreated, ci.Width),
            
            nameof(Track.AlbumArtist) => new TextColumn<Track,string>(ci.Header, 
                t => t.AlbumArtist, ci.Width),
            
            nameof(Track.Publisher) => new TextColumn<Track,string>(ci.Header, 
                t => t.Publisher, ci.Width),
            
            nameof(Track.Composer) => new TextColumn<Track,string>(ci.Header, 
                t => t.Composer, ci.Width),
            
            nameof(Track.Conductor) => new TextColumn<Track,string>(ci.Header, 
                t => t.Conductor, ci.Width),
            
            nameof(Track.Genre) => new TextColumn<Track,string>(ci.Header, 
                t => t.Genre, ci.Width),
            
            nameof(Track.Number) => new TextColumn<Track,string>(ci.Header, 
                t => t.Number, ci.Width),
            
            nameof(Track.NumberOfTotal) => new TextColumn<Track,string>(ci.Header, 
                t => t.NumberOfTotal, ci.Width),
            
            nameof(Track.Year) => new TextColumn<Track,string>(ci.Header, 
                t => t.Year, ci.Width),
            
            // nameof(Track.TrackRating) => new TextColumn<Track,string>(ci.Header, 
            //     t => t.TrackRating.ToString(), ci.Width),
            
            // nameof(Track.AlbumRating) => new TextColumn<Track,string>(ci.Header, 
            //     t => t.AlbumRating.ToString(), ci.Width),
            
            _ => null
        };
    }
}