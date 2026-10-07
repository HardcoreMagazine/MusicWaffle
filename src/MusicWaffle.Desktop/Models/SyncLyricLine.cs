using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MusicWaffle.Desktop.Models;

internal partial class SyncLyricLine : ObservableObject
{
    public TimeSpan Timestamp { get; init; }
    public string Text { get; init; }
    
    [ObservableProperty]
    private bool _isActive;
    
    public SyncLyricLine(int milliseconds, string text)
    {
        Timestamp = TimeSpan.FromMilliseconds(milliseconds);
        Text = !string.IsNullOrWhiteSpace(text) 
            ? text 
            : string.Empty;
    }
    
    public SyncLyricLine(TimeSpan timestamp, string text)
    {
        Timestamp = timestamp;
        Text = text;
    }
    
    /// <summary>
    /// Prints lyric line in format: '[timestamp] text'
    /// </summary>
    public override string ToString()
    {
        return $"[{Timestamp:mm\\:ss\\.fff}] {Text}";
    }
}