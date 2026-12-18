using System.Globalization;
using System.Text.RegularExpressions;
using MusicWaffle.Core.Search.Models;

namespace MusicWaffle.Core.Search;

/// <summary>
/// Turns typed values (3:30, 5mb, 2026-11) into numbers, and reads the texts stored in the
/// database (Year, Bitrate, SampleRate) as numbers. A comma and a dot are both decimal separators
/// </summary>
internal static class SearchValueParser
{
    private static readonly Regex FrequencyPattern = new(@"^([0-9]+(?:[.,][0-9]+)?)\s*(khz|hz)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex SizePattern = new(@"^([0-9]+(?:[.,][0-9]+)?)\s*(b|kb|mb|gb|tb)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex PlainNumberPattern = new(@"^[0-9]+(?:[.,][0-9]+)?$", RegexOptions.CultureInvariant);
    private static readonly Regex DatePattern = new(@"^([0-9]{4})(?:-([0-9]{2})(?:-([0-9]{2}))?)?$", RegexOptions.CultureInvariant);
    
    /// <summary>
    /// Leading whole number of a stored text ("1021 kbps" -> 1021). Null when there is none
    /// </summary>
    public static double? ReadWhole(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored))
        {
            return null;
        }
        
        var span = stored.AsSpan().TrimStart();
        var end = 0;
        while (end < span.Length && char.IsAsciiDigit(span[end]))
        {
            end++;
        }
        
        return end == 0 ? null : double.Parse(span[..end], CultureInfo.InvariantCulture);
    }
    
    /// <summary>
    /// Year of a stored text. Null when there is none or it is 0 (a file with no year tag is stored as "0")
    /// </summary>
    public static double? ReadYear(string? stored)
    {
        var year = ReadWhole(stored);
        return year > 0 ? year : null;
    }
    
    /// <summary>
    /// Leading number of a stored text, with a dot or comma as decimal separator ("44,1 kHz" -> 44.1)
    /// </summary>
    public static double? ReadDecimal(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored))
        {
            return null;
        }
        
        var span = stored.AsSpan().TrimStart();
        var end = 0;
        while (end < span.Length && char.IsAsciiDigit(span[end]))
        {
            end++;
        }
        
        if (end == 0)
        {
            return null;
        }
        
        if (end + 1 < span.Length && span[end] is '.' or ',' && char.IsAsciiDigit(span[end + 1]))
        {
            end++;
            while (end < span.Length && char.IsAsciiDigit(span[end]))
            {
                end++;
            }
        }
        
        return double.Parse(span[..end].ToString().Replace(',', '.'), CultureInfo.InvariantCulture);
    }
    
    /// <summary>
    /// Whole number with an optional sign and an optional unit at the end (kbps)
    /// </summary>
    public static bool TryParseWhole(string text, string? unit, out double value)
    {
        value = 0;
        var s = text.Trim();
        if (unit != null && s.EndsWith(unit, StringComparison.OrdinalIgnoreCase))
        {
            s = s[..^unit.Length].TrimEnd();
        }
        
        var start = s.Length > 0 && s[0] is '+' or '-' ? 1 : 0;
        if (s.Length == start)
        {
            return false;
        }
        for (var i = start; i < s.Length; i++)
        {
            if (!char.IsAsciiDigit(s[i]))
            {
                return false;
            }
        }
        
        return double.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }
    
    /// <summary>
    /// Sample rate in kHz. "44.1", "44,1khz" and "44100" (anything from 1000 up is Hz) are the same
    /// </summary>
    public static bool TryParseFrequency(string text, out double kHz)
    {
        kHz = 0;
        var match = FrequencyPattern.Match(text.Trim());
        if (!match.Success)
        {
            return false;
        }
        
        kHz = ParseDecimal(match.Groups[1].Value);
        var unit = match.Groups[2].Value;
        if (unit.Equals("hz", StringComparison.OrdinalIgnoreCase) || (unit.Length == 0 && kHz >= 1000))
        {
            kHz /= 1000d;
        }
        return true;
    }
    
    /// <summary>
    /// Size in bytes. Units are 1024-based, no unit means bytes
    /// </summary>
    public static bool TryParseSize(string text, out double bytes)
    {
        bytes = 0;
        var match = SizePattern.Match(text.Trim());
        if (!match.Success)
        {
            return false;
        }
        
        var factor = match.Groups[2].Value.ToLowerInvariant() switch
        {
            "kb" => 1024d,
            "mb" => 1024d * 1024d,
            "gb" => 1024d * 1024d * 1024d,
            "tb" => 1024d * 1024d * 1024d * 1024d,
            _ => 1d
        };
        bytes = ParseDecimal(match.Groups[1].Value) * factor;
        return true;
    }
    
    /// <summary>
    /// Duration in seconds: m:ss, h:mm:ss, or a plain number of seconds
    /// </summary>
    public static bool TryParseDuration(string text, out double seconds)
    {
        seconds = 0;
        var s = text.Trim();
        
        if (PlainNumberPattern.IsMatch(s))
        {
            seconds = ParseDecimal(s);
            return true;
        }
        
        var parts = s.Split(':');
        if (parts.Length == 2 && IsDigits(parts[0], 1) && IsDigits(parts[1], 2) && int.Parse(parts[1]) < 60)
        {
            seconds = double.Parse(parts[0], CultureInfo.InvariantCulture) * 60 + int.Parse(parts[1]);
            return true;
        }
        else
        {
            if (parts.Length == 3 && IsDigits(parts[0], 1) && IsDigits(parts[1], 2) && IsDigits(parts[2], 2) &&
                int.Parse(parts[1]) < 60 && int.Parse(parts[2]) < 60)
            {
                seconds = double.Parse(parts[0], CultureInfo.InvariantCulture) * 3600 + int.Parse(parts[1]) * 60 +
                          int.Parse(parts[2]);
                return true;
            }
        }
        
        return false;
    }
    
    /// <summary>
    /// 2026, 2026-11 or 2026-11-16 as a period: from start (included) to end (not included)
    /// </summary>
    public static SearchValueStatus TryParseDate(string text, out DateTime start, out DateTime end)
    {
        start = default;
        end = default;
        
        var match = DatePattern.Match(text.Trim());
        if (!match.Success)
        {
            return SearchValueStatus.BadFormat;
        }
        
        var year = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        var hasMonth = match.Groups[2].Success;
        var hasDay = match.Groups[3].Success;
        var month = hasMonth ? int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture) : 1;
        var day = hasDay ? int.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture) : 1;
        
        if (year < 1 || year > 9998 || month < 1 || month > 12 || day < 1 || day > DateTime.DaysInMonth(year, month))
        {
            return SearchValueStatus.Invalid;
        }
        
        start = new DateTime(year, month, day);
        end = hasDay ? start.AddDays(1) : hasMonth ? start.AddMonths(1) : start.AddYears(1);
        return SearchValueStatus.Ok;
    }
    
    private static double ParseDecimal(string text)
    {
        return double.Parse(text.Replace(',', '.'), CultureInfo.InvariantCulture);
    }
    
    /// <summary>
    /// Only ASCII digits, and at least minLength of them
    /// </summary>
    private static bool IsDigits(string text, int minLength)
    {
        return text.Length >= minLength && text.All(char.IsAsciiDigit) && (minLength == 1 || text.Length == minLength);
    }
}
