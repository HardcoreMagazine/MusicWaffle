using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MusicWaffle.Desktop.Models;

internal partial class SyncLyricLine : ObservableObject
{
    public TimeSpan Timestamp { get; init; }
    public string Text { get; init; }
    public bool IsMetadataTag { get; init; }
    
    [ObservableProperty]
    private bool _isActive;
    
    public SyncLyricLine(TimeSpan ts, string text, bool isMetadataTag = false)
    {
        Timestamp = ts;
        Text = text;
        IsMetadataTag = isMetadataTag;
    }
    
    public SyncLyricLine(int ms, string text, bool isMetadataTag = false) 
        : this(TimeSpan.FromMilliseconds(ms), text, isMetadataTag) {}
    
    public override string ToString()
    {
        if (IsMetadataTag)
        {
            return Text;
        }
        else
        {
            return $@"[{Timestamp:mm\:ss\.fff}] {Text}";
        }
    }
}