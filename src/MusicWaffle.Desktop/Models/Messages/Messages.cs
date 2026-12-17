using System.Collections.Generic;
using MusicWaffle.Core.Audio.Models.Playback;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.Plugins;

namespace MusicWaffle.Desktop.Models.Messages;

internal static class Messages
{
    /// <summary>
    /// Table -> Queue
    /// </summary>
    public sealed record QueueRequest(IMediaItem Item, TableAction Action);
    
    /// <summary>
    /// Table (multiple) -> Queue
    /// </summary>
    public sealed record QueueBatchRequest(IReadOnlyList<IMediaItem> Items, IMediaItem Target, TableAction Action);
    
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
    /// Queue -> Player
    /// </summary>
    public sealed record StopRequested;
    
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
    /// Details, TrackEditor -> PlayerService, ContentTable, Queue, PlaybackControls
    /// </summary>
    public sealed record TrackTwoStageUpdate(Track Track, bool Begin);
    
    /// <summary>
    /// Settings -> Player
    /// </summary>
    public sealed record PlaybackDeviceChanged;
    
    /// <summary>
    /// Settings -> Table
    /// </summary>
    public sealed record TableRowDensityChanged;
    
    /// <summary>
    /// DB -> Table
    /// </summary>
    public sealed record RadioStationsChanged;
    
    /// <summary>
    /// Menu -> Body
    /// </summary>
    public sealed record LibraryChanged;
    
    /// <summary>
    /// Service -> Queue
    /// </summary>
    public sealed record ItemDeleted(IMediaItem Item);
    
    /// <summary>
    /// Service -> Queue
    /// </summary>
    public sealed record TrackMoved(string OldLocation, Track Track);
    
    /// <summary>
    /// Converter, Trimmer, AddPlaylist, PlaylistEditor -> Body
    /// </summary>
    public sealed record FolderContentChanged(string Directory);
    
    /// <summary>
    /// Table menu, Hotkey -> Body
    /// </summary>
    public sealed record RefreshRequested;
    
    /// <summary>
    /// Trimmer -> Player
    /// </summary>
    public sealed record PauseRequested;
    
    /// <summary>
    /// TrackEditor -> Body
    /// </summary>
    public sealed record AlbumRatingChanged(Track Track);
    
    /// <summary>
    /// PluginManager -> Settings
    /// </summary>
    public sealed record PluginStatusChanged(PluginHandle Plugin);
}
