using CommunityToolkit.Mvvm.ComponentModel;

namespace MusicWaffle.Desktop.Models.Settings;

internal partial class AppSettings
{
    public partial class PlayerSettings : ObservableObject
    {
        [ObservableProperty]
        private bool _saveActiveTrackPlaytime = false;
        
        [ObservableProperty]
        private bool _beginPlayOnDoubleClick = true;
        
        [ObservableProperty]
        private string[] _deepScanPaths = [];
    }
}