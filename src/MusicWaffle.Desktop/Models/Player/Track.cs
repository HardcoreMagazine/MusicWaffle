using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using ATL;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Core.Audio.Models.Playback;
using MusicWaffle.Core.Database.Models;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Player.Lyrics;
using MusicWaffle.Desktop.Services.Files;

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
    
    [ObservableProperty] private bool _inaccessible = false;
    [ObservableProperty] private LibraryTrack? _data = null;
    [ObservableProperty] private TrackLyrics? _lyrics = null;
    [ObservableProperty] private byte[]? _coverArt = null;
    
    // a line break inside the text of a row, as it is written into the file (see "GetObjectLyrics")
    private const string LineBreakToken = "\\n";
    private static readonly Regex LrcMetadataRegex = new Regex(@"^\[[a-z]{2,10}:.*\]$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    
    /// <summary>
    /// Use when LibraryTrack was not modified
    /// </summary>
    public Track(LibraryTrack data, string fullPath)
    {
        Data = data;
        Inaccessible = !DriveMonitorService.IsReachable(fullPath);
        if (!Inaccessible)
        {
            var atlTrack = new ATL.Track(fullPath);
            Lyrics = GetLyricsFromFile(atlTrack);
            CoverArt = GetCoverArt(atlTrack);
            //TODO: low: maybe later - additional safety nets when reading from disk?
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
        
        // "Lyrics" must be filled before "Data"
        Data = Fill(atlTrack, fileInfo);
    }
    
    public Track Clone()
    {
        var copy = new Track(new FileInfo(Data.Location));
        copy.Hydrate(Data);
        return copy;
    }
    
    /// <summary>
    /// LibraryTrack does not notify about its own changes, so Data is set again to make bindings re-read its values
    /// </summary>
    public void RefreshData()
    {
        var data = Data;
        Data = null;
        Data = data;
    }
    
    /// <summary>
    /// A track that could not be read when it was loaded (its drive was disconnected) becomes a normal one when its file is there now.
    /// Returns false while the file is still out of reach
    /// </summary>
    public bool TryRestore()
    {
        if (Inaccessible && Data != null)
        {
            Apply(ReadRestored(Data.Location));
        }
        return !Inaccessible;
    }
    
    /// <summary>
    /// The same as <see cref="TryRestore"/>, but the file is read off the calling thread (the values are set on the calling thread)
    /// </summary>
    public async Task RestoreAsync()
    {
        if (Inaccessible && Data != null)
        {
            var location = Data.Location;
            Apply(await Task.Run(() => ReadRestored(location)));
        }
    }
    
    public void CopyFrom(Track incoming)
    {
        if (!Inaccessible)
        {
            // a suggestion shown here (see "TrackLyrics.IsPreview") survives an update that brings no lyrics of its own
            var preview = Lyrics is { IsPreview: true } shown ? shown.UnsyncedLyrics : null;
            
            Data = incoming.Data;
            Lyrics = incoming.Lyrics;
            CoverArt = incoming.CoverArt;
            
            if (preview != null && Lyrics is { UnsyncedLyrics: null } current)
            {
                current.SetPreview(preview);
            }
        }
    }
    
    /// <summary>
    /// Writes tags, lyrics and the changed pictures into the file, then reads LibraryTrack from it again. May throw, so handle with care
    /// </summary>
    /// <param name="pictureChanges">
    /// Maps a picture type to its new picture (added or replaced) or to null (removed); types not listed are left unchanged
    /// </param>
    public async Task SaveChangesAsync(IReadOnlyDictionary<PictureInfo.PIC_TYPE, byte[]?>? pictureChanges = null)
    {
        // safety net: if the file was deleted but the object still exists in memory, do nothing
        if (!Inaccessible && Data != null && File.Exists(Data.Location) && Lyrics != null)
        {
            var atlTrack = new ATL.Track(Data.Location);
            
            // update tags
            atlTrack.Title = Data.Title;
            atlTrack.Artist = Data.SubTitle;
            atlTrack.Album = Data.Album;
            atlTrack.AlbumArtist = Data.AlbumArtist;
            atlTrack.Publisher = Data.Publisher;
            atlTrack.Composer = Data.Composer;
            atlTrack.Conductor = Data.Conductor;
            atlTrack.Genre = Data.Genre;
            atlTrack.Comment = Data.Comment;
            atlTrack.TrackNumber = !string.IsNullOrWhiteSpace(Data.Number)
                ? int.TryParse(Data.Number, CultureInfo.CurrentCulture, out var number)
                    ? number
                    : null
                : null;
            atlTrack.TrackTotal = !string.IsNullOrWhiteSpace(Data.NumberOfTotal)
                ? int.TryParse(Data.NumberOfTotal, CultureInfo.CurrentCulture, out var numberTotal)
                    ? numberTotal
                    : null
                : null;
            atlTrack.Year = !string.IsNullOrWhiteSpace(Data.Year)
                ? int.TryParse(Data.Year, CultureInfo.CurrentCulture, out var year)
                    ? year
                    : null
                : null;
            
            // update pictures: only the changed types are touched, every other picture stays as ATL read it
            if (pictureChanges != null)
            {
                foreach (var change in pictureChanges)
                {
                    // all pictures of the type go (the file may hold several), then the new one is written
                    foreach (var old in atlTrack.EmbeddedPictures.Where(p => p.PicType == change.Key).ToList())
                    {
                        atlTrack.EmbeddedPictures.Remove(old);
                    }
                    if (change.Value != null)
                    {
                        atlTrack.EmbeddedPictures.Add(PictureInfo.fromBinaryData(change.Value, change.Key));
                    }
                }
            }
            
            // a suggestion shown in the lyrics tab is not part of the file: it stays shown, unwritten, after this save
            var preview = Lyrics.IsPreview ? Lyrics.UnsyncedLyrics : null;
            
            // update lyrics
            atlTrack.Lyrics.Clear();
            foreach (var lyricsInfo in GetObjectLyrics())
            {
                atlTrack.Lyrics.Add(lyricsInfo);
            }
            
            // write to file
            if (!await atlTrack.SaveAsync())
            {
                throw new IOException($"Failed to write file: '{Data.Location}'");
            }
            
            // the file changed on disk, so the whole object follows it
            var fresh = new Track(new FileInfo(Data.Location));
            fresh.Hydrate(Data);
            Data = fresh.Data;
            if (preview != null && fresh.Lyrics is { UnsyncedLyrics: null } freshLyrics)
            {
                freshLyrics.SetPreview(preview);
            }
            Lyrics = fresh.Lyrics;
            CoverArt = fresh.CoverArt;
        }
    }
    
    /// <summary>
    /// Reads the pictures from the file: the first one of every type, in the order of the file.
    /// A picture ATL could not classify is left out.
    /// </summary>
    public OrderedDictionary<PictureInfo.PIC_TYPE, byte[]> ReadPictures()
    {
        var result = new OrderedDictionary<PictureInfo.PIC_TYPE, byte[]>();
        if (!Inaccessible && Data != null && File.Exists(Data.Location))
        {
            foreach (var picture in new ATL.Track(Data.Location).EmbeddedPictures)
            {
                if (picture.PicType != PictureInfo.PIC_TYPE.Unsupported)
                {
                    result.TryAdd(picture.PicType, picture.PictureData);
                }
            }
        }
        return result;
    }
    
    /// <summary>
    /// The file was moved: Data follows it, with the same tags and statistics. Only the location and what the new file reports about itself (name, size, dates) differ
    /// </summary>
    public void MoveTo(FileInfo moved)
    {
        if (Data is { } old)
        {
            Data = new LibraryTrack
            (
                location: moved.FullName,
                title: old.Title,
                artist: old.SubTitle,
                duration: old.Duration,
                filename: moved.Name,
                album: old.Album,
                albumArtist: old.AlbumArtist,
                publisher: old.Publisher,
                composer: old.Composer,
                conductor: old.Conductor,
                genre: old.Genre,
                comment: old.Comment,
                number: old.Number,
                numberTotal: old.NumberOfTotal,
                year: old.Year,
                lyrics: old.Lyrics,
                codec: old.Codec,
                sampleRate: old.SampleRate,
                bitrate: old.Bitrate,
                bitrateMode: old.BitrateMode,
                encoder: old.Encoder,
                channelMode: old.ChannelMode,
                size: moved.Length,
                dateCreated: moved.CreationTime,
                dateModified: moved.LastWriteTime
            );
            Hydrate(old);
            RefreshData();
        }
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
    
    private void Apply(RestoredTrackData? restored)
    {
        if (restored != null)
        {
            Lyrics = restored.Lyrics;
            CoverArt = restored.CoverArt;
            Inaccessible = false;
        }
    }
    
    private static RestoredTrackData? ReadRestored(string location)
    {
        RestoredTrackData? restored = null;
        if (DriveMonitorService.IsReachable(location))
        {
            try
            {
                var atlTrack = new ATL.Track(location);
                restored = new RestoredTrackData(GetLyricsFromFile(atlTrack), GetCoverArt(atlTrack));
            }
            catch (Exception ex)
            {
                Log.Write(LogType.ERROR, $"[Track] Failed to read '{location}' after it came back: '{ex.Message}'");
            }
        }
        return restored;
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
            year: atlTrack.Year is > 0 ? atlTrack.Year.Value.ToString() : string.Empty,
            lyrics: lyrics,
            codec: atlTrack.AudioFormat.ShortName,
            sampleRate: string.Create(CultureInfo.InvariantCulture, $"{atlTrack.SampleRate/1000d:0.##} kHz"),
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
    
    private List<LyricsInfo> GetObjectLyrics()
    {
        var result = new List<LyricsInfo>();
        // try to process SYNCED lyrics
        if (Lyrics?.SyncedLyrics != null && Lyrics.SyncedLyrics.Count > 0)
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
            
                syncInfo.SynchronizedLyrics.Add(new LyricsInfo.LyricsPhrase(timestampMs, MarkBlankRow(normalizedText)));
            }
            result.Add(syncInfo);
        }
        // try to process UNSYNCED lyrics
        if (!string.IsNullOrWhiteSpace(Lyrics?.UnsyncedLyrics) && Lyrics?.IsPreview != true)
        {
            var unSyncInfo = new LyricsInfo
            {
                // FLAC, OGG etc. hold one lyrics text and save only an entry marked UNSYNCHRONIZED.
                // The entry is marked so only when there are no synced lyrics, which keep their priority there
                Format = result.Count == 0 
                    ? LyricsInfo.LyricsFormat.UNSYNCHRONIZED 
                    : LyricsInfo.LyricsFormat.LRC,
                UnsynchronizedLyrics = Lyrics.UnsyncedLyrics.ReplaceLineEndings("\n")
            };
            result.Add(unSyncInfo);
        }
        return result;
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
                    .Select(x => new SyncLyricLine(x.TimestampStart, UnmarkBlankRow(x.Text)))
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
    
    // ATL trims the text of a row and reads a row without a text ("[00:12.00]") as a metadata tag, so such a row would be lost when the file is read.
    // So a row without a text (a pause) is written as one line break, and a row that holds only line breaks gets one more:
    // the first one marks the row and the rest are the user's own line breaks (see "UnmarkBlankRow")
    private static string MarkBlankRow(string text)
    {
        var core = text.Trim();
        return core.Replace(LineBreakToken, string.Empty).Length == 0 
            ? core + LineBreakToken 
            : text;
    }
    
    // the reverse of MarkBlankRow: a row of only line breaks has one less than the file holds, and a pause has none
    private static string UnmarkBlankRow(string text)
    {
        var core = text.Trim();
        if (core.Length > 0 && core.Replace(LineBreakToken, string.Empty).Length == 0)
        {
            var lineBreaks = new StringBuilder();
            for (var i = 1; i < core.Length / LineBreakToken.Length; i++)
            {
                lineBreaks.Append(Environment.NewLine);
            }
            return lineBreaks.ToString();
        }
        else
        {
            return Sanitize(text);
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