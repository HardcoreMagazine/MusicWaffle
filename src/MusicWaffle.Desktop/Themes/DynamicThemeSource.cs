using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Media;
using MusicWaffle.Desktop.Models;
using Newtonsoft.Json;

namespace MusicWaffle.Desktop.Themes;

internal sealed class DynamicThemeSource(string jsonFilePath) : IThemeSource
{
    public ResourceDictionary Load(ResourceDictionary fallback)
    {
        var manifest = JsonConvert.DeserializeObject<DynamicThemeManifest>(File.ReadAllText(jsonFilePath))
                       ?? throw new InvalidOperationException($"Theme file '{jsonFilePath}' is empty or malformed.");

        var dict = new ResourceDictionary();

        foreach (var property in typeof(ThemeColors).GetProperties())
        {
            if (property.Name == nameof(ThemeColors.IsValid))
                continue;

            var value = (string?)property.GetValue(manifest.Colors);

            dict[property.Name] = value is not null && TryParseBrush(value, out var brush)
                ? brush
                : fallback[property.Name];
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
}