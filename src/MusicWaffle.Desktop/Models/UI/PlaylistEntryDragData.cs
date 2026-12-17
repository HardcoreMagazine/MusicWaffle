using System.Collections.Generic;
using Avalonia.Input;
using MusicWaffle.Core.Audio.Models.Playback;

namespace MusicWaffle.Desktop.Models.UI;

/// <summary>
/// What a drag of rows of the playlist editor carries inside the app: the entries, in the order of the list
/// </summary>
internal sealed class PlaylistEntryDragData
{
    public static readonly DataFormat<PlaylistEntryDragData> Format = 
        DataFormat.CreateInProcessFormat<PlaylistEntryDragData>("MusicWaffle.PlaylistEntryDragData");
    
    public IReadOnlyList<PlaylistEntry> Items { get; }
    
    public PlaylistEntryDragData(IReadOnlyList<PlaylistEntry> items)
    {
        Items = items;
    }
}