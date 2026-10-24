using System;
using System.Globalization;

namespace MusicWaffle.Desktop.Services;

public static class TimeConverterService
{
    //TODO: low: add support up to "week, day, hh"
    private static readonly string[] _timeStringFormats = [@"h\:mm\:ss", @"m\:ss"];
    
    /// <summary>
    /// Converts 'double' total seconds into 'h:mm:ss' | 'm:ss' string
    /// </summary>
    public static string DoubleToTimeString(double value)
    {
        var ts = TimeSpan.FromSeconds(value);
        if (ts.TotalMilliseconds == 0d) // livestreams and such
        {
            return string.Empty;
        }
        else
        {
            return ts.Hours > 0
                ? ts.ToString(@"h\:mm\:ss")
                : ts.ToString(@"m\:ss");
        }
    }

    /// <summary>
    /// Converts 'h:mm:ss' & 'm:ss' format string into 'double'
    /// </summary>
    /// <param name="value">Time string value, must not be null or empty</param>
    public static double TimeStringToDouble(string value)
    {
        return TimeSpan.TryParseExact(value, _timeStringFormats, CultureInfo.InvariantCulture, out var ts) 
            ? ts.TotalSeconds 
            : 0d;
    }
}