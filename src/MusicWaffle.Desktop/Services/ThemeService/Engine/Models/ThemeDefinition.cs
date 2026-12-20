using System;
using System.Text.Json.Serialization;

namespace MusicWaffle.Desktop.Services.ThemeService.Engine.Models;

/// <summary>
/// Contains a theme definition for the application
/// </summary>
internal class ThemeDefinition
{
    /// <summary>
    /// Checks if JSON theme has all fields set
    /// </summary>
    [JsonIgnore]
    public bool IsValid =>
        !string.IsNullOrWhiteSpace(DisplayName)
        && !string.IsNullOrWhiteSpace(TextForeground)
        && !string.IsNullOrWhiteSpace(TextHighlightForeground)
        && !string.IsNullOrWhiteSpace(WindowBackground)
        && !string.IsNullOrWhiteSpace(NavPanelBackground)
        && !string.IsNullOrWhiteSpace(CentralTableBackground)
        && !string.IsNullOrWhiteSpace(StatusBarBackground)
        && !string.IsNullOrWhiteSpace(ActiveItemBackground)
        && !string.IsNullOrWhiteSpace(SelectedItemBackground);
    
    /// <summary>
    /// Used only by the themes of the "Default" folder.
    /// When set, the color strings are ignored and the colors are loaded from the XAML instead
    /// </summary>
    [JsonIgnore]
    public Uri? CompiledSource { get; set; }
    public ThemeType Type { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string? TextForeground { get; set; }
    public string? TextHighlightForeground { get; set; }
    public string? WindowBackground { get; set; }
    public string? NavPanelBackground { get; set; }
    public string? CentralTableBackground { get; set; }
    public string? StatusBarBackground { get; set; }
    public string? ActiveItemBackground { get; set; }
    public string? SelectedItemBackground { get; set; }
    
    public ThemeDefinition() {} // DO NOT REMOVE; REQUIRED FOR JSON SERIALIZER
}