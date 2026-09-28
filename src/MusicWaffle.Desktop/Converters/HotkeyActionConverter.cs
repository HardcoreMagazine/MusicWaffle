using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;
using MusicWaffle.Desktop.Models;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Converters;

//TODO: med: 'shadow' property instead of converter
public class HotkeyActionConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is HotkeyAction action)
        {
            return LocalizationManager.Instance[action.ToString()];
        }
        // default / fallback
        return string.Empty;
    }
    
    [Obsolete("Backward conversion not supported")]
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return new BindingNotification("Backward conversion not supported");
    }
}