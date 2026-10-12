using System.ComponentModel;
using System.Linq;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Desktop.Converters;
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
            new ColumnItem(nameof(Models.Player.Track.FullPath)),
            new ColumnItem(nameof(Models.Player.Track.Size)),
            new ColumnItem(nameof(Models.Player.Track.DateCreated)),
            new ColumnItem(nameof(Models.Player.Track.AlbumArtist)),
            new ColumnItem(nameof(Models.Player.Track.Publisher)),
            new ColumnItem(nameof(Models.Player.Track.Composer)),
            new ColumnItem(nameof(Models.Player.Track.Conductor)),
            new ColumnItem(nameof(Models.Player.Track.Genre)),
            new ColumnItem(nameof(Models.Player.Track.TrackRating)),
            new ColumnItem(nameof(Models.Player.Track.AlbumRating)),
            new ColumnItem(nameof(Models.Player.Track.Number)),
            new ColumnItem(nameof(Models.Player.Track.NumberOfTotal)),
            new ColumnItem(nameof(Models.Player.Track.Year)),
        ];
        
        [ObservableProperty]
        private ColumnItem[] _activeColumns = 
        [
            new ColumnItem(nameof(Models.Player.Track.Filename)),
            new ColumnItem(nameof(Models.Player.Track.Title)),
            new ColumnItem(nameof(Models.Player.Track.Artist)),
            new ColumnItem(nameof(Models.Player.Track.Album)),
            new ColumnItem(nameof(Models.Player.Track.Duration)),
            new ColumnItem(nameof(Models.Player.Track.PlayCount)),
            new ColumnItem(nameof(Models.Player.Track.Lyrics.HasLyrics)),
        ];
        
        [ObservableProperty]
        private ListSortDirection _tableSortDirection = ListSortDirection.Ascending;
        
        [ObservableProperty]
        private ColumnItem _tableSortColumn = new ColumnItem(nameof(Models.Player.Track.Filename));
        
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