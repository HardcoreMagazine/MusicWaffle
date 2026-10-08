using System;
using System.IO;
using System.Linq;
using ATL;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MusicWaffle.Desktop.Models;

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
    private TrackLyrics _lyrics = new TrackLyrics(LyricsInfo.LyricsFormat.OTHER);
    
    [ObservableProperty]
    private int _playCount = 0;
    
    [ObservableProperty]
    private int _trackRating = 0;
    
    [ObservableProperty]
    private int _albumRating = 0;
    
    [ObservableProperty]
    private string _dateCreated = string.Empty;
    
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
        
        Lyrics = GetLyricsData(atlTrack);
        
        PlayCount = 0; //TODO: low: local DB-linked property -- part of the "library DB & library scanner" feature
        
        // both settings: 0 - no stars/no highlight; otherwise must range (min=1, max=5)
        TrackRating = 0; //TODO: low: local DB-linked property -- part of the "library DB & library scanner" feature
        AlbumRating = 0; //TODO: low: local DB-linked property -- part of the "library DB & library scanner" feature
        
        DateCreated = file.CreationTime.ToString("dd/MM/yyyy HH:mm");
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
    
    private static TrackLyrics GetLyricsData(ATL.Track track)
    {
        if (track.Lyrics != null && track.Lyrics.Count > 0)
        {
            // try to pull synced lyrics first
            var syncedLyrics = track.Lyrics.FirstOrDefault(x => x.Format == LyricsInfo.LyricsFormat.SYNCHRONIZED);
            if (syncedLyrics != null)
            {
                var lyricsFormatted = syncedLyrics.SynchronizedLyrics
                    .Where(x => !IsMetadataTag(x.Text))
                    .Select(x => new SyncLyricLine(x.TimestampStart, x.Text))
                    .ToList();
                
                return new TrackLyrics(LyricsInfo.LyricsFormat.SYNCHRONIZED, null, lyricsFormatted);
            }
            
            // no synced lyrics found -> try to pull unsynced
            var lyrics = track.Lyrics.FirstOrDefault(x => x.Format == LyricsInfo.LyricsFormat.UNSYNCHRONIZED);
            if (lyrics != null)
            {
                return new TrackLyrics(LyricsInfo.LyricsFormat.UNSYNCHRONIZED, lyrics.UnsynchronizedLyrics);
            }
            // else return default
        }
        
        // default (unknown state / no lyrics)
        return new TrackLyrics(LyricsInfo.LyricsFormat.OTHER);
    }
    
    private static bool IsMetadataTag(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }
        else
        {
            //TODO: low: this filter needs slight adjustment in the future
            var txt = value.Trim();
            return txt.StartsWith("[") 
                   && txt.Contains(":") 
                   && (txt.StartsWith("[id:", StringComparison.OrdinalIgnoreCase) 
                       || txt.StartsWith("[ar:", StringComparison.OrdinalIgnoreCase) 
                       || txt.StartsWith("[al:", StringComparison.OrdinalIgnoreCase) 
                       || txt.StartsWith("[ti:", StringComparison.OrdinalIgnoreCase) 
                       || txt.StartsWith("[length:", StringComparison.OrdinalIgnoreCase) 
                       || txt.StartsWith("[by:", StringComparison.OrdinalIgnoreCase) 
                       || txt.StartsWith("[offset:", StringComparison.OrdinalIgnoreCase));
        }
    }
}