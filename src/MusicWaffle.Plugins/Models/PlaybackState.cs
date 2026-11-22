namespace MusicWaffle.Plugins.Models;

public enum PlaybackState
{
    Stopped,
    Playing,
    /// <summary>
    /// Not playing, but the position is not at the start
    /// </summary>
    Paused
}
