using System;
using System.Collections.Generic;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;
using MusicWaffle.Desktop.Services.ThemeService.Engine.Models;
using Newtonsoft.Json;

namespace MusicWaffle.Desktop.Services.ThemeService.Engine;

internal static class ThemeEngine
{
    private static ResourceDictionary? _liveDictionary;
    private static ResourceDictionary? _fallbackDictionary;

    private static readonly string MainThemesDirectory = Path.Combine(AppContext.BaseDirectory, "Themes");

    public static ThemeDefinition Current { get; private set; } = Registry.Fallback;
    public static IReadOnlyList<ThemeDefinition> AvailableThemes { get; private set; } = Registry.ThemeList;

    public static void Initialize()
    {
        _fallbackDictionary = LoadCompiled(Registry.Fallback.CompiledSource!);

        var dynamicThemes = DiscoverDynamicThemes(MainThemesDirectory);
        AvailableThemes = [.. Registry.ThemeList, .. dynamicThemes];

        _liveDictionary = new ResourceDictionary();
        Application.Current!.Resources.MergedDictionaries.Add(_liveDictionary);

        ApplyTheme(Registry.Fallback);
        
    }

    public static void ApplyTheme(ThemeDefinition theme)
    {
        if (Application.Current is null || _liveDictionary is null)
            return;

        ResourceDictionary resolved;
        try
        {
            resolved = theme.CompiledSource is not null
                ? LoadCompiled(theme.CompiledSource)
                : BuildFromColors(theme);
        }
        catch
        {
            theme = Registry.Fallback;
            resolved = _fallbackDictionary!;
        }

        // Mutate keys in place — do not Remove/Add the dictionary itself.
        // Structural swaps cause DynamicResource bindings to lag until next
        // visual invalidation (hover/click), which reads as "glitchy" theme changes.
        foreach (var key in resolved.Keys)
        {
            _liveDictionary[key] = resolved[key];
        }

        Application.Current.RequestedThemeVariant = theme.Type == ThemeType.Dark 
            ? ThemeVariant.Dark 
            : ThemeVariant.Light;

        Current = theme;
    }

    private static ResourceDictionary LoadCompiled(Uri uri) 
        => (ResourceDictionary)AvaloniaXamlLoader.Load(uri);

    private static ResourceDictionary BuildFromColors(ThemeDefinition theme)
    {
        var dict = new ResourceDictionary();

        foreach (var (key, value) in theme.ToColorMap())
        {
            dict[key] = value is not null && TryParseBrush(value, out var brush) 
                ? brush
                : _fallbackDictionary![key];
        }

        return dict;
    }

    private static bool TryParseBrush(string value, out IBrush brush)
    {
        try
        {
            brush = new SolidColorBrush(Color.Parse(value));
            return true;
        }
        catch
        {
            brush = Brushes.Transparent;
            return false;
        }
    }

    private static List<ThemeDefinition> DiscoverDynamicThemes(string folder)
    {
        var result = new List<ThemeDefinition>();

        if (Directory.Exists(folder))
        {
            foreach (var file in Directory.EnumerateFiles(folder, "*.json"))
            {
                try
                {
                    var theme = JsonConvert.DeserializeObject<ThemeDefinition>(File.ReadAllText(file));

                    if (theme is not null && !string.IsNullOrWhiteSpace(theme.DisplayName) && theme.IsValid)
                    {
                        result.Add(theme);
                    }
                }
                catch
                {
                    // malformed file — skip, don't block startup
                }
            }
        }
        
        return result;
    }
}