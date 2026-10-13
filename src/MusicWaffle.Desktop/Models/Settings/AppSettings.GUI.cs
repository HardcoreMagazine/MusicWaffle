using System.ComponentModel;
using System.Linq;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Desktop.Converters;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.UI;
using Newtonsoft.Json;

namespace MusicWaffle.Desktop.Models.Settings;

internal partial class AppSettings
{
    public partial class GUISettings : ObservableObject
    {
        [ObservableProperty]
        private WindowState _windowState = WindowState.Maximized; //TODO: low: window state is not applied correctly on startup
        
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
            new ColumnItem(nameof(Track.FullPath)),
            new ColumnItem(nameof(Track.Size)),
            new ColumnItem(nameof(Track.DateCreated)),
            new ColumnItem(nameof(Track.DateModified)),
            new ColumnItem(nameof(Track.AlbumArtist)),
            new ColumnItem(nameof(Track.Publisher)),
            new ColumnItem(nameof(Track.Composer)),
            new ColumnItem(nameof(Track.Conductor)),
            new ColumnItem(nameof(Track.Genre)),
            // new ColumnItem(nameof(Track.TrackRating)),
            // new ColumnItem(nameof(Track.AlbumRating)),
            new ColumnItem(nameof(Track.Number)),
            new ColumnItem(nameof(Track.NumberOfTotal)),
            new ColumnItem(nameof(Track.Year)),
            new ColumnItem(nameof(Track.PlayCount)),
        ];
        
        [ObservableProperty]
        private ColumnItem[] _activeColumns = 
        [
            new ColumnItem(nameof(Track.Filename)),
            new ColumnItem(nameof(Track.Title)),
            new ColumnItem(nameof(Track.Artist)),
            new ColumnItem(nameof(Track.Album)),
            new ColumnItem(nameof(Track.Duration)),
            new ColumnItem(nameof(Track.Lyrics.HasLyrics)),
        ];
        
        [ObservableProperty]
        private ListSortDirection _tableSortDirection = ListSortDirection.Ascending;
        
        [ObservableProperty]
        private ColumnItem _tableSortColumn = new ColumnItem(nameof(Track.Filename));
        
        [JsonIgnore]
        public int TableSortColumnIndex => Enumerable.ToList<ColumnItem>(ActiveColumns).FindIndex(x => x.Key == TableSortColumn?.Key);
        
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