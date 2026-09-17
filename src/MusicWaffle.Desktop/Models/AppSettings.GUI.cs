using System.ComponentModel;
using System.Linq;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Desktop.Converters;
using Newtonsoft.Json;

namespace MusicWaffle.Desktop.Models;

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
        private bool _servicesSectionExpanded = true;
        
        [ObservableProperty]
        private bool _computerSectionExpanded = true;
        
        [ObservableProperty]
        [property: JsonConverter(typeof(GridLengthJsonConverter))] // special de/-serialization logic is not optional
        private GridLength _mainContentLeftColumnWidth = new GridLength(380d, GridUnitType.Pixel); // 0.2* -> ~380px
        
        [ObservableProperty]
        [property: JsonConverter(typeof(GridLengthJsonConverter))]
        private GridLength _mainContentRightColumnWidth = new GridLength(380d, GridUnitType.Pixel); // 0.2* -> ~380px
        
        [ObservableProperty]
        [property: JsonConverter(typeof(GridLengthJsonConverter))]
        private GridLength _upcomingTracksRowHeight = new GridLength(275d, GridUnitType.Pixel); // 0.326* -> ~275px
        
        [ObservableProperty]
        private int _selectedInfoTabIndex = 0;
        
        [ObservableProperty]
        private ColumnItem[] _availableColumns = 
        [
            new(nameof(Track.FullPath)),
            new(nameof(Track.Size)),
        ];
        
        [ObservableProperty]
        private ColumnItem[] _activeColumns = 
        [
            new(nameof(Track.Filename)),
            new(nameof(Track.Title)),
            new(nameof(Track.Artist)),
            new(nameof(Track.Album)),
            new(nameof(Track.Duration)),
            new(nameof(Track.PlayCount)),
            new(nameof(Track.HasLyrics)),
            new(nameof(Track.DateCreated)),
        ];
        
        [ObservableProperty]
        private ListSortDirection _tableSortDirection = ListSortDirection.Ascending;
        
        [ObservableProperty]
        private ColumnItem _tableSortColumn = new(nameof(Track.Filename));

        [JsonIgnore]
        public int TableSortColumnIndex => ActiveColumns.ToList().FindIndex(x => x.Key == TableSortColumn?.Key);
        
        public void UpdateAll(GUISettings values)
        {
            WindowState = values.WindowState;
            LibrarySectionExpanded = values.LibrarySectionExpanded;
            PlaylistsSectionExpanded = values.PlaylistsSectionExpanded;
            ServicesSectionExpanded = values.ServicesSectionExpanded;
            ComputerSectionExpanded = values.ComputerSectionExpanded;
            MainContentLeftColumnWidth = values.MainContentLeftColumnWidth;
            MainContentRightColumnWidth = values.MainContentRightColumnWidth;
            UpcomingTracksRowHeight = values.UpcomingTracksRowHeight;
            SelectedInfoTabIndex = values.SelectedInfoTabIndex;
            AvailableColumns = values.AvailableColumns;
            ActiveColumns = values.ActiveColumns;
        }
    }
}