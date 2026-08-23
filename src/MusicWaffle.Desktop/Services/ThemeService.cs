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
    private static ResourceDictionary? _activeDictionary;
    private static ResourceDictionary? _fallbackDictionary;

    // TODO: point at a writable location (e.g. Environment.SpecialFolder.ApplicationData),
    // not app install dir — that's often read-only.
    private static readonly string CustomThemesDirectory =
        Path.Combine(AppContext.BaseDirectory, "Themes", "Custom");

    public static Theme Current { get; private set; } = Registry.FallbackTheme;
    public static IReadOnlyList<Theme> AvailableThemes { get; private set; } = Registry.ThemeList;

    /// <summary>
    /// Loads fallback + discovers dynamic themes. Call once on startup, after Application.Current exists.
    /// </summary>
    public static void Initialize()
    {
        _fallbackDictionary = Registry.FallbackTheme.Source.Load(fallback: new ResourceDictionary());

        var dynamicThemes = DiscoverDynamicThemes(CustomThemesDirectory);
        AvailableThemes = [.. Registry.ThemeList, .. dynamicThemes];

        ApplyTheme(Registry.FallbackTheme);
    }

    /// <summary>
    /// Applies selected theme. Falls back to default dark if the theme fails to load
    /// (corrupt/edited JSON shouldn't crash the app).
    /// </summary>
    public static void ApplyTheme(Theme newTheme)
    {
        if (Application.Current is null)
            return;

        var mergedDictionaries = Application.Current.Resources.MergedDictionaries;

        if (_activeDictionary is not null)
            mergedDictionaries.Remove(_activeDictionary);

        ResourceDictionary newDictionary;
        try
        {
            newDictionary = newTheme.Source.Load(_fallbackDictionary!);
        }
        catch
        {
            newTheme = Registry.FallbackTheme;
            newDictionary = _fallbackDictionary!;
        }

        Application.Current.RequestedThemeVariant =
            newTheme.Type == ThemeType.Dark ? ThemeVariant.Dark : ThemeVariant.Light;

        mergedDictionaries.Add(newDictionary);
        _activeDictionary = newDictionary;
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