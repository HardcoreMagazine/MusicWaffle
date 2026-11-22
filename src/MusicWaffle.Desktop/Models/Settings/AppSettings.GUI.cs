using System.ComponentModel;
using System.Text.Json.Serialization;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Core.Database.Library;
using MusicWaffle.Desktop.Converters.Json;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services.GUI;

namespace MusicWaffle.Desktop.Models.Settings;

internal partial class AppSettings
{
    public partial class GUISettings : ObservableObject
    {
        [ObservableProperty]
        private WindowState _windowState = WindowState.Maximized;
        
        [ObservableProperty]
        private bool _librarySectionExpanded = true;
        
        [ObservableProperty]
        private bool _playlistsSectionExpanded = true;
        
        [ObservableProperty]
        private bool _servicesSectionExpanded = false; //TODO: high: set default to TRUE when implemented
        
        [ObservableProperty]
        private bool _computerSectionExpanded = true;
        
        [ObservableProperty]
        [property: JsonConverter(typeof(GridLengthJsonConverter))]
        private GridLength _navigationPaneWidth = new GridLength(400d, GridUnitType.Pixel);
        
        [ObservableProperty]
        [property: JsonConverter(typeof(GridLengthJsonConverter))]
        private GridLength _upcomingPaneWidth = new GridLength(400d, GridUnitType.Pixel);
        
        [ObservableProperty]
        [property: JsonConverter(typeof(GridLengthJsonConverter))]
        private GridLength _upcomingQueueHeight = new GridLength(400d, GridUnitType.Pixel);
        
        [ObservableProperty]
        private int _selectedInfoTabIndex = 0; // 0 - media info; 1 - lyrics
        
        [ObservableProperty]
        private ColumnGroup[] _columnGroups = 
        [
            ColumnFactoryService.CreateColumnGroup(NavigationTarget.LocalComputer,
                nameof(Track.Data.Filename), 
                nameof(Track.Data.Title), 
                nameof(Track.Data.SubTitle), 
                nameof(Track.Data.Album), 
                nameof(Track.Data.PlayCount), 
                nameof(Track.Lyrics.HasLyrics), 
                nameof(Track.Data.Duration), 
                nameof(Track.Data.DateModified)),
            ColumnFactoryService.CreateColumnGroup(NavigationTarget.Music, 
                nameof(Track.Data.Location), 
                nameof(Track.Data.Title), 
                nameof(Track.Data.SubTitle), 
                nameof(Track.Data.Album), 
                nameof(Track.Data.Duration)),
            ColumnFactoryService.CreateColumnGroup(NavigationTarget.RecentlyAdded, 
                ListSortDirection.Descending,
                nameof(Track.Data.AddedAt), 
                nameof(Track.Data.Title),
                nameof(Track.Data.SubTitle), 
                nameof(Track.Data.Album), 
                nameof(Track.Data.Duration),
                nameof(Track.Data.DateCreated)),
            ColumnFactoryService.CreateColumnGroup(NavigationTarget.RecentlyModified,
                ListSortDirection.Descending,
                nameof(Track.Data.DateModified),
                nameof(Track.Data.Filename),
                nameof(Track.Data.Title),
                nameof(Track.Data.SubTitle),
                nameof(Track.Data.Album),
                nameof(Track.Data.PlayCount),
                nameof(Track.Lyrics.HasLyrics),
                nameof(Track.Data.Duration)),
            ColumnFactoryService.CreateColumnGroup(NavigationTarget.PlaybackHistory, 
                ListSortDirection.Descending,
                nameof(Track.Data.LastPlayedAt),
                nameof(Track.Data.Title),
                nameof(Track.Data.SubTitle),
                nameof(Track.Data.Album),
                nameof(Track.Data.PlayCount),
                nameof(Track.Lyrics.HasLyrics),
                nameof(Track.Data.Duration),
                nameof(Track.Data.DateModified)),
            ColumnFactoryService.CreateColumnGroup(NavigationTarget.MostPlayed, 
                ListSortDirection.Descending,
                nameof(Track.Data.PlayCount),
                nameof(Track.Data.Filename),
                nameof(Track.Data.Title),
                nameof(Track.Data.SubTitle),
                nameof(Track.Data.Album),
                nameof(Track.Lyrics.HasLyrics),
                nameof(Track.Data.Duration),
                nameof(Track.Data.DateModified)),
            ColumnFactoryService.CreateColumnGroup(NavigationTarget.FavoriteMusic, 
                nameof(Track.Data.Location), 
                nameof(Track.Data.Title), 
                nameof(Track.Data.SubTitle), 
                nameof(Track.Data.Album), 
                nameof(Track.Data.Duration),
                nameof(Track.Data.IsFavorite)),
            ColumnFactoryService.CreateColumnGroup(NavigationTarget.OnlineRadio,
                nameof(RadioStation.Location),
                nameof(RadioStation.Title),
                nameof(RadioStation.SubTitle)),
            ColumnFactoryService.CreateColumnGroup(NavigationTarget.PlaylistExplorer,
                nameof(Playlist.Title),
                nameof(Playlist.ItemCount),
                nameof(Playlist.Duration),
                nameof(Playlist.DateModified),
                nameof(Playlist.Location)),
        ];
    }
}