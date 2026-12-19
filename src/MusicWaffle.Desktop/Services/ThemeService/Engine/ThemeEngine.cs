using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Services.ThemeService.Engine.Models;

namespace MusicWaffle.Desktop.Services.ThemeService.Engine;

/// <summary>
/// Logic behind runtime theme changes
/// </summary>
internal static class ThemeEngine
{
    public static ThemeDefinition Current { get; private set; }
    public static IReadOnlyList<ThemeDefinition> AvailableThemes { get; private set; } = Registry.ThemeList;

    private static readonly string ThemesDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MusicWaffle", "Themes");
    private static readonly JsonSerializerOptions DeserializerOptions = new()
    {
        Converters = { new JsonStringEnumConverter() },
        PropertyNameCaseInsensitive = true,
    };
    private static ResourceDictionary? _liveDictionary;
    private static ResourceDictionary? _fallbackDictionary;
    
    /// <summary>
    /// Call this method before creating "MainWindow" in "App.axaml.cs"
    /// </summary>
    public static void Initialize(string preferredThemeName)
    {
        // defaults should be loaded first, in case of trouble
        _fallbackDictionary = LoadDefaults(Registry.FallbackTheme.CompiledSource!);

        // search for extra themes (json)
        var jsonThemes = GetJsonThemes();
        // merge available theme options
        AvailableThemes = [.. Registry.ThemeList, .. jsonThemes];

        _liveDictionary = new ResourceDictionary();
        Application.Current?.Resources.MergedDictionaries.Add(_liveDictionary);

        var preferredTheme = AvailableThemes.FirstOrDefault(x => x.DisplayName == preferredThemeName);
        ApplyTheme(preferredTheme);
    }
    
    /// <summary>
    /// Applies selected theme onto the app
    /// </summary>
    public static void ApplyTheme(ThemeDefinition? theme)
    {
        if (Application.Current != null && _liveDictionary != null)
        {
            if (theme == null)
            {
                theme = Registry.FallbackTheme;
            }
            
            ResourceDictionary resolved;
            try
            {
                resolved = theme.CompiledSource != null
                    ? LoadDefaults(theme.CompiledSource)
                    : BuildFromColors(theme);
            }
            catch (Exception ex)
            {
                theme = Registry.FallbackTheme;
                resolved = _fallbackDictionary;
                
                Log.Write(LogType.ERROR, $"[ThemeEngine] Failed to apply Theme: '{ex.Message}'");
            }

            // Update application resources on runtime
            foreach (var key in resolved.Keys)
            {
                // Removing/adding the resource dictionary itself
                // will cause DynamicResource bindings to "lag" (not appear)
                // until the next visual invalidation (mouse hover/click) occurs
                _liveDictionary[key] = resolved[key];
            }

            // This is a workaround for a bug, where text color inside the main table ('DataGrid') fails to update.
            // In the long-term I hope someone else finds a better solution... but for now:
            // @@ Force ThemeVariant updates to allow 'theme' colors to be applied correctly.
            Application.Current!.RequestedThemeVariant = ThemeVariant.Light;
            Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;
            Application.Current!.RequestedThemeVariant = ThemeVariant.Light;
            //alt:
            // var target = theme.Type == ThemeType.Dark ? ThemeVariant.Dark : ThemeVariant.Light;
            // var opposite = target == ThemeVariant.Dark ? ThemeVariant.Light : ThemeVariant.Dark;
            // Application.Current!.RequestedThemeVariant = opposite;
            // Application.Current!.RequestedThemeVariant = target;
            
            Application.Current!.RequestedThemeVariant = theme.Type == ThemeType.Dark
                ? ThemeVariant.Dark
                : ThemeVariant.Light;

            Current = theme;
        }
    }
    
    /// <summary>
    /// Scans "Themes" folder for JSON files
    /// </summary>
    /// <returns>A collection of themes when valid themes are found</returns>
    private static List<ThemeDefinition> GetJsonThemes()
    {
        var result = new List<ThemeDefinition>();

        if (Directory.Exists(ThemesDir))
        {
            foreach (var file in Directory.EnumerateFiles(ThemesDir, "*.json"))
            {
                try
                {
                    var jsonString = File.ReadAllText(file);
                    var theme = JsonSerializer.Deserialize<ThemeDefinition>(jsonString, DeserializerOptions);
                    if (theme != null && theme.IsValid)
                    {
                        result.Add(theme);
                    }
                }
                catch (Exception ex)
                {
                    // malformed file — skip, don't block startup
                    Log.Write(LogType.ERROR, $"[ThemeEngine] Failed to load JSON theme: '{ex.Message}'");
                }
            }
        }

        return result;
    }
    
    /// <summary>
    /// Loads default hard-coded themes from AXAML
    /// </summary>
    private static ResourceDictionary LoadDefaults(Uri uri)
    {
        return (ResourceDictionary)AvaloniaXamlLoader.Load(uri);
    }
    
    /// <summary>
    /// Converts JSON theme into a ResourceDictionary
    /// </summary>
    private static ResourceDictionary BuildFromColors(ThemeDefinition theme)
    {
        return new ResourceDictionary
        {
            [nameof(theme.TextForeground)] = ParseBrush(theme.TextForeground),
            [nameof(theme.TextHighlightForeground)] = ParseBrush(theme.TextHighlightForeground),
            [nameof(theme.WindowBackground)] = ParseBrush(theme.WindowBackground),
            [nameof(theme.NavPanelBackground)] = ParseBrush(theme.NavPanelBackground),
            [nameof(theme.CentralTableBackground)] = ParseBrush(theme.CentralTableBackground),
            [nameof(theme.StatusBarBackground)] = ParseBrush(theme.StatusBarBackground),
            [nameof(theme.ActiveItemBackground)] = ParseBrush(theme.ActiveItemBackground),
            [nameof(theme.SelectedItemBackground)] = ParseBrush(theme.SelectedItemBackground),
        };
    }

    /// <summary>
    /// Parses text value into IBrush, returns "Transparent" brush on error
    /// </summary>
    private static IBrush ParseBrush(string value)
    {
        try
        {
            return new SolidColorBrush(Color.Parse(value));
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[ThemeEngine] Failed to parse Color into SolidColorBrush: '{ex.Message}'");
            
            return Brushes.Transparent;
        }
    }
}