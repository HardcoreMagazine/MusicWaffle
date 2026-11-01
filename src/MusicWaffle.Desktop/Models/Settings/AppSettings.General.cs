using Avalonia.Input;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MusicWaffle.Desktop.Models.Settings;

internal partial class AppSettings
{
    public partial class GeneralSettings : ObservableObject
    {
        /// <summary>
        /// Flag: first-run setup is complete
        /// </summary>
        [ObservableProperty] private bool _initialized = false;
        
        /// <summary>
        /// Language code in "IETF BCP 47" standard
        /// </summary>
        [ObservableProperty] private string _localeCode = "en-001";
        
        /// <summary>
        /// Exact theme name (case-sensitive)
        /// </summary>
        [ObservableProperty] private string _themeName = "Night (Default)";
        
        // /// <summary>
        // /// Flag: automatically check for updates on app startup (every startup)
        // /// </summary>
        // [ObservableProperty] private bool _checkForUpdatesOnStartup = false;
        
        // /// <summary>
        // /// Flag: popup-confirm move item on drag and drop
        // /// </summary>
        // [ObservableProperty] private bool _confirmMoveOnDragDrop = true;
        
        // /// <summary>
        // /// Flag: popup-confirm permanent file deletions
        // /// </summary>
        // [ObservableProperty] private bool _confirmPermanentDelete = true;
        
        // /// <summary>
        // /// Flag: popup-confirm closing the app when item is playing
        // /// </summary>
        // [ObservableProperty] private bool _confirmAppCloseOnPlaying = false;
        
        /// <summary>
        /// ID of the current playback device (1 is the default)
        /// </summary>
        [ObservableProperty] private int _playbackDeviceIndex = 1;
        
        /// <summary>
        /// List of all active hotkeys
        /// </summary>
        [ObservableProperty] private HotkeyBinding[] _hotkeys = 
        [
            new HotkeyBinding(HotkeyAction.TogglePlay, [Key.Space]),
            new HotkeyBinding(HotkeyAction.PreviousItem, [Key.LeftAlt, Key.A]),
            new HotkeyBinding(HotkeyAction.NextItem, [Key.LeftAlt, Key.D]),
            new HotkeyBinding(HotkeyAction.ToggleMute, [Key.LeftAlt, Key.M]),
            new HotkeyBinding(HotkeyAction.ToggleShuffle, []),
            new HotkeyBinding(HotkeyAction.ToggleRepeat, []),
        ];
    }
}