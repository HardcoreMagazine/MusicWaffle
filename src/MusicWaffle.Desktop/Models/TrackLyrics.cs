using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ATL;
using MusicWaffle.Localization;
using Newtonsoft.Json;

namespace MusicWaffle.Desktop.Models;

internal class TrackLyrics
{
    [JsonIgnore]
    public string HasLyrics => LyricsType switch
    {
        LyricsInfo.LyricsFormat.SYNCHRONIZED => LocalizationManager.Instance["Data_LyricsSynced"],
        LyricsInfo.LyricsFormat.UNSYNCHRONIZED => LocalizationManager.Instance["Data_LyricsUnsynced"],
        _ => LocalizationManager.Instance["Data_LyricsNone"]
    };
    
    public string? UnsyncedLyrics { get; set; }
    
    public List<SyncLyricLine>? SyncedLyrics { get; set; }
    
    private LyricsInfo.LyricsFormat LyricsType { get; set; }
    
    [JsonIgnore]
    private static readonly Regex LrcTimestampRegex = new Regex(@"\[\d{2}:\d{2}\.\d{2,3}\]", RegexOptions.Compiled);
    [JsonIgnore]
    private static readonly Regex LrcMetadataRegex = new Regex(@"^\[(ti|ar|al|au|by|offset):.*\]$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    [JsonIgnore]
    private static readonly Regex LrcLineRegex = new Regex(@"^\[(?<min>\d{2}):(?<sec>\d{2})\.(?<ms>\d{2,3})\](?<text>.*)$", RegexOptions.Compiled);
    
    public TrackLyrics(LyricsInfo.LyricsFormat type, string? unsyncedLyrics = null, List<SyncLyricLine>? syncedLyrics = null)
    {
        LyricsType = type;
        SyncedLyrics = syncedLyrics;
        UnsyncedLyrics = unsyncedLyrics != null 
            ? unsyncedLyrics.ReplaceLineEndings() 
            : unsyncedLyrics;
    }
    
    public string PrintRaw()
    {
        if (SyncedLyrics != null)
        {
            return string.Join(Environment.NewLine, SyncedLyrics.Select(x => x.ToString()));
        }
        
        if (UnsyncedLyrics != null)
        {
            return UnsyncedLyrics.ReplaceLineEndings();
        }
        
        return string.Empty;
    }
    
    public LyricsInfo TwoWayUpdate(string rawText)
    {
        var atlLyrics = new LyricsInfo();
        
        if (string.IsNullOrWhiteSpace(rawText))
        {
            // user decided to delete lyrics...
            LyricsType = LyricsInfo.LyricsFormat.OTHER;
            SyncedLyrics = null;
            UnsyncedLyrics = null;
            
            atlLyrics.SynchronizedLyrics.Clear();
            atlLyrics.UnsynchronizedLyrics = string.Empty;
        }
        else
        {
            var normalized = rawText.ReplaceLineEndings();
            if (LrcTimestampRegex.IsMatch(normalized) || LrcMetadataRegex.IsMatch(normalized))
            {
                var syncLines = new List<SyncLyricLine>();
                var atlPhrases = new List<LyricsInfo.LyricsPhrase>();
                
                // var lines = normalized.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
                var lines = normalized.Split(Environment.NewLine);
                foreach (var line in lines)
                {
                    var match = LrcLineRegex.Match(line.Trim());
                    if (match.Success)
                    {
                        var min = int.Parse(match.Groups["min"].Value);
                        var sec = int.Parse(match.Groups["sec"].Value);
                        var ms = int.Parse(match.Groups["ms"].Value);
                        
                        if (match.Groups["ms"].Value.Length == 2)
                        {
                            ms *= 10;
                        }
                        
                        var time = new TimeSpan(0, 0, min, sec, ms);
                        var text = match.Groups["text"].Value;
                        
                        syncLines.Add(new SyncLyricLine(time, text));
                        atlPhrases.Add(new LyricsInfo.LyricsPhrase((int)time.TotalMilliseconds, text));
                    }
                }
                
                LyricsType = LyricsInfo.LyricsFormat.SYNCHRONIZED;
                SyncedLyrics = syncLines;
                UnsyncedLyrics = null;
                
                atlLyrics.SynchronizedLyrics = atlPhrases;
                atlLyrics.UnsynchronizedLyrics = string.Empty;
            }
            else
            {
                LyricsType = LyricsInfo.LyricsFormat.UNSYNCHRONIZED;
                SyncedLyrics = null;
                UnsyncedLyrics = normalized;
                
                atlLyrics.SynchronizedLyrics.Clear();
                atlLyrics.UnsynchronizedLyrics = UnsyncedLyrics;
            }
        }
        
        atlLyrics.Format = LyricsType;
        
        return atlLyrics;
    }
}