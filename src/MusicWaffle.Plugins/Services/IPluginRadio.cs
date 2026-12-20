using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Plugins.Services;

/// <summary>
/// The radio station that is playing. The player keeps its last minutes in memory (the user's "Online radio buffer" setting decides how many).
/// A plugin can see how much is held and take a copy of the end of it
/// </summary>
public interface IPluginRadio
{
    /// <summary>
    /// How many seconds of the playing station are held in memory now; 0 when no station is playing. Permission: radio.buffer
    /// </summary>
    public double BufferedSeconds { get; }
    
    /// <summary>
    /// Saves the last seconds of the playing station to the stream as an MP3. The stream is not closed and its position stays where it was left;
    /// a stream that can seek gets the length written into the file.
    /// A station that sends MP3 is copied unchanged. Any other station (and an MP3 without a bitrate in its frames) is decoded and encoded again
    /// at the station's bitrate, mapped to 320, 256, 192 or 128 kbps (224 gives 192; below 128 it stays as rounded).
    /// If fewer seconds are held than asked for, you get what is held. The clip stays in memory until the call ends, even when the buffer moves on.
    /// Runs on a thread of its own, so playback goes on; several calls may run at the same time.
    /// Throws InvalidOperationException (no station is playing, or less than a second is held), ArgumentOutOfRangeException ("seconds" is 0 or below)
    /// and OperationCanceledException (cancelled or plugin stopped; what was written is incomplete). Permission: radio.buffer
    /// </summary>
    /// <param name="seconds">How many of the last seconds to write</param>
    /// <param name="destination">Where to write the MP3</param>
    /// <param name="progress">Receives the progress from 0 to 1 (1 when everything is written). May be called on any thread</param>
    /// <param name="cancel">Cancelling it ends the call</param>
    public Task<RadioClipInfo> GetClipAsync(double seconds, Stream destination, IProgress<double>? progress = null, CancellationToken cancel = default);
}
