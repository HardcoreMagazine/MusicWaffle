using System;
using System.Globalization;
using System.IO;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace MusicWaffle.Desktop.Converters;

public class CoverArtConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is byte[] bytes && bytes.Length > 0)
        {
            using (var ms = new MemoryStream(bytes))
            {
                return new Bitmap(ms);
            }
        }
        else
        {
            // null or empty array -> use default
            return GetDefaultCover();
        }
    }

    [Obsolete("Backward conversion not supported")]
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return new BindingNotification("Backward conversion not supported");
    }
    
    private static Bitmap GetDefaultCover()
    {
        using var stream = AssetLoader.Open(new Uri("avares://MusicWaffle.Desktop/Assets/MusicWaffle-logo-full.png"));
        return new Bitmap(stream);
    }
}