using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace MusicWaffle.Desktop.Services.ThemeService.Engine.Models;

/// <summary>
/// Contains a theme definition for the application
/// </summary>
internal class ThemeDefinition
{
    public ThemeType Type { get; set; }
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Used only for themes from "Default" folder.
    /// If set - color strings are ignored, data loaded from XAML instead.
    /// </summary>
    [JsonIgnore]
    public Uri? CompiledSource { get; set; }

    public string? TextForeground { get; set; }
    public string? TextHighlightForeground { get; set; }
    public string? WindowBackground { get; set; }
    public string? NavPanelBackground { get; set; }
    public string? CentralTableBackground { get; set; }
    public string? InterBarBackground { get; set; }
    public string? ActiveItemBackground { get; set; }
    public string? SelectedItemBackground { get; set; }

    /// <summary>
    /// Checks if JSON theme has all fields set
    /// </summary>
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

    /// <summary>
    /// Explicit key-value map, in place of reflection.
    /// Add a new color here AND as a property above — two spots, both obvious.
    /// </summary>
    public Dictionary<string, string?> ToColorMap() => new()
    {
        [nameof(TextForeground)] = TextForeground,
        [nameof(TextHighlightForeground)] = TextHighlightForeground,
        [nameof(WindowBackground)] = WindowBackground,
        [nameof(NavPanelBackground)] = NavPanelBackground,
        [nameof(CentralTableBackground)] = CentralTableBackground,
        [nameof(InterBarBackground)] = InterBarBackground,
        [nameof(ActiveItemBackground)] = ActiveItemBackground,
        [nameof(SelectedItemBackground)] = SelectedItemBackground,
    };
}