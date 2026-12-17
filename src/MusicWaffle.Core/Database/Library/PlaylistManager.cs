using System.Globalization;
using System.Text;
using MusicWaffle.Core.Audio;
using MusicWaffle.Core.Audio.Models.Playback;
using MusicWaffle.Core.Database.Models;
using MusicWaffle.Core.Diagnostics;

namespace MusicWaffle.Core.Database.Library;

/// <summary>
/// Reads and writes playlist files (extended M3U, UTF-8)
/// </summary>
public static class PlaylistManager
{
    private const string Header = "#EXTM3U";
    private const string InfoPrefix = "#EXTINF:";
    private const string TitlePrefix = "#PLAYLIST:";
    private static readonly StringComparer PathComparer = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
    
    public static List<Playlist> GetAll(string directory)
    {
        var result = new List<Playlist>();
        if (Directory.Exists(directory))
        {
            var files = new DirectoryInfo(directory)
                .EnumerateFiles()
                .Where(x => SupportedFormats.Playlist.Contains(x.Extension.ToLowerInvariant()))
                .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase);
            foreach (var file in files)
            {
                try
                {
                    result.Add(Read(file));
                }
                catch (Exception ex)
                {
                    Log.Write(LogType.ERROR, $"[PlaylistManager] Skipped '{file.FullName}': '{ex.Message}'");
                }
            }
        }
        return result;
    }
    
    public static Playlist Read(FileInfo file)
    {
        var folder = file.DirectoryName ?? string.Empty;
        var entries = new List<PlaylistEntry>();
        
        // "#EXTINF:<seconds>,<display text>" describes the path on the next line
        var text = string.Empty;
        var duration = 0d;
        var tempTitle = string.Empty;
        foreach (var line in ReadLines(file.FullName).Select(x => x.Trim()))
        {
            if (line.StartsWith(InfoPrefix, StringComparison.OrdinalIgnoreCase))
            {
                var info = line[InfoPrefix.Length..];
                var comma = info.IndexOf(',');
                var seconds = (comma >= 0 ? info[..comma] : info).Split(' ')[0];
                duration = double.TryParse(seconds, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && value > 0d
                    ? value
                    : 0d;
                text = comma >= 0 ? info[(comma + 1)..].Trim() : string.Empty;
            }
            else
            {
                if (line.StartsWith(TitlePrefix, StringComparison.OrdinalIgnoreCase))
                {
                    tempTitle = line[TitlePrefix.Length..].Trim();
                }
                else
                {
                    if (line.Length > 0 && !line.StartsWith('#'))
                    {
                        var location = ToLocalPath(line, folder);
                        if (location != null)
                        {
                            // no display text in the file -> only the file name is left
                            entries.Add(new PlaylistEntry(location, text.Length > 0 ? text : Path.GetFileName(location),
                                string.Empty, duration));
                        }

                        text = string.Empty;
                        duration = 0d;
                    }
                }
            }
        }
        
        var rows = new Dictionary<string, LibraryTrack>(PathComparer);
        foreach (var row in LibraryManager.Instance.GetByPaths(entries.Select(x => x.Location).Distinct()))
        {
            rows.TryAdd(row.Location, row);
        }
        foreach (var entry in entries)
        {
            if (rows.TryGetValue(entry.Location, out var row))
            {
                if (!string.IsNullOrWhiteSpace(row.Title))
                {
                    entry.Title = row.Title;
                }
                entry.SubTitle = row.SubTitle;
                entry.Duration = row.Duration;
            }
        }
        
        // no title in the file -> the filename is the title
        var playlistTitle = !string.IsNullOrWhiteSpace(tempTitle) 
            ? tempTitle 
            : Path.GetFileNameWithoutExtension(file.Name);
        return new Playlist(file.FullName, playlistTitle, file.LastWriteTime, entries);
    }
    
    public static void Write(string path, string title, IEnumerable<PlaylistEntry> entries)
    {
        var lines = new List<string> { Header };
        if (!string.IsNullOrWhiteSpace(title))
        {
            lines.Add($"{TitlePrefix}{title.Trim()}");
        }
        foreach (var entry in entries)
        {
            var text = entry.SubTitle.Length > 0 ? $"{entry.SubTitle} - {entry.Title}" : entry.Title;
            lines.Add($"{InfoPrefix}{Math.Round(entry.Duration).ToString(CultureInfo.InvariantCulture)},{text}");
            lines.Add(entry.Location);
        }
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllLines(path, lines, new UTF8Encoding(false));
    }
    
    /// <summary>
    /// UTF-8 first; an old ".m3u" in a legacy encoding is read as Latin-1
    /// </summary>
    private static string[] ReadLines(string path)
    {
        try
        {
            return File.ReadAllLines(path, new UTF8Encoding(false, true));
        }
        catch (DecoderFallbackException)
        {
            return File.ReadAllLines(path, Encoding.Latin1);
        }
    }
    
    /// <summary>
    /// Absolute path of the entry, null when it is not a local file (online entries are not supported)
    /// </summary>
    private static string? ToLocalPath(string line, string folder)
    {
        if (line.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
        {
            return Uri.TryCreate(line, UriKind.Absolute, out var uri) ? uri.LocalPath : null;
        }
        else
        {
            if (line.Contains("://"))
            {
                return null;
            }
            else
            {
                // absolute stays as is, relative is resolved against the playlist's own folder
                return Path.GetFullPath(line, folder);
            }
        }
    }
}