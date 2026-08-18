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
        //TODO: upon implementing a Core - load last saved, if not available -> use fallback
        var fallback = Registry.ThemeList.First(t => t.IsFallbackTheme);
        Current = fallback;
        ApplyTheme(fallback);
    }

    /// <summary>
    /// Applies selected theme to the app.
    /// Theme can only be changed if 'Application.Current' exists.
    /// </summary>
    public static void ApplyTheme(Theme theme)
    {
        if (Application.Current is not null)
        {
            var mergedDictionaries = Application.Current.Resources.MergedDictionaries;

            if (_activeInclude is not null)
            {
                mergedDictionaries.Remove(_activeInclude);
            }

            var newThemeResource = new ResourceInclude(theme.ResourceUri)
            {
                Source = theme.ResourceUri
            };

            mergedDictionaries.Add(newThemeResource);
            _activeInclude = newThemeResource;

            Current = theme;
        }
    }
}