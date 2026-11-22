using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MusicWaffle.Desktop.Models.Settings;

internal partial class AppSettings
{
    public partial class PlayerSettings : ObservableObject
    {
        /// <summary>
        /// ID of the current playback device (1 is the default)
        /// </summary>
        [ObservableProperty] private int _playbackDeviceIndex = 1;
        
        /// <summary>
        /// Flag: save position of the active item between sessions
        /// </summary>
        [ObservableProperty] private bool _saveActiveTrackPlaytime = false;
        
        /// <summary>
        /// Flag: double-clicking on item begins playback
        /// </summary>
        [ObservableProperty] private bool _beginPlayOnDoubleClick = true;
        
        /// <summary>
        /// "Previous" restarts the active item if more than X seconds have played; otherwise it goes to the previous item
        /// </summary>
        [ObservableProperty] private bool _restartOnPreviousAfterXSeconds = true;
        
        /// <summary>
        /// Folders, which user marked as "library" - fully scanned on initialization and on user's demand
        /// </summary>
        [ObservableProperty] private List<string> _deepScanPaths = [];
        
    }
}