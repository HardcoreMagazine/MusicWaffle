using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;
using MusicWaffle.Desktop.Models;
using MusicWaffle.Desktop.Models.Settings;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Converters;

public class HotkeyActionConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is HotkeyAction action)
        {
            return LocalizationManager.Instance[$"Settings_{action}"];
        }
        else
        {
            // default / fallback
            return string.Empty;
        }
    }
    
    [Obsolete("Backward conversion not supported")]
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return new BindingNotification("Backward conversion not supported");
    }
}