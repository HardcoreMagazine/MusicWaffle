namespace MusicWaffle.Desktop.Models.Settings;

internal partial class AppSettings
{
    public AppSettings.GUISettings GUI { get; set; } = new();
    public AppSettings.GeneralSettings General { get; set; } = new();
    public AppSettings.PlayerSettings Player { get; set; } = new();
}