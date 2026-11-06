using System.Collections.Generic;
using MusicWaffle.Desktop.Models.UI;

namespace MusicWaffle.Desktop.Models.Player;

/// <summary>
/// Current player session
/// </summary>
internal sealed class ActiveSession
{
    // navigation
    public NavigationTarget? ActiveTarget { get; set; } = null;
    public List<DynamicTreeNode> DirectoryNodes { get; set; } = [];
    
    // queue
    public List<string> Queue { get; set; } = [];
    public List<int> UnshuffledQueueIndexes { get; set; } = [];
    public int ActiveItemIndex { get; set; } = -1;
    public double ActiveItemPosition { get; set; } = 0d;
    public bool ShuffleEnabled { get; set; } = false;
    public Repeat RepeatMode { get; set; } = Repeat.Off;
    
    // player
    public bool Muted { get; set; } = false;
    public double Volume { get; set; } = 50d; // either current or last volume; based on 'Muted' flag
}