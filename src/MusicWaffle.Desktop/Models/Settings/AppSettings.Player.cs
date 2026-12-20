using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Core.Audio.Players;

namespace MusicWaffle.Desktop.Models.Settings;

internal partial class AppSettings
{
    public partial class PlayerSettings : ObservableObject
    {
        /// <summary>
        /// ID of the current playback device (null is the system default, "none" is no sound)
        /// </summary>
        [ObservableProperty] private string? _playbackDeviceId = null;
        
        /// <summary>
        /// Whether to save the position of the active item between sessions
        /// </summary>
        [ObservableProperty] private bool _saveActiveTrackPlaytime = false;
        
        /// <summary>
        /// Whether double-clicking an item starts playback
        /// </summary>
        [ObservableProperty] private bool _beginPlayOnDoubleClick = true;
        
        /// <summary>
        /// "Previous" restarts the active item if more than X seconds have played; otherwise it goes to the previous item
        /// </summary>
        [ObservableProperty] private bool _restartOnPreviousAfterXSeconds = true;
        
        /// <summary>
        /// Minutes of an online radio station that are kept in memory; playback can be moved back within them (1-120)
        /// </summary>
        [ObservableProperty] private int _radioBufferMinutes = SoundFlowRadioPlayer.DefaultBufferMinutes;
        
        /// <summary>
        /// Folders the user marked as "library"; they are fully scanned at initialization and on the user's request
        /// </summary>
        [ObservableProperty] private List<string> _deepScanPaths = [];
        
    }
}