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
            // checked in this order: both, synced only, unsynchronized only, none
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
    public string UnsyncedLyricsOrPlaceholder => UnsyncedLyrics ?? LocalizationManager.Instance["Data_NoLyricsFound"];
    
    /// <summary>
    /// The unsynchronized lyrics are a suggestion (e.g. from a plugin): shown, but not part of the file and not written with it.
    /// Any "Update" ends this, what it sets is a decision of the user
    /// </summary>
    public bool IsPreview => _previewText != null && _previewText == UnsyncedLyrics;
    
    /// <summary>
    /// The file has unsynchronized lyrics of its own (not a suggestion, see "IsPreview")
    /// </summary>
    public bool HasEmbeddedUnsynced => UnsyncedLyrics != null && !IsPreview;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLyrics))]
    [NotifyPropertyChangedFor(nameof(UnsyncedLyricsOrPlaceholder))]
    private string? _unsyncedLyrics = null;
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLyrics))]
    private List<SyncLyricLine>? _syncedLyrics = null;
    
    private static readonly Regex LrcLineRegex = new Regex(@"^\[(?<min>\d{1,2}):(?<sec>\d{2})\.(?<ms>\d{2,3})\](?<text>.*)$", RegexOptions.Compiled);
    
    private string? _previewText = null;
    
    public string GetRawText(bool getSync)
    {
        if (getSync)
        {
            return SyncedLyrics != null && SyncedLyrics.Count > 0
                ? string.Join(Environment.NewLine, SyncedLyrics.Select(x => x.ToString()))
                : string.Empty;
        }
        else
        {
            return UnsyncedLyrics ?? string.Empty;
        }
    }
    
    /// <summary>
    /// Shows the text as unsynchronized lyrics without making it part of the file (see "IsPreview")
    /// </summary>
    public void SetPreview(string text)
    {
        Update(text, LyricsInfo.LyricsFormat.UNSYNCHRONIZED);
        _previewText = UnsyncedLyrics;
    }
    
    public void ClearPreview()
    {
        if (IsPreview)
        {
            Update(null, LyricsInfo.LyricsFormat.UNSYNCHRONIZED);
        }
    }
    
    public void Update(string? text, LyricsInfo.LyricsFormat? format = null)
    {
        _previewText = null;
        var sanitized = Sanitize(text);
        
        // the caller gave no format: detect it from the text
        if (format == null)
        {
            if (!string.IsNullOrWhiteSpace(sanitized))
            {
                // the user typed something: work out the format from the text
                format = DetectFormat(sanitized);
            }
            else
            {
                // the user cleared the box: clear whatever it was showing
                if (SyncedLyrics != null)
                {
                    // box was showing synced lyrics (synced has priority)
                    format = LyricsInfo.LyricsFormat.LRC;
                }
                else
                {
                    if (UnsyncedLyrics != null)
                    {
                        // box was showing unsynced lyrics
                        format = LyricsInfo.LyricsFormat.UNSYNCHRONIZED;
                    }
                    else
                    {
                        // nothing in the model, nothing to clear
                    }
                }
            }
        }
        
        switch (format)
        {
            case LyricsInfo.LyricsFormat.LRC:
                SyncedLyrics = !string.IsNullOrWhiteSpace(sanitized)
                    ? ParseSyncedLyrics(sanitized) 
                    : null;
                break;
            case LyricsInfo.LyricsFormat.UNSYNCHRONIZED:
                UnsyncedLyrics = !string.IsNullOrWhiteSpace(sanitized)
                    ? sanitized
                    : null;
                break;
            default:
                // do nothing
                break;
        }
    }
    
    private static LyricsInfo.LyricsFormat DetectFormat(string text)
    {
        foreach (var line in text.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries))
        {
            if (LrcLineRegex.IsMatch(line.Trim()))
            {
                return LyricsInfo.LyricsFormat.LRC;
            }
        }
        // any other text is unsynchronized lyrics
        return LyricsInfo.LyricsFormat.UNSYNCHRONIZED;
    }
    
    private static List<SyncLyricLine>? ParseSyncedLyrics(string text)
    {
        var result = new List<SyncLyricLine>();
        if (!string.IsNullOrWhiteSpace(text))
        {
            TimeSpan? activeTimestamp = null;
            var textBuffer = new StringBuilder();
            foreach (var line in text.Split(Environment.NewLine))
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
                    
                    var lineText = match.Groups["text"].Value;
                    if (lineText.StartsWith(' '))
                    {
                        // keep exactly 1 whitespace between "]" and "LyricText"
                        lineText = lineText.Substring(1);
                    }
                    textBuffer.Append(lineText);
                }
                else
                {
                    if (activeTimestamp.HasValue)
                    {
                        textBuffer.AppendLine();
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
    
    private static string Sanitize(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }
        else
        {
            return value
                .Replace("\\n", "\n")
                // .Replace("\u2028", "\n") // see comment inside `TrackLyrics` (use code search for "u2028")
                .Replace("\uFEFF", string.Empty) // ZWNBSP (Zero-Width No-Break Space)
                .Replace("\u200B", string.Empty) // Zero-Width Space (ZWSP)
                .Replace("\u00A0", " ") // No-Break Space (NBSP)
                .ReplaceLineEndings();
        }
    }
}