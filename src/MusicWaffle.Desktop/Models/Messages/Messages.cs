using System.Collections.Generic;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Desktop.Models.Player;

namespace MusicWaffle.Desktop.Models.Messages;

internal static class Messages
{
    /// <summary>
    /// Table -> Queue
    /// </summary>
    internal sealed record QueueRequest(IMediaItem Item, TableToQueueAction Action);
    
    /// <summary>
    /// Table [double-click] -> Queue
    /// </summary>
    public sealed record QueueRebuildRequest(IReadOnlyList<IMediaItem> Items, IMediaItem Start);
    
    /// <summary>
    /// Queue -> Player
    /// </summary>
    public sealed record ActiveItemChanged(IMediaItem? Item);
    
    /// <summary>
    /// Queue -> Player
    /// </summary>
    public sealed record PlayRequested;
    
    /// <summary>
    /// Player -> Queue, Main
    /// </summary>
    public sealed record ItemEnded(IMediaItem Item);
    
    /// <summary>
    /// Queue -> Player
    /// </summary>
    public sealed record QueueEnded;
    
    /// <summary>
    /// Controls -> Body
    /// </summary>
    public sealed record LocateRequest(IMediaItem Item);
    
    /// <summary>
    /// Details | EditorWindow -> PlayerService, ContentTable, Queue, PlaybackControls
    /// </summary>
    public sealed record TrackUpdateBegin(Track Track);
    
    /// <summary>
    /// Details | EditorWindow -> PlayerService, ContentTable, Queue, PlaybackControls
    /// </summary>
    public sealed record TrackUpdateEnd(Track Track);
}

