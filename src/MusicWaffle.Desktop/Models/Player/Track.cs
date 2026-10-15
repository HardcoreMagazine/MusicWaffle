using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using ATL;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MusicWaffle.Desktop.Models.Player;

internal partial class Track : ObservableObject
{
    [ObservableProperty]
    private bool _isActive = false;
    
    [ObservableProperty]
    private string _fullPath = string.Empty;
    
    [ObservableProperty]
    private string _filename = string.Empty;
    
    [ObservableProperty]
    private string _title = string.Empty;
    
    [ObservableProperty]
    private string _artist = string.Empty;
    
    [ObservableProperty]
    private string _album = string.Empty;
    
    [ObservableProperty]
    private double _duration = 0d;
    
    [ObservableProperty]
    private Lyrics.TrackLyrics _lyrics = new Lyrics.TrackLyrics();
    
    [ObservableProperty]
    private int _playCount = 0;
    
    [ObservableProperty]
    private bool _isFavorite = false;
    
    [ObservableProperty]
    private int _trackRating = 0;
    
    [ObservableProperty]
    private int _albumRating = 0;
    
    [ObservableProperty]
    private string _dateCreated = string.Empty;
    
    [ObservableProperty]
    private string _dateModified = string.Empty;
    
    [ObservableProperty]
    private long _size = 0L;
    
    [ObservableProperty]
    private string _codec = string.Empty;
    
    [ObservableProperty]
    private string _sampleRate = string.Empty;
    
    [ObservableProperty]
    private string _bitrate = string.Empty;
    
    [ObservableProperty]
    private string _bitrateMode = string.Empty;
    
    [ObservableProperty]
    private string _encoder = string.Empty;
    
    [ObservableProperty]
    private string _channelMode =  string.Empty;
    
    [ObservableProperty]
    private byte[]? _coverArt = null;
    
    [ObservableProperty]
    private string _albumArtist = string.Empty;
    
    [ObservableProperty]
    private string _publisher = string.Empty;
    
    [ObservableProperty]
    private string _composer = string.Empty;
    
    [ObservableProperty]
    private string _conductor = string.Empty;
    
    [ObservableProperty]
    private string _genre = string.Empty;
    
    [ObservableProperty]
    private string _comment = string.Empty;
    
    [ObservableProperty]
    private string _number = string.Empty;
    
    [ObservableProperty]
    private string _numberOfTotal = string.Empty;
    
    [ObservableProperty]
    private string _year = string.Empty;
    
    private static readonly Regex LrcMetadataRegex = new Regex(@"^\[[a-z]{2,10}:.*\]$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    
    public Track(string fullFilePath) : this(new FileInfo(fullFilePath))
    {
        // this "mock" constructor is used when restoring items from the last session
        // or when deep clone is required
    }
    
    public Track(FileInfo file)
    {
        var atlTrack = new ATL.Track(file.FullName);
        
        FullPath = file.FullName;
        Filename = file.Name;
        Title = atlTrack.Title;
        Artist = atlTrack.Artist;
        Album = atlTrack.Album;
        Duration = atlTrack.DurationMs / 1000d;
        
        Lyrics = GetFileLyrics(atlTrack);
        
        PlayCount = 0; //TODO: low: local DB-linked property -- part of the "library DB & library scanner" feature
        IsFavorite = false; //TODO: low: local DB-linked property -- part of the "library DB & library scanner" feature
        TrackRating = 0; //TODO: low: local DB-linked property -- part of the "library DB & library scanner" feature
        AlbumRating = 0; //TODO: low: local DB-linked property -- part of the "library DB & library scanner" feature
        // both settings: 0 - no stars/no highlight; otherwise must range (min=1, max=5)
        
        DateCreated = file.CreationTime.ToString("dd/MM/yyyy HH:mm");
        DateModified = file.LastWriteTime.ToString("dd/MM/yyyy HH:mm");
        Size = file.Length;
        Codec = atlTrack.AudioFormat.ShortName;
        SampleRate = $"{atlTrack.SampleRate/1000d:0.##} kHz";
        Bitrate = $"{atlTrack.Bitrate} kbps";
        BitrateMode = atlTrack.IsVBR ? "VBR" : "CBR";
        ChannelMode = atlTrack.ChannelsArrangement.Description ?? "Unknown";
        Encoder = atlTrack.Encoder;
        
        var frontCover = atlTrack.EmbeddedPictures.FirstOrDefault(p => p.PicType == PictureInfo.PIC_TYPE.Front)?.PictureData;
        var anyCover = atlTrack.EmbeddedPictures.FirstOrDefault()?.PictureData;
        CoverArt = frontCover ?? anyCover ?? null;
        
        AlbumArtist = atlTrack.AlbumArtist;
        Publisher = atlTrack.Publisher;
        Composer = atlTrack.Composer;
        Conductor = atlTrack.Conductor;
        Genre = atlTrack.Genre;
        Comment = atlTrack.Comment;
        
        Number = atlTrack.TrackNumber > 0 
            ? atlTrack.TrackNumber.ToString() ?? string.Empty 
            : string.Empty;
        
        NumberOfTotal = atlTrack.TrackTotal > 0 
            ? atlTrack.TrackTotal.ToString() ?? string.Empty 
            : string.Empty;
        
        Year = atlTrack.Year > 0 
            ? atlTrack.Year.ToString() ?? string.Empty
            : string.Empty;
    }
    
    public void CopyFrom(Track incoming)
    {
        Title = incoming.Title;
        Artist = incoming.Artist;
        Album = incoming.Album;
        
        // force null when empty:
        Lyrics.SyncedLyrics = incoming.Lyrics.SyncedLyrics?.Count > 0
            ? incoming.Lyrics.SyncedLyrics 
            : null;
        
        // force null when empty:
        Lyrics.UnsyncedLyrics = !string.IsNullOrWhiteSpace(incoming.Lyrics.UnsyncedLyrics) 
            ? incoming.Lyrics.UnsyncedLyrics 
            : null;
        
        // IsFavorite = incoming.IsFavorite;
        // PlayCount = incoming.PlayCount;
        // TrackRating = incoming.TrackRating;
        // AlbumRating = incoming.AlbumRating;
        CoverArt = incoming.CoverArt;
        AlbumArtist = incoming.AlbumArtist;
        Publisher = incoming.Publisher;
        Composer = incoming.Composer;
        Conductor = incoming.Conductor;
        Genre = incoming.Genre;
        Comment = incoming.Comment;
        Number = incoming.Number;
        NumberOfTotal = incoming.NumberOfTotal;
        Year = incoming.Year;
    }
    
    /// <summary>
    /// Writes properties, lyrics, cover art into file.
    /// Could throw an exception, handle with care.
    /// </summary>
    public async Task SaveChangesAsync()
    {
        // safety net: if file was deleted, but object still exists in memory -> do nothing
        if (File.Exists(FullPath))
        {
            var atlTrack = new ATL.Track(FullPath);
            
            atlTrack.Title = Title;
            atlTrack.Artist = Artist;
            atlTrack.Album = Album;
            atlTrack.AlbumArtist = AlbumArtist;
            atlTrack.Publisher = Publisher;
            atlTrack.Composer = Composer;
            atlTrack.Conductor = Conductor;
            atlTrack.Genre = Genre;
            atlTrack.Comment = Comment;
            
            atlTrack.TrackNumber = !string.IsNullOrWhiteSpace(Number)
                ? int.TryParse(Number, CultureInfo.CurrentCulture, out var number)
                    ? number
                    : null
                : null;
            
            atlTrack.TrackTotal = !string.IsNullOrWhiteSpace(NumberOfTotal)
                ? int.TryParse(NumberOfTotal, CultureInfo.CurrentCulture, out var numberOfTotal)
                    ? numberOfTotal
                    : null
                : null;
            
            atlTrack.Year = !string.IsNullOrWhiteSpace(Year)
                ? int.TryParse(Year, CultureInfo.CurrentCulture, out var year)
                    ? year
                    : null
                : null;
            
            if (CoverArt != null && CoverArt.Length > 0)
            {
                atlTrack.EmbeddedPictures.Clear();
                
                var picture = PictureInfo.fromBinaryData(CoverArt, PictureInfo.PIC_TYPE.Front);
                atlTrack.EmbeddedPictures.Add(picture);
            }
            
            atlTrack.Lyrics.Clear();
            foreach (var lyricsInfo in GetObjectLyrics())
            {
                atlTrack.Lyrics.Add(lyricsInfo);
            }
            
            await atlTrack.SaveAsync();
        }
    }
    
    private static Lyrics.TrackLyrics GetFileLyrics(ATL.Track atlTrack)
    {
        var trackLyrics = new Lyrics.TrackLyrics();
        if (atlTrack.Lyrics != null && atlTrack.Lyrics.Count > 0)
        {
            // try to pull synced lyrics first
            var sync = atlTrack.Lyrics
                .FirstOrDefault(x => x.Format is LyricsInfo.LyricsFormat.LRC or LyricsInfo.LyricsFormat.SYNCHRONIZED);
            if (sync != null)
            {
                var lyricsFormatted = sync.SynchronizedLyrics
                    .Select(x => new Lyrics.SyncLyricLine(x.TimestampStart, Sanitize(x.Text)))
                    .Where(y => !IsMetadataTag(y.Text)) // remove metadata tags
                    .ToList();
                trackLyrics.SyncedLyrics = lyricsFormatted.Count > 0 
                    ? lyricsFormatted 
                    : null;
            }
            // then try to pull unsynced
            var unSync = atlTrack.Lyrics.FirstOrDefault(x => x.Format == LyricsInfo.LyricsFormat.UNSYNCHRONIZED);
            if (unSync != null)
            {
                var sanitized = Sanitize(unSync.UnsynchronizedLyrics);
                trackLyrics.UnsyncedLyrics = !string.IsNullOrWhiteSpace(sanitized) 
                    ? sanitized 
                    : null;
            }
        }
        return trackLyrics;
    }
    
    private List<LyricsInfo> GetObjectLyrics()
    {
        var result = new List<LyricsInfo>();
        // try to process SYNCED lyrics
        if (Lyrics.SyncedLyrics != null && Lyrics.SyncedLyrics.Count > 0)
        {
            var syncInfo = new LyricsInfo
            {
                Format = LyricsInfo.LyricsFormat.LRC
            };
            foreach (var line in Lyrics.SyncedLyrics)
            {
                var timestampMs = (int)line.Timestamp.TotalMilliseconds;
                
                // it's dirty, it shouldn't work, but it does (tested writes with 3rd party reader)
                var normalizedText = line.Text.ReplaceLineEndings("\\n");
                // var normalizedText = line.Text.ReplaceLineEndings("\u2028");
                // ^^ this option also works, but this character is invisible, thus might confuse end user
                
                syncInfo.SynchronizedLyrics.Add(new LyricsInfo.LyricsPhrase(timestampMs, normalizedText));
            }
            result.Add(syncInfo);
        }
        // try to process UNSYNCED lyrics
        if (!string.IsNullOrWhiteSpace(Lyrics.UnsyncedLyrics))
        {
            var unSyncInfo = new LyricsInfo
            {
                Format = LyricsInfo.LyricsFormat.LRC,
                UnsynchronizedLyrics = Lyrics.UnsyncedLyrics.ReplaceLineEndings("\n")
            };
            result.Add(unSyncInfo);
        }
        return result;
    }
    
    private static bool IsMetadataTag(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return false;
        }
        else
        {
            return line
                .ReplaceLineEndings("\n")
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Any(l => LrcMetadataRegex.IsMatch(l));
        }
    }
    
    private static string Sanitize(string line)
    {
        if (string.IsNullOrEmpty(line))
        {
            return string.Empty;
        }
        else
        {
            return line
                .Replace("\\n", "\n")
                // .Replace("\u2028", "\n") // see comment inside `TrackLyrics` (use code search for "u2028")
                .Replace("\uFEFF", string.Empty) // ZWNBSP (Zero-Width No-Break Space)
                .Replace("\u200B", string.Empty) // Zero-Width Space (ZWSP)
                .Replace("\u00A0", " ") // No-Break Space (NBSP)
                .ReplaceLineEndings();
        }
    }
}