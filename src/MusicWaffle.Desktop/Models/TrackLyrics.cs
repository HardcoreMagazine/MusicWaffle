using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ATL;
using MusicWaffle.Localization;
using Newtonsoft.Json;

namespace MusicWaffle.Desktop.Models;

internal class TrackLyrics
{
    /// <summary>
    /// Used purely for visual display, not for state tracking
    /// </summary>
    [JsonIgnore]
    public string HasLyrics
    {
        get
        {
            // SYNC -> UNSYNC -> NONE
            if (SyncedLyrics != null)
            {
                return LocalizationManager.Instance["Data_LyricsSynced"];
            }
            if (UnsyncedLyrics != null)
            {
                return LocalizationManager.Instance["Data_LyricsUnsynced"];
            }
            return LocalizationManager.Instance["Data_LyricsNone"];
        }
    }
    
    public string? UnsyncedLyrics { get; private set; } = null;
    
    public List<SyncLyricLine>? SyncedLyrics { get; private set; } = null;

    [JsonIgnore]
    public List<SyncLyricLine> SyncedLyricsNoMetadata 
        => SyncedLyrics?.Where(x => !x.IsMetadataTag).ToList() ?? [];

    [JsonIgnore]
    private static readonly Regex LrcTimestampRegex = new Regex(@"\[\d{2}:\d{2}\.\d{2,3}\]", RegexOptions.Compiled);
    
    [JsonIgnore]
    // private static readonly Regex LrcMetadataRegex = new Regex(@"^\[(ti|ar|al|au|by|offset|id|length|re|ve|la):.*\]$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex LrcMetadataRegex = new Regex(@"^\[[a-z]{2,10}:.*\]$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    
    [JsonIgnore]
    private static readonly Regex LrcLineRegex = new Regex(@"^\[(?<min>\d{2}):(?<sec>\d{2})\.(?<ms>\d{2,3})\](?<text>.*)$", RegexOptions.Compiled);
    
    public void Merge(LyricsInfo.LyricsFormat format, object? value)
    {
        switch (format)
        {
            case LyricsInfo.LyricsFormat.SYNCHRONIZED:
                SyncedLyrics = value switch
                {
                    List<SyncLyricLine> sync => sync,
                    string syncRaw => ParseRawSyncedText(syncRaw),
                    null => null,
                    _ => SyncedLyrics
                };
                break;
            case LyricsInfo.LyricsFormat.UNSYNCHRONIZED:
                UnsyncedLyrics = value switch
                {
                    string unSync => unSync.ReplaceLineEndings(),
                    null => null,
                    _ => UnsyncedLyrics
                };
                break;
            default:
                break;
        }
    }
    
    public string GetRawText(bool getSync)
    {
        if (getSync)
        {
            if (SyncedLyrics != null && SyncedLyrics.Count > 0)
            {
                return string.Join(Environment.NewLine, SyncedLyrics.Select(x => x.ToString()));
            }
            else
            {
                return string.Empty;
            }
        }
        else
        {
            if (UnsyncedLyrics != null)
            {
                return UnsyncedLyrics.ReplaceLineEndings();
            }
            else
            {
                return string.Empty;
            }
        }
    }
    
    public List<LyricsInfo> GetAtlLyricsInfo()
    {
        var result = new List<LyricsInfo>();
        //append
        if (SyncedLyrics != null && SyncedLyrics.Count > 0)
        {
            var syncInfo = new LyricsInfo
            {
                Format = LyricsInfo.LyricsFormat.SYNCHRONIZED
            };
            
            foreach (var line in SyncedLyrics)
            {
                syncInfo.SynchronizedLyrics.Add(new LyricsInfo.LyricsPhrase((int)line.Timestamp.TotalMilliseconds, line.Text));
            }
            result.Add(syncInfo);
        }
        if (!string.IsNullOrEmpty(UnsyncedLyrics))
        {
            var unSyncInfo = new LyricsInfo
            {
                Format = LyricsInfo.LyricsFormat.UNSYNCHRONIZED,
                UnsynchronizedLyrics = UnsyncedLyrics.ReplaceLineEndings("\n")
            };
            result.Add(unSyncInfo);
        }
        return result;
    }
    
    private static List<SyncLyricLine>? ParseRawSyncedText(string rawText)
    {
        var result = new List<SyncLyricLine>();
        if (!string.IsNullOrWhiteSpace(rawText))
        {
            var normalized = rawText.ReplaceLineEndings("\n");
            
            TimeSpan? activeTimestamp = null;
            var textBuffer = new StringBuilder();
            foreach (var line in normalized.Split('\n'))
            {
                var trimmed = line.Trim();
                var match = LrcLineRegex.Match(trimmed);
                if (match.Success)
                {
                    if (activeTimestamp.HasValue)
                    {
                        result.Add(new SyncLyricLine(activeTimestamp.Value, textBuffer.ToString().TrimEnd()));
                        textBuffer.Clear();
                    }
                    
                    var min = int.Parse(match.Groups["min"].Value);
                    var sec = int.Parse(match.Groups["sec"].Value);
                    var ms = int.Parse(match.Groups["ms"].Value);
                    if (match.Groups["ms"].Value.Length == 2)
                    {
                        ms *= 10;
                    }
                    
                    activeTimestamp = new TimeSpan(0, 0, min, sec, ms);
                    textBuffer.Append(match.Groups["text"].Value);
                }
                else if (activeTimestamp.HasValue && !IsMetadataTag(trimmed))
                {
                    textBuffer.AppendLine();
                    textBuffer.Append(line);
                }
            }
            
            if (activeTimestamp.HasValue)
            {
                result.Add(new SyncLyricLine(activeTimestamp.Value, textBuffer.ToString().TrimEnd()));
            }
        }
        return result.Count > 0 ? result : null;
    }
    
    private static bool IsMetadataTag(string line)
    {
        return !string.IsNullOrWhiteSpace(line) && LrcMetadataRegex.IsMatch(line);
    }
}