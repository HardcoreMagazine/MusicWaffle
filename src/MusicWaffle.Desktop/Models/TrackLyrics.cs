using System.Collections.Generic;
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
}