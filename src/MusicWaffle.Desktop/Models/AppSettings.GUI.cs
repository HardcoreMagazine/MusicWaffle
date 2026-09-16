using Avalonia.Controls;
using Avalonia.Threading;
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
        }
    }
}