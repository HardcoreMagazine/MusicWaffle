using System;
using System.Collections.Generic;
using System.Linq;
using ATL;
using MusicWaffle.Localization;
using Newtonsoft.Json;

namespace MusicWaffle.Desktop.Models;

internal class TrackLyrics
{
    private LyricsInfo.LyricsFormat LyricsType { get; set; }
    
    [JsonIgnore]
    public string HasLyrics => LyricsType switch
    {
        LyricsInfo.LyricsFormat.SYNCHRONIZED => LocalizationManager.Instance["Data_LyricsSynced"],
        LyricsInfo.LyricsFormat.UNSYNCHRONIZED => LocalizationManager.Instance["Data_LyricsUnsynced"],
        _ => LocalizationManager.Instance["Data_LyricsNone"]
    };
    
    public string? UnsyncedLyrics { get; set; }
    
    public List<SyncLyricLine>? SyncedLyrics { get; set; }
    
    public TrackLyrics(LyricsInfo.LyricsFormat type, string? unsyncedLyrics = null, List<SyncLyricLine>? syncedLyrics = null)
    {
        LyricsType = type;
        UnsyncedLyrics = unsyncedLyrics;
        SyncedLyrics = syncedLyrics;
    }
    
    public string PrintRaw()
    {
        if (SyncedLyrics != null)
        {
            return string.Join(Environment.NewLine, SyncedLyrics.Select(x => x.ToString()));
        }
        
        //TODO: low: better options are needed for checking Unsynced lyrics
        if (!string.IsNullOrWhiteSpace(UnsyncedLyrics) 
            && UnsyncedLyrics != LocalizationManager.Instance["Data_NoLyricsFound"])
        {
            return UnsyncedLyrics;
        }
        
        return string.Empty;
    }
    
    public void Update(string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            var lines = value.Split(Environment.NewLine);
            if (lines.Length > 0)
            {
                //TODO determine type, update object properties...
            }
        }
    }
}