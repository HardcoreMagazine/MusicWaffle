using System.Collections.Generic;
using MusicWaffle.Core.Audio.Models.Playback;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.Plugins;

namespace MusicWaffle.Desktop.Models.Messages;

internal static class Messages
{
    /// <summary>
    /// Table, Search, editors, LyricsMapper, Player, Plugins -> Queue, Body, Plugins
    /// </summary>
    public sealed record QueueRequest(IMediaItem Item, TableAction Action);
    
    /// <summary>
    /// Table (multiple) -> Queue
    /// </summary>
    public sealed record QueueBatchRequest(IReadOnlyList<IMediaItem> Items, IMediaItem Target, TableAction Action);
    
    /// <summary>
    /// Table [double-click], Search, Plugins -> Queue
    /// </summary>
    public sealed record QueueRebuildRequest(IReadOnlyList<IMediaItem> Items, IMediaItem Start);
    
    /// <summary>
    /// Queue -> Player, Plugins
    /// </summary>
    public sealed record ActiveItemChanged(IMediaItem? Item);
    
    /// <summary>
    /// Queue, Plugins -> Player
    /// </summary>
    public sealed record PlayRequested;

    /// <summary>
    /// Queue, Plugins -> Player
    /// </summary>
    public sealed record StopRequested;
    
    /// <summary>
    /// Player -> Queue, Plugins
    /// </summary>
    public sealed record ItemEnded(IMediaItem Item);
    
    /// <summary>
    /// Queue -> Player
    /// </summary>
    public sealed record QueueEnded;
    
    /// <summary>
    /// Controls, Queue, Search -> Body
    /// </summary>
    public sealed record LocateRequest(IMediaItem Item);
    
    /// <summary>
    /// TrackEditor, LyricsMapper, Queue, TrackMoveService, Plugins -> PlayerService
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
    /// Table, Search -> Queue
    /// </summary>
    public sealed record ItemDeleted(IMediaItem Item);
    
    /// <summary>
    /// Service -> Queue, Body
    /// </summary>
    public sealed record TrackMoved(string OldLocation, Track Track);
    
    /// <summary>
    /// Converter, Trimmer, AddPlaylist, PlaylistEditor, Table, Service -> Body
    /// </summary>
    public sealed record FolderContentChanged(string Directory);
    
    /// <summary>
    /// Table menu, Header menu, Hotkey -> Body
    /// </summary>
    public sealed record RefreshRequested;
    
    /// <summary>
    /// Trimmer, LyricsMapper, Plugins -> Player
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
