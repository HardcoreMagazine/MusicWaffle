namespace MusicWaffle.Desktop.Models;

internal partial class AppSettings
{
    public class PlayerSettings
    {
        public bool SaveActiveTrackPlaytime { get; set; } = false;
        public bool BeginPlayOnDoubleClick { get; set; } = true;
    }
}