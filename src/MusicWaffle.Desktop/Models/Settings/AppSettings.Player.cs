using CommunityToolkit.Mvvm.ComponentModel;

namespace MusicWaffle.Desktop.Models.Settings;

internal partial class AppSettings
{
    public partial class PlayerSettings : ObservableObject
    {
        /// <summary>
        /// Flag: save position of the active item between sessions
        /// </summary>
        [ObservableProperty] private bool _saveActiveTrackPlaytime = false;
        
        /// <summary>
        /// Flag: double-clicking on item begins playback
        /// </summary>
        [ObservableProperty] private bool _beginPlayOnDoubleClick = true;
        
        /// <summary>
        /// Folders, which user marked as "library" - fully scanned on initialization and on user's demand
        /// </summary>
        [ObservableProperty] private string[] _deepScanPaths = [];
    }
}