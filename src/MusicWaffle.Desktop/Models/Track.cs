using System;
using System.IO;
using System.Linq;
using ATL;
using CommunityToolkit.Mvvm.ComponentModel;
using Newtonsoft.Json;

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
    private string _hasLyrics = string.Empty; // either "Y(S)" or "Y(U)" or "N" or ""
    
    [ObservableProperty]
    private string _lyrics = string.Empty; // actual text

    [ObservableProperty]
    private int _playCount = 0;

    [ObservableProperty]
    private string _dateCreated = string.Empty;
    
    [ObservableProperty]
    private long _size = 0l;

    [ObservableProperty]
    private string _codec = string.Empty;
    
    [ObservableProperty]
    private string _sampleRate = string.Empty;
    
    [ObservableProperty]
    private string _bitrateMode = string.Empty;

    [ObservableProperty]
    private string _channelMode =  string.Empty;
    
    [ObservableProperty]
    private byte[]? _coverArt = null; //TODO storing this in DB is not a good idea

    [JsonConstructor]
    public Track(bool isActive, string fullPath, string filename, string title, string artist, 
        string album, double duration, string hasLyrics, string lyrics, int playCount, 
        string dateCreated, long size, string codec, string sampleRate, string bitrateMode,
        string channelMode, byte[] coverArt)
    {
        IsActive = isActive;
        FullPath = fullPath;
        Filename = filename;
        Title = title;
        Artist = artist;
        Album = album;
        Duration = duration;
        HasLyrics = hasLyrics;
        Lyrics = lyrics;
        PlayCount = playCount;
        DateCreated = dateCreated;
        Size = size;
        Codec = codec;
        SampleRate = sampleRate;
        BitrateMode = bitrateMode;
        ChannelMode = channelMode;
        CoverArt = coverArt;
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
        
        var lc = GetLyricsData(track);
        _hasLyrics = lc.HasLyrics;
        _lyrics = lc.Lyrics;
        
        _playCount = 0; //TODO local DB-linked property 
        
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

    private static (string HasLyrics, string Lyrics) GetLyricsData(ATL.Track track)
    {
        if (track.Lyrics != null && track.Lyrics.Count > 0)
        {
            // try to pull synced lyrics first
            var syncedLyrics = track.Lyrics.FirstOrDefault(x => x.Format == LyricsInfo.LyricsFormat.SYNCHRONIZED);
            if (syncedLyrics != null)
            {
                var lyricsFormatted = syncedLyrics.SynchronizedLyrics
                    .Select(p => $@"[{TimeSpan.FromMilliseconds(p.TimestampStart):mm\:ss\.fff}] {p.Text}");

                var lyricsText = string.Join(Environment.NewLine, lyricsFormatted);

                return ("Y (S)", lyricsText);
            }
            
            var lyrics = track.Lyrics.FirstOrDefault(x => x.Format == LyricsInfo.LyricsFormat.UNSYNCHRONIZED);
            if (lyrics != null)
            {
                return ("Y (U)", lyrics.UnsynchronizedLyrics);
            }
            // else return default
        }
        
        // default (unknown state / no lyrics):
        return ("N", "No Lyrics");
    }
}