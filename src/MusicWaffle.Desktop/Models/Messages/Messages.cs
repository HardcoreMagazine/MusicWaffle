using System.Collections.Generic;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Services.Plugins;

namespace MusicWaffle.Desktop.Models.Messages;

internal static class Messages
{
    /// <summary>
    /// Table -> Queue
    /// </summary>
    public sealed record QueueRequest(IMediaItem Item, TableAction Action);
    
    /// <summary>
    /// Table -> Queue: several rows at once ("Items" in the order of the table, "Target" is the row the menu was opened on)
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
    /// DB -> Table
    /// </summary>
    public sealed record RadioStationsChanged;
    
    /// <summary>
    /// Service -> Queue
    /// </summary>
    public sealed record ItemDeleted(IMediaItem Item);
    
    /// <summary>
    /// Service -> Queue: the file of the track was moved ("Track" is at its new place already, "OldLocation" is where it was)
    /// </summary>
    public sealed record TrackMoved(string OldLocation, Track Track);
    
    /// <summary>
    /// Converter, Trimmer, AddPlaylist, PlaylistEditor -> Body
    /// </summary>
    public sealed record FolderContentChanged(string Directory);
    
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
