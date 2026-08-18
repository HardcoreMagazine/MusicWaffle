using System;
using System.Collections.Generic;

namespace MusicWaffle.Desktop.Themes;

/// <summary>
/// Theme registry
/// </summary>
public static class Registry
{
    private static readonly Theme DefaultLight = new Theme()
    {
        Type = ThemeType.Light,
        DisplayName = "Daytime Orange",
        ResourceUri = new Uri("avares://MusicWaffle.Desktop/Themes/Definitions/DefaultLight.axaml"),
        IsFallbackTheme = false
    };
    
    private static readonly Theme DefaultDark = new Theme()
    {
        Type =  ThemeType.Dark,
        DisplayName = "Nighttime Orange",
        ResourceUri = new Uri("avares://MusicWaffle.Desktop/Themes/Definitions/DefaultDark.axaml"),
        IsFallbackTheme = true
    };
    
    public static readonly IReadOnlyList<Theme> ThemeList = 
    [
        DefaultLight,
        DefaultDark,
    ];
}