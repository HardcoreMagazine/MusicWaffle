using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ATL;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Models.Player.Lyrics;

internal partial class TrackLyrics : ObservableObject
{
    /// <summary>
    /// Used purely for visual display, not for state tracking
    /// </summary>
    public string HasLyrics
    {
        get
        {
            // BOTH -> SYNC -> UNSYNC -> NONE
            if (SyncedLyrics != null && UnsyncedLyrics != null)
            {
                return LocalizationManager.Instance["Data_LyricsAll"];
            }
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
    
    public string UnsyncedLyricsOrPlaceholder
    {
        get
        {
            return UnsyncedLyrics ?? LocalizationManager.Instance["Data_NoLyricsFound"];
        }
    }
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLyrics))]
    [NotifyPropertyChangedFor(nameof(UnsyncedLyricsOrPlaceholder))]
    private string? _unsyncedLyrics = null;
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLyrics))]
    private List<Player.Lyrics.SyncLyricLine>? _syncedLyrics = null;
    
    private static readonly Regex LrcLineRegex = new Regex(@"^\[(?<min>\d{1,2}):(?<sec>\d{2})\.(?<ms>\d{2,3})\](?<text>.*)$", RegexOptions.Compiled);
    
    public void Merge(LyricsInfo.LyricsFormat format, object? value)
    {
        switch (format)
        {
            case LyricsInfo.LyricsFormat.LRC:
                SyncedLyrics = value switch
                {
                    List<Player.Lyrics.SyncLyricLine> sync => sync,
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
            // case LyricsInfo.LyricsFormat.OTHER:
            //     SyncedLyrics = null;
            //     UnsyncedLyrics = null;
            //     break;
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
                return string.Join(Environment.NewLine, Enumerable.Select<SyncLyricLine, string>(SyncedLyrics, x => x.ToString()));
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
        // try to process SYNCED lyrics
        if (SyncedLyrics != null && SyncedLyrics.Count > 0)
        {
            var syncInfo = new LyricsInfo
            {
                Format = LyricsInfo.LyricsFormat.LRC
            };
            foreach (var line in SyncedLyrics)
            {
                var timestampMs = (int)line.Timestamp.TotalMilliseconds;
                
                // it's dirty, it shouldn't work, but it does (tested writes with 3rd party reader)
                var normalizedText = line.Text.ReplaceLineEndings("\\n");
                // var normalizedText = line.Text.ReplaceLineEndings("\u2028");
                // ^^ this option also works, but this character is invisible, thus might confuse end user
                
                syncInfo.SynchronizedLyrics.Add(new LyricsInfo.LyricsPhrase(timestampMs, normalizedText));
            }
            result.Add(syncInfo);
        }
        // try to process UNSYNCED lyrics
        if (!string.IsNullOrWhiteSpace(UnsyncedLyrics))
        {
            var unSyncInfo = new LyricsInfo
            {
                Format = LyricsInfo.LyricsFormat.LRC,
                UnsynchronizedLyrics = UnsyncedLyrics.ReplaceLineEndings("\n")
            };
            result.Add(unSyncInfo);
        }
        return result;
    }
    
    public static LyricsInfo.LyricsFormat DetectFormat(string rawText)
    {
        if (!string.IsNullOrWhiteSpace(rawText))
        {
            var sanitized = rawText
                .Replace("\\n", Environment.NewLine)
                .ReplaceLineEndings();
            foreach (var line in sanitized.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries))
            {
                if (LrcLineRegex.IsMatch(line.Trim()))
                {
                    return LyricsInfo.LyricsFormat.LRC;
                }
            }
            return LyricsInfo.LyricsFormat.UNSYNCHRONIZED;
        }
        else
        {
            return LyricsInfo.LyricsFormat.OTHER;
        }
    }
    
    private static List<SyncLyricLine>? ParseRawSyncedText(string rawText)
    {
        var result = new List<SyncLyricLine>();
        if (!string.IsNullOrWhiteSpace(rawText))
        {
            TimeSpan? activeTimestamp = null;
            var textBuffer = new StringBuilder();
            
            var rawNormalized = rawText.ReplaceLineEndings(Environment.NewLine);
            foreach (var line in rawNormalized.Split(Environment.NewLine))
            {
                var match = LrcLineRegex.Match(line);
                if (match.Success)
                {
                    if (activeTimestamp.HasValue)
                    {
                        result.Add(new SyncLyricLine(activeTimestamp.Value, textBuffer.ToString()));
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
                    // textBuffer.Append(match.Groups["text"].Value.TrimStart(' '));
                    textBuffer.Append(match.Groups["text"].Value);
                }
                else
                {
                    if (activeTimestamp.HasValue)
                    {
                        textBuffer.AppendLine();
                        // textBuffer.Append(line.TrimStart(' '));
                        textBuffer.Append(line);
                    }
                }
            }
            if (activeTimestamp.HasValue)
            {
                result.Add(new SyncLyricLine(activeTimestamp.Value, textBuffer.ToString()));
            }
        }
        return result.Count > 0 ? result : null;
    }
}