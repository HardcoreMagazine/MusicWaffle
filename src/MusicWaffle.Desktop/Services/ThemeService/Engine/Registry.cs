using System;
using System.Collections.Generic;
using MusicWaffle.Desktop.Services.ThemeService.Engine.Models;

namespace MusicWaffle.Desktop.Services.ThemeService.Engine;

/// <summary>
/// Compile-time theme registry (default themes)
/// </summary>
internal static class Registry
{
    public static readonly ThemeDefinition DefaultDark = new()
    {
        Type = ThemeType.Dark,
        DisplayName = "Night (Default)",
        CompiledSource = new Uri("avares://MusicWaffle.Desktop/Services/ThemeService/Default/Night.axaml")
    };

    public static readonly ThemeDefinition DefaultLight = new()
    {
        Type = ThemeType.Light,
        DisplayName = "Day (Default)",
        CompiledSource = new Uri("avares://MusicWaffle.Desktop/Services/ThemeService/Default/Day.axaml")
    };

    public static ThemeDefinition FallbackTheme => DefaultDark;

    public static readonly IReadOnlyList<ThemeDefinition> ThemeList = 
    [
        DefaultDark,
        DefaultLight,
    ];
}