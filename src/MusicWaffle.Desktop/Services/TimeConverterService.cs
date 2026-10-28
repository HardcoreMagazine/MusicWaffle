using System;
using System.Globalization;

namespace MusicWaffle.Desktop.Services;

public static class TimeConverterService
{
    private static readonly string[] TimeStringFormats = 
    [
        @"d\:hh\:mm\:ss",
        @"h\:mm\:ss",
        @"m\:ss"
    ];
    
    /// <summary>
    /// Converts 'double' total seconds into 'h:mm:ss' | 'm:ss' string
    /// </summary>
    public static string DoubleToTimeString(double value)
    {
        var ts = TimeSpan.FromSeconds(value);
        if (ts.Days > 0)
        {
            return ts.ToString(@"d\:hh\:mm\:ss");
        }
        if (ts.Hours > 0)
        {
            return ts.ToString(@"h\:mm\:ss");
        }
        return ts.ToString(@"m\:ss");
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
}