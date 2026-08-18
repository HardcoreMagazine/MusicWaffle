using System.Linq;
using Avalonia;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;
using MusicWaffle.Desktop.Themes;

namespace MusicWaffle.Desktop.Services;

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
    public static void ApplyTheme(Theme newTheme)
    {
        if (Application.Current is not null)
        {
            var appCurent =  Application.Current;
            
            var mergedDictionaries = appCurent.Resources.MergedDictionaries;

            if (_activeInclude is not null)
            {
                mergedDictionaries.Remove(_activeInclude);
            }

            var newThemeResource = new ResourceInclude(newTheme.ResourceUri)
            {
                Source = newTheme.ResourceUri
            };

            if (newTheme.Type ==  ThemeType.Dark)
            {
                appCurent.RequestedThemeVariant = ThemeVariant.Dark;
            }
            else
            {
                appCurent.RequestedThemeVariant = ThemeVariant.Light;
            }

            mergedDictionaries.Add(newThemeResource);
            _activeInclude = newThemeResource;

            Current = newTheme;
        }
    }
}