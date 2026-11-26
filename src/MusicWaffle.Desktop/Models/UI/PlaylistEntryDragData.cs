using System.Collections.Generic;
using Avalonia.Input;
using MusicWaffle.Core.Audio.Models;

namespace MusicWaffle.Desktop.Models.UI;

/// <summary>
/// What a drag of rows of the playlist editor carries inside the app: the entries, in the order of the list
/// </summary>
internal sealed record PlaylistEntryDragData(IReadOnlyList<PlaylistEntry> Items)
{
    public static readonly DataFormat<PlaylistEntryDragData> Format = 
        DataFormat.CreateInProcessFormat<PlaylistEntryDragData>("MusicWaffle.PlaylistEntryDragData");
}