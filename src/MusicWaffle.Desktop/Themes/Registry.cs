using System;
using System.Collections.Generic;

namespace MusicWaffle.Desktop.Themes;

/// <summary>
/// Compile-time theme registry (default themes)
/// </summary>
internal static class Registry
{
    public static readonly Theme DefaultDark = new()
    {
        Type = ThemeType.Dark,
        DisplayName = "Night (Default)",
        Source = new CompiledThemeSource(new Uri("avares://MusicWaffle.Desktop/Themes/Definitions/DefaultDark.axaml"))
    };

    public static readonly Theme DefaultLight = new()
    {
        Type = ThemeType.Light,
        DisplayName = "Day (Default)",
        Source = new CompiledThemeSource(new Uri("avares://MusicWaffle.Desktop/Themes/Definitions/DefaultLight.axaml"))
    };

    public static Theme FallbackTheme => DefaultDark;

    public static readonly IReadOnlyList<Theme> ThemeList = [DefaultDark, DefaultLight];
}