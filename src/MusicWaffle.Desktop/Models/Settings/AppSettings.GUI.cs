using System.Collections.Generic;
using System.ComponentModel;
using System.Text.Json.Serialization;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Desktop.Converters;
using MusicWaffle.Desktop.Models.UI;

namespace MusicWaffle.Desktop.Models.Settings;

internal partial class AppSettings
{
    public partial class GUISettings : ObservableObject
    {
        [ObservableProperty]
        private WindowState _windowState = WindowState.Maximized;
        //TODO: low: window state is not applied correctly on startup
        // maybe storing this as a variable is not a good option?
        
        [ObservableProperty]
        private bool _librarySectionExpanded = true;
        
        [ObservableProperty]
        private bool _playlistsSectionExpanded = true;
        
        [ObservableProperty]
        private bool _servicesSectionExpanded = true;
        
        [ObservableProperty]
        private bool _computerSectionExpanded = true;
        
        [ObservableProperty]
        [property: JsonConverter(typeof(GridLengthJsonConverter))]
        private GridLength _mainContentLeftColumnWidth = new GridLength(400d, GridUnitType.Pixel);
        
        [ObservableProperty]
        [property: JsonConverter(typeof(GridLengthJsonConverter))]
        private GridLength _mainContentRightColumnWidth = new GridLength(400d, GridUnitType.Pixel);
        
        [ObservableProperty]
        [property: JsonConverter(typeof(GridLengthJsonConverter))]
        private GridLength _upcomingTracksRowHeight = new GridLength(400d, GridUnitType.Pixel);
        
        [ObservableProperty]
        private int _selectedInfoTabIndex = 0; // 0 - media info; 1 - lyrics
        
        //TODO figure out way with columns and target nodes...
    }
}