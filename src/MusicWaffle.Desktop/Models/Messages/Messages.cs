using MusicWaffle.Core.Audio.Models;

namespace MusicWaffle.Desktop.Models.Messages;

internal static class Messages
{
    internal sealed record QueueRequest(IMediaItem Item, QueueAction Action);
    //TBA
}

