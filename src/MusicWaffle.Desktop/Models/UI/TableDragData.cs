using System.Collections.Generic;
using Avalonia.Input;
using MusicWaffle.Core.Audio.Models.Playback;

namespace MusicWaffle.Desktop.Models.UI;

/// <summary>
/// What a drag of table rows carries inside the app: the tracks, in the order of the table
/// </summary>
internal sealed class TableDragData
{
    public static readonly DataFormat<TableDragData> Format = DataFormat.CreateInProcessFormat<TableDragData>("MusicWaffle.TableDragData");
    
    public IReadOnlyList<IMediaItem> Items { get; }
    
    public TableDragData(IReadOnlyList<IMediaItem> items)
    {
        Items = items;
    }
}