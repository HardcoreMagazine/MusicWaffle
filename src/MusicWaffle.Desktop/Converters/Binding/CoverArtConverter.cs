using System;
using System.Globalization;
using System.IO;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace MusicWaffle.Desktop.Converters.Binding;

public class CoverArtConverter : IValueConverter
{
    private static readonly Bitmap DefaultCover =
        new Bitmap(AssetLoader.Open(new Uri("avares://MusicWaffle/Assets/MusicWaffle-cover-art-missing.png")));
    
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is byte[] bytes && bytes.Length > 0)
        {
            try
            {
                using (var ms = new MemoryStream(bytes))
                {
                    // decoded at display size: a full-size cover can take tens of MB each
                    return Bitmap.DecodeToWidth(ms, 512);
                }
            }
            catch (Exception ex)
            {
                // when the user changes the active track quickly an error may occur; show the default cover instead
                
                // logging is disabled here for a simple reason: this error occurs way too often
                //Log.Write(Core.Diagnostics.LogType.WARNING, $"[CoverArtConverter] Failed to read bitmap: '{ex.Message}'");
                
                return DefaultCover;
            }
        }
        else
        {
            // null or empty data: use the default cover
            return DefaultCover;
        }
    }

    [Obsolete("Backward conversion not supported")]
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return new BindingNotification("Backward conversion not supported");
    }
}