using System;
using System.IO;
using System.Linq;
using ATL;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Localization;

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
    private TrackLyrics _lyrics = new TrackLyrics(LyricsInfo.LyricsFormat.OTHER, LocalizationManager.Instance["Data_NoLyricsFound"]);

    [ObservableProperty]
    private int _playCount = 0;

    [ObservableProperty]
    private string _dateCreated = string.Empty;
    
    [ObservableProperty]
    private long _size = 0L;

    [ObservableProperty]
    private string _codec = string.Empty;
    
    [ObservableProperty]
    private string _sampleRate = string.Empty;
    
    [ObservableProperty]
    private string _bitrateMode = string.Empty;

    [ObservableProperty]
    private string _channelMode =  string.Empty;
    
    [ObservableProperty]
    private byte[]? _coverArt = null;
    
    public Track(string fullFilePath) : this(new FileInfo(fullFilePath))
    {
        // this "mock" constructor is used when restoring items from the last session
    }
    
    public Track(FileInfo file)
    {
        var track = new ATL.Track(file.FullName);
        
        _fullPath = file.FullName;
        _filename = file.Name;
        _title = track.Title;
        _artist = track.Artist;
        _album = track.Album;
        _duration = track.DurationMs / 1000d;
        
        _lyrics = GetLyricsData(track);
        
        _playCount = 0; //TODO: low: local DB-linked property -- part of the "library DB & library scanner" feature
        
        _dateCreated = file.CreationTime.ToString("dd/MM/yyyy HH:mm");
        _size = file.Length;
        
        _codec = track.AudioFormat.ShortName;
        _sampleRate = $"{track.SampleRate/1000d:0.##} kHz";
        _bitrateMode = track.IsVBR ? "VBR" : "CBR";
        _channelMode = track.ChannelsArrangement.Description ?? "Unknown";
        
        var trackCover = track.EmbeddedPictures.FirstOrDefault(p => p.PicType == PictureInfo.PIC_TYPE.Front)?.PictureData;
        var anyCover = track.EmbeddedPictures.FirstOrDefault()?.PictureData;
        _coverArt = trackCover ?? anyCover ?? null;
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
        return new TrackLyrics(LyricsInfo.LyricsFormat.OTHER, LocalizationManager.Instance["Data_NoLyricsFound"]);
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