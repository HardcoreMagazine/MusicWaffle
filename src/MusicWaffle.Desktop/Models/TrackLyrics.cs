using System.Collections.Generic;
using ATL;
using MusicWaffle.Localization;
using Newtonsoft.Json;

namespace MusicWaffle.Desktop.Models;

internal class TrackLyrics
{
    public LyricsInfo.LyricsFormat LyricsType { get; set; }
    
    [JsonIgnore]
    public string HasLyrics => LyricsType switch
    {
        //TODO: low: localization
        LyricsInfo.LyricsFormat.SYNCHRONIZED => LocalizationManager.Instance["LyricsSynced"],
        LyricsInfo.LyricsFormat.UNSYNCHRONIZED => LocalizationManager.Instance["LyricsUnsynced"],
        _ => LocalizationManager.Instance["LyricsNone"]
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