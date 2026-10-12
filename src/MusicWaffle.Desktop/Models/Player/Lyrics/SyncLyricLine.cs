using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MusicWaffle.Desktop.Models.Player.Lyrics;

internal partial class SyncLyricLine : ObservableObject
{
    public TimeSpan Timestamp { get; init; }
    public string Text { get; init; }
    
    [ObservableProperty]
    private bool _isActive;
    
    public SyncLyricLine(TimeSpan ts, string text)
    {
        Timestamp = ts;
        Text = text;
    }

    public SyncLyricLine(int ms, string text) : this(TimeSpan.FromMilliseconds(ms), text)
    {
        // uses base
    }
    
    public override string ToString()
    {
        return $@"[{Timestamp:mm\:ss\.fff}] {Text}";
    }
}