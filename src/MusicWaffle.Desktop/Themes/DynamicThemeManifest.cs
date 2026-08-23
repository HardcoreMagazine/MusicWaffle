using MusicWaffle.Desktop.Models;

namespace MusicWaffle.Desktop.Themes;

internal class DynamicThemeManifest
{
    public string DisplayName { get; set; } = string.Empty;
    public ThemeType Type { get; set; }
    public ThemeColors Colors { get; set; } = new();
}