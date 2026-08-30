using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace MusicWaffle.Desktop.Converters;

public class BoolToBrushConverter : IValueConverter
{
    private const string ActiveItemResourceKey = "ActiveItemBackground";
    
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is true)
        {
            var appCurrent = Application.Current;
            if (appCurrent?.TryGetResource(ActiveItemResourceKey, appCurrent.ActualThemeVariant, out var resource) == true)
            {
                return resource as IBrush; //commented this out to test my theory
            }
        }
        return Brushes.Transparent; // default / fallback / on 'False'
    }

    [Obsolete("Backward conversion not supported")]
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return new BindingNotification("Backward conversion not supported");
    }
}