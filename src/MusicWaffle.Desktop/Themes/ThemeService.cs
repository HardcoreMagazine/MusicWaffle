using System;
using System.Linq;
using Avalonia;
using Avalonia.Markup.Xaml.Styling;

namespace MusicWaffle.Desktop.Themes;

public static class ThemeService
{
    private static ResourceInclude? _activeInclude;
    public static Theme Current { get; private set; }

    /// <summary>
    /// Loads the fallback theme. Call once on startup, after Application.Current exists.
    /// </summary>
    public static void Initialize()
    {
        var fallback = Registry.ThemeList.First(t => t.IsFallbackTheme);
        Current = fallback;
        ApplyTheme(fallback);
    }

    public static void ApplyTheme(Theme theme)
    {
        if (Application.Current is not null)
        {
            var mergedDictionaries = Application.Current.Resources.MergedDictionaries;

            if (_activeInclude is not null)
            {
                mergedDictionaries.Remove(_activeInclude);
            }

            var include = new ResourceInclude(theme.ResourceUri)
            {
                Source = theme.ResourceUri
            };

            mergedDictionaries.Add(include);
            _activeInclude = include;

            Current = theme;
        }
    }
}