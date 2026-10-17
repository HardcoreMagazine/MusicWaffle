using Avalonia.Input;

namespace MusicWaffle.Desktop.Models.Settings;

internal partial class AppSettings
{
    public class GeneralSettings
    {
        public bool Initialized { get; set; } = false; // first run init complete
        public string LocaleCode { get; set; } = "en-001";
        public string ThemeName { get; set; } = "Night (Default)";
        public bool CheckForUpdatesOnStartup { get; set; } = false;
        public bool ConfirmMoveOnDragDrop { get; set; } = true;
        public bool ConfirmPermanentDelete { get; set; } = true;
        public bool ConfirmAppCloseOnPlaying { get; set; } = false;
        public int PlaybackDeviceIndex { get; set; } = 1;
        
        public HotkeyBinding[] Hotkeys { get; set; } = 
        [
            new HotkeyBinding(HotkeyAction.TogglePlay, [Key.Space]),
            new HotkeyBinding(HotkeyAction.PreviousTrack, [Key.LeftAlt, Key.A]),
            new HotkeyBinding(HotkeyAction.NextTrack, [Key.LeftAlt, Key.D]),
            new HotkeyBinding(HotkeyAction.ToggleMute, [Key.LeftAlt, Key.M]),
            new HotkeyBinding(HotkeyAction.ToggleShuffle, [Key.LeftAlt, Key.S]),
            new HotkeyBinding(HotkeyAction.ToggleRepeat, [Key.LeftAlt, Key.R]),
        ];
    }
}