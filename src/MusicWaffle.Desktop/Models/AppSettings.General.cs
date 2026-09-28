using Avalonia.Input;

namespace MusicWaffle.Desktop.Models;

internal partial class AppSettings
{
    public class GeneralSettings
    {
        public string LocaleCode { get; set; } = "en-001";
        public string ThemeName { get; set; } = "Night (Default)";
        public bool CheckForUpdatesOnStartup { get; set; } = false;
        public bool ConfirmMoveOnDragDrop { get; set; } = true;
        public bool ConfirmPermanentDelete { get; set; } = true;
        public bool ConfirmAppCloseOnPlaying { get; set; } = false;
        
        public HotkeyBinding[] Hotkeys { get; set; } = 
        [
            new HotkeyBinding(HotkeyAction.TogglePlay, [Key.Space]),
            new HotkeyBinding(HotkeyAction.PreviousTrack, [Key.LeftAlt, Key.A]),
            new HotkeyBinding(HotkeyAction.NextTrack, [Key.LeftAlt, Key.D]),
        ];
    }
}