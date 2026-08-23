using System;
using System.Collections.Generic;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;
using MusicWaffle.Desktop.Themes;
using Newtonsoft.Json;

namespace MusicWaffle.Desktop.Services;

internal static class ThemeService
{
    private static ResourceDictionary? _liveDictionary;
    private static ResourceDictionary? _fallbackDictionary;

    private static readonly string CustomThemesDirectory =
        Path.Combine(AppContext.BaseDirectory, "Themes", "Custom");

    public static Theme Current { get; private set; } = Registry.FallbackTheme;
    public static IReadOnlyList<Theme> AvailableThemes { get; private set; } = Registry.ThemeList;

    public static void Initialize()
    {
        _fallbackDictionary = Registry.FallbackTheme.Source.Load(fallback: new ResourceDictionary());

        var dynamicThemes = DiscoverDynamicThemes(CustomThemesDirectory);
        AvailableThemes = [.. Registry.ThemeList, .. dynamicThemes];

        // Merge ONE persistent dictionary, once, at startup.
        _liveDictionary = new ResourceDictionary();
        Application.Current!.Resources.MergedDictionaries.Add(_liveDictionary);

        ApplyTheme(Registry.FallbackTheme);
    }

    public static void ApplyTheme(Theme newTheme)
    {
        if (Application.Current is null || _liveDictionary is null)
            return;

        ResourceDictionary source;
        try
        {
            source = newTheme.Source.Load(_fallbackDictionary!);
        }
        catch
        {
            newTheme = Registry.FallbackTheme;
            source = _fallbackDictionary!;
        }

        // Mutate keys IN PLACE — per-key ResourcesChanged, no structural swap.
        foreach (var key in source.Keys)
        {
            _liveDictionary[key] = source[key];
        }

        Application.Current.RequestedThemeVariant =
            newTheme.Type == ThemeType.Dark ? ThemeVariant.Dark : ThemeVariant.Light;

        Current = newTheme;
    }

    private static List<Theme> DiscoverDynamicThemes(string folder)
    {
        var result = new List<Theme>();

        if (!Directory.Exists(folder))
            return result;

        foreach (var file in Directory.EnumerateFiles(folder, "*.json"))
        {
            try
            {
                var manifest = JsonConvert.DeserializeObject<DynamicThemeManifest>(File.ReadAllText(file));

                if (manifest is null || string.IsNullOrWhiteSpace(manifest.DisplayName) || !manifest.Colors.IsValid)
                    continue; // skip malformed / incomplete files rather than block startup

                result.Add(new Theme
                {
                    Type = manifest.Type,
                    DisplayName = manifest.DisplayName,
                    Source = new DynamicThemeSource(file)
                });
            }
            catch
            {
                // corrupt file / skip, don't crash startup
            }
        }

        return result;
    }
}