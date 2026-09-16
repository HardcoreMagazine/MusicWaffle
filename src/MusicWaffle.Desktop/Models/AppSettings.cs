namespace MusicWaffle.Desktop.Models;

internal partial class AppSettings
{
    public GUISettings GUI { get; set; } = new();
    public GeneralSettings General { get; set; } = new();
    public PlayerSettings Player { get; set; } = new();
}