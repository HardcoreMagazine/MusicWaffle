using System.Text.Json.Serialization;
using Avalonia.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Desktop.Services.Library;

namespace MusicWaffle.Desktop.Models.Settings;

internal partial class AppSettings
{
    public partial class GeneralSettings : ObservableObject
    {
        /// <summary>
        /// Whether the first-run setup is complete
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
        
        /// <summary>
        /// Whether to check for updates automatically on every app start-up
        /// </summary>
        [ObservableProperty] private bool _checkForUpdatesOnStartup = false;
        
        /// <summary>
        /// Whether to ask for confirmation (a popup) before an item is moved by drag and drop
        /// </summary>
        [ObservableProperty] private bool _confirmMoveOnDragDrop = true;
        
        /// <summary>
        /// Whether to ask for confirmation (a popup) before closing the app while an item is playing
        /// </summary>
        [ObservableProperty] private bool _confirmAppCloseOnPlaying = false;
        
        /// <summary>
        /// Row density of the main table (the search window is not affected)
        /// </summary>
        [ObservableProperty][property: JsonConverter(typeof(JsonStringEnumConverter))] private TableRowDensity _tableRowDensity = TableRowDensity.Sparse;
        
        /// <summary>
        /// Folder the playlist files are listed from and written to
        /// </summary>
        [ObservableProperty] private string _playlistsDirectory = PlaylistManagerService.DefaultDirectory;
        
        /// <summary>
        /// List of all active hotkeys
        /// </summary>
        [ObservableProperty] private HotkeyBinding[] _hotkeys = 
        [
            new HotkeyBinding(HotkeyAction.TogglePlay, [Key.Space]),
            new HotkeyBinding(HotkeyAction.PreviousItem, [Key.LeftAlt, Key.A]),
            new HotkeyBinding(HotkeyAction.NextItem, [Key.LeftAlt, Key.D]),
            new HotkeyBinding(HotkeyAction.ToggleMute, [Key.LeftAlt, Key.M]),
            new HotkeyBinding(HotkeyAction.ToggleShuffle, []), // unbound by default
            new HotkeyBinding(HotkeyAction.ToggleRepeat, []),
            new HotkeyBinding(HotkeyAction.Refresh, [Key.F5]),
        ];
    }
}