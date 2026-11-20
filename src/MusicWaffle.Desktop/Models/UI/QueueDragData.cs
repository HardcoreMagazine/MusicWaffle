using System.Collections.Generic;
using Avalonia.Input;

namespace MusicWaffle.Desktop.Models.UI;

/// <summary>
/// What a drag of queue rows carries inside the app: the rows, in the order of the queue
/// </summary>
internal sealed record QueueDragData(IReadOnlyList<QueueItem> Items)
{
    public static readonly DataFormat<QueueDragData> Format = DataFormat.CreateInProcessFormat<QueueDragData>("MusicWaffle.QueueDragData");
}