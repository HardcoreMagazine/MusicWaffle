using System.Text;
using System.Text.RegularExpressions;

namespace MusicWaffle.Core.Audio.Radio;

/// <summary>
/// What a radio stream says about itself: the song that plays now, as text
/// </summary>
internal static partial class RadioTitle
{
    // Shoutcast / Icecast inline metadata: StreamTitle='artist - title';StreamUrl='...';
    [GeneratedRegex(@"StreamTitle='(.*?)'(?:;|$)", RegexOptions.CultureInvariant)]
    private static partial Regex StreamTitleRegex();
    
    /// <summary>
    /// The "artist - title" text of an inline metadata block (see IcyStream), or null when it holds no title
    /// </summary>
    public static string? FromIcy(string metadata)
    {
        var match = StreamTitleRegex().Match(metadata);
        return match.Success ? Normalize(match.Groups[1].Value) : null;
    }
    
    /// <summary>
    /// The "artist - title" text from the decoder's tags: one "key=value" per line (Vorbis comments of an Ogg stream). Null when there is no title
    /// </summary>
    public static string? FromTags(string tags)
    {
        string? title = null;
        string? artist = null;
        foreach (var line in tags.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = line.IndexOf('=');
            if (separator > 0)
            {
                var key = line[..separator].Trim();
                var value = Normalize(line[(separator + 1)..]);
                if (key.Equals("title", StringComparison.OrdinalIgnoreCase))
                {
                    title = value;
                }
                if (key.Equals("artist", StringComparison.OrdinalIgnoreCase))
                {
                    artist = value;
                }
            }
        }
        
        return title == null ? null : artist == null ? title : $"{artist} - {title}";
    }
    
    public static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    /// <summary>
    /// The encoding of ICY text is not specified, so UTF-8 is used when the bytes are valid and Latin-1 otherwise. The empty bytes that pad the text are cut off
    /// </summary>
    public static string Decode(byte[] bytes)
    {
        var length = bytes.Length;
        while (length > 0 && bytes[length - 1] == 0)
        {
            length--;
        }
        
        try
        {
            return new UTF8Encoding(false, true).GetString(bytes, 0, length);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1.GetString(bytes, 0, length);
        }
    }
}