using System;
using System.Globalization;

namespace MusicWaffle.Desktop.Services.Formatting;

public static class TimeConverterService
{
    private static readonly string[] TimeStringFormats = 
    [
        @"h\:mm\:ss",
        @"m\:ss"
    ];
    private static readonly string[] PreciseTimeStringFormats = 
    [
        @"h\:mm\:ss\.FFF",
        @"m\:ss\.FFF",
        @"h\:mm\:ss",
        @"m\:ss"
    ];
    
    /// <summary>
    /// Converts 'double' total seconds into 'h:mm:ss' | 'm:ss' string ('d:hh:mm:ss' from one day on).
    /// A value below 0 (a place behind the live edge) gets a minus sign
    /// </summary>
    public static string DoubleToTimeString(double value)
    {
        var ts = TimeSpan.FromSeconds(Math.Abs(value));
        var sign = value <= -1d ? "-" : string.Empty; // less than a second below 0 is "0:00", not "-0:00"
        if (ts.Days > 0)
        {
            return sign + ts.ToString(@"d\:hh\:mm\:ss");
        }
        if (ts.Hours > 0)
        {
            return sign + ts.ToString(@"h\:mm\:ss");
        }
        return sign + ts.ToString(@"m\:ss");
    }

    /// <summary>
    /// Converts 'h:mm:ss' & 'm:ss' format string into 'double'
    /// </summary>
    /// <param name="value">Time string value, must not be null or empty</param>
    public static double TimeStringToDouble(string value)
    {
        return TimeSpan.TryParseExact(value, TimeStringFormats, CultureInfo.InvariantCulture, out var ts) 
            ? ts.TotalSeconds 
            : 0d;
    }
    
    /// <summary>
    /// Converts 'double' total seconds into 'h:mm:ss.fff' | 'm:ss.fff' string
    /// </summary>
    public static string DoubleToPreciseString(double value)
    {
        var ts = TimeSpan.FromSeconds(Math.Max(value, 0d));
        return ts.TotalHours >= 1d 
            ? ts.ToString(@"h\:mm\:ss\.fff") 
            : ts.ToString(@"m\:ss\.fff");
    }
    
    /// <summary>
    /// Reads 'h:mm:ss[.fff]' | 'm:ss[.fff]' string, false when the text is not a time
    /// </summary>
    public static bool TryParsePreciseString(string value, out double seconds)
    {
        var parsed = TimeSpan.TryParseExact(value.Trim(), PreciseTimeStringFormats, CultureInfo.InvariantCulture, out var ts);
        seconds = ts.TotalSeconds;
        return parsed;
    }
}