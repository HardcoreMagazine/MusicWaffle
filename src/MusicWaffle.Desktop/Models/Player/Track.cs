using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ATL;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Core.Database.Library;
using MusicWaffle.Desktop.Models.Player.Lyrics;

namespace MusicWaffle.Desktop.Models.Player;

internal partial class Track : ObservableObject, IMediaItem
{
    #region IgnoreThese
    // a trick to avoid using "object" instead of "IMediaItem" inside Views & ViewModels when dealing track
    [Obsolete($"Use {nameof(Data)}.{nameof(Data.Location)}", true)] public string Location => Data?.Location ?? string.Empty;
    [Obsolete($"Use {nameof(Data)}.{nameof(Data.Title)}", true)] public string Title => Data?.Title ?? string.Empty;
    [Obsolete($"Use {nameof(Data)}.{nameof(Data.SubTitle)}", true)] public string SubTitle => Data?.SubTitle ?? string.Empty;
    [Obsolete($"Use {nameof(Data)}.{nameof(Data.Duration)}", true)] public double Duration => Data?.Duration ?? 0d;
    #endregion
    
    public string Artist => Data?.SubTitle ?? string.Empty;
    
    [ObservableProperty] private bool _inaccessible = false;
    [ObservableProperty] private LibraryTrack? _data = null;
    [ObservableProperty] private TrackLyrics? _lyrics = null;
    [ObservableProperty] private byte[]? _coverArt = null;
    
    private static readonly Regex LrcMetadataRegex = new Regex(@"^\[[a-z]{2,10}:.*\]$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    
    /// <summary>
    /// Use when LibraryTrack was not modified
    /// </summary>
    public Track(LibraryTrack data, string fullPath)
    {
        Data = data;
        Inaccessible = !File.Exists(fullPath);
        if (!Inaccessible)
        {
            var atlTrack = new ATL.Track(fullPath);
            Lyrics = GetLyricsFromFile(atlTrack);
            CoverArt = GetCoverArt(atlTrack);
            //TODO: low: additional safety nets when reading?
        }
    }
    
    /// <summary>
    /// Use when LibraryTrack was modified, but change is not reflected in DB
    /// </summary>
    public Track(FileInfo fileInfo)
    {
        var atlTrack = new ATL.Track(fileInfo.FullName);
        Lyrics = GetLyricsFromFile(atlTrack);
        CoverArt = GetCoverArt(atlTrack);
        
        // "Lyrics" must be filled ahead of "Data"!!!
        Data = Fill(atlTrack, fileInfo);
    }
    
    public void Hydrate(LibraryTrack? libraryTrack)
    {
        if (Data != null && libraryTrack != null)
        {
            Data.TrackRating = libraryTrack.TrackRating;
            Data.AlbumRating = libraryTrack.AlbumRating;
            Data.IsFavorite = libraryTrack.IsFavorite;
            Data.PlayCount = libraryTrack.PlayCount;
            Data.LastPlayedAt = libraryTrack.LastPlayedAt;
            Data.AddedAt = libraryTrack.AddedAt;
        }
    }
    
    private LibraryTrack Fill(ATL.Track atlTrack, FileInfo fileInfo)
    {
        var lyricsSync = Lyrics.GetRawText(true);
        var lyrics = !string.IsNullOrWhiteSpace(lyricsSync) ? lyricsSync : Lyrics.GetRawText(false);
        
        return new LibraryTrack
        (
            location: fileInfo.FullName,
            title: atlTrack.Title,
            artist: atlTrack.Artist,
            duration: Convert.ToDouble(atlTrack.Duration),
            filename: fileInfo.Name,
            album: atlTrack.Album,
            albumArtist: atlTrack.AlbumArtist,
            publisher: atlTrack.Publisher,
            composer: atlTrack.Composer,
            conductor: atlTrack.Conductor,
            genre: atlTrack.Genre,
            comment: atlTrack.Comment,
            number: atlTrack.TrackNumber?.ToString() ?? string.Empty,
            numberTotal: atlTrack.TrackTotal?.ToString() ?? string.Empty,
            year: atlTrack.Year?.ToString() ?? string.Empty,
            lyrics: lyrics,
            codec: atlTrack.AudioFormat.ShortName,
            sampleRate: $"{atlTrack.SampleRate/1000d:0.##} kHz",
            bitrate: $"{atlTrack.Bitrate} kbps",
            bitrateMode: atlTrack.IsVBR ? "VBR" : "CBR",
            encoder: atlTrack.Encoder,
            channelMode: atlTrack.ChannelsArrangement.Description,
            size: fileInfo.Length,
            dateCreated: fileInfo.CreationTime,
            dateModified: fileInfo.LastWriteTime
        );
    }
    
    private static byte[]? GetCoverArt(ATL.Track atlTrack)
    {
        var frontCover = atlTrack.EmbeddedPictures.FirstOrDefault(p => p.PicType == PictureInfo.PIC_TYPE.Front)?.PictureData;
        var anyCover = atlTrack.EmbeddedPictures.FirstOrDefault()?.PictureData;
        return frontCover ?? anyCover ?? null;
    }
    
    private static TrackLyrics GetLyricsFromFile(ATL.Track atlTrack)
    {
        var trackLyrics = new TrackLyrics();
        if (atlTrack.Lyrics != null && atlTrack.Lyrics.Count > 0)
        {
            // try to pull synced lyrics first
            var sync = atlTrack.Lyrics
                .FirstOrDefault(x => x.Format is LyricsInfo.LyricsFormat.LRC or LyricsInfo.LyricsFormat.SYNCHRONIZED);
            if (sync != null)
            {
                var lyricsFormatted = sync.SynchronizedLyrics
                    .Select(x => new SyncLyricLine(x.TimestampStart, Sanitize(x.Text)))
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
                // .Replace("\u2028", "\n") // see comment inside `TrackLyrics`
                .Replace("\uFEFF", string.Empty) // ZWNBSP (Zero-Width No-Break Space)
                .Replace("\u200B", string.Empty) // Zero-Width Space (ZWSP)
                .Replace("\u00A0", " ") // No-Break Space (NBSP)
                .ReplaceLineEndings();
        }
    }
}