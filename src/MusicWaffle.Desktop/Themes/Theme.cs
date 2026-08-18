using System;

namespace MusicWaffle.Desktop.Themes;

/// <summary>
/// Defines application theme (skin). Theme only affects application colors.
/// </summary>
public class Theme
{
    /// <summary>
    /// General theme variant, either Dark or Light.
    /// </summary>
    public ThemeType Type { get; set; }
    /// <summary>
    /// Theme name to be displayed to the user
    /// </summary>
    public string DisplayName { get; set; }
    /// <summary>
    /// In-project theme address
    /// </summary>
    public Uri ResourceUri { get; set; }
    /// <summary>
    /// Indicates if this theme should be used as a fallback theme. 
    /// Only 1 fallback theme is allowed [developer-self-controlled].
    /// </summary>
    public bool IsFallbackTheme { get; set; }
}