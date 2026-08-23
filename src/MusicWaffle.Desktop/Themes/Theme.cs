using System;
using MusicWaffle.Desktop.Models;

namespace MusicWaffle.Desktop.Themes;

/// <summary>
/// Defines application theme (skin). Theme only affects application colors.
/// </summary>
public class Theme
{
    public required ThemeType Type { get; init; }
    public required string DisplayName { get; init; }
    public required IThemeSource Source { get; init; }
}