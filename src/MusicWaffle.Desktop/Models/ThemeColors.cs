using Newtonsoft.Json;

namespace MusicWaffle.Desktop.Models;

internal class ThemeColors
{
    public string? TextForeground { get; private set; }
    public string? TextHighlightForeground { get; private set; }
    public string? WindowBackground { get; private set; }
    public string? NavPanelBackground { get; private set; }
    public string? CentralTableBackground { get; private set; }
    public string? InterBarBackground { get; private set; }
    public string? ActiveItemBackground { get; private set; }
    public string? SelectedItemBackground { get; private set; }

    [JsonIgnore]
    public bool IsValid =>
        !string.IsNullOrEmpty(TextForeground) 
        && !string.IsNullOrEmpty(TextHighlightForeground) 
        && !string.IsNullOrEmpty(WindowBackground) 
        && !string.IsNullOrEmpty(NavPanelBackground) 
        && !string.IsNullOrEmpty(CentralTableBackground) 
        && !string.IsNullOrEmpty(InterBarBackground) 
        && !string.IsNullOrEmpty(ActiveItemBackground) 
        && !string.IsNullOrEmpty(SelectedItemBackground);
}