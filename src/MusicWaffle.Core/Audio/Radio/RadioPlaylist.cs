using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace MusicWaffle.Core.Audio.Radio;

/// <summary>
/// Playlists that point to a radio stream: PLS, M3U, ASX and WPL. Stations hand out these instead of the stream itself, often with several mirrors
/// </summary>
internal static partial class RadioPlaylist
{
    private static readonly string[] Starts = ["[playlist]", "#EXTM3U", "<asx", "<?xml", "<?wpl", "<smil", "http://", "https://"];
    
    [GeneratedRegex(@"^\s*File\d+\s*=\s*(\S.*?)\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PlsEntryRegex();
    
    [GeneratedRegex("""<ref\s[^>]*?href\s*=\s*["']([^"']+)["']""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AsxEntryRegex();
    
    [GeneratedRegex("""<media\s[^>]*?src\s*=\s*["']([^"']+)["']""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WplEntryRegex();
    
    /// <summary>
    /// Tells a playlist from a sound by the first bytes of the body: no sound starts like this
    /// </summary>
    public static bool IsPlaylist(byte[] start)
    {
        // the text may start with the UTF-8 byte order mark
        var skip = start.Length >= 3 && start[0] == 0xEF && start[1] == 0xBB && start[2] == 0xBF ? 3 : 0;
        var text = Encoding.Latin1.GetString(start, skip, start.Length - skip).TrimStart();
        return Starts.Any(x => text.StartsWith(x, StringComparison.OrdinalIgnoreCase));
    }
    
    /// <summary>
    /// The addresses of the stations in the playlist, in its order. Only http(s) addresses count, and relative ones are resolved against the playlist's address.
    /// HLS (#EXT-X-) lists pieces of one stream, not stations, so nothing is returned for it
    /// </summary>
    public static IReadOnlyList<string> Parse(string text, Uri playlistAddress)
    {
        var addresses = new List<string>();
        text = text.TrimStart('\uFEFF'); // the byte order mark is not whitespace for the line trimming below
        if (!text.Contains("#EXT-X-", StringComparison.Ordinal))
        {
            var entries = text.Contains("[playlist]", StringComparison.OrdinalIgnoreCase) ? Matches(PlsEntryRegex(), text)
                : text.Contains("<asx", StringComparison.OrdinalIgnoreCase) ? Matches(AsxEntryRegex(), text).Select(WebUtility.HtmlDecode)
                : text.Contains("<media", StringComparison.OrdinalIgnoreCase) ? Matches(WplEntryRegex(), text).Select(WebUtility.HtmlDecode)
                : text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(x => !x.StartsWith('#'));
            
            foreach (var entry in entries)
            {
                if (Uri.TryCreate(playlistAddress, entry, out var address) && address.Scheme is "http" or "https")
                {
                    addresses.Add(address.AbsoluteUri);
                }
            }
        }
        
        return addresses;
    }
    
    private static IEnumerable<string> Matches(Regex regex, string text)
    {
        return regex.Matches(text).Select(x => x.Groups[1].Value);
    }
}