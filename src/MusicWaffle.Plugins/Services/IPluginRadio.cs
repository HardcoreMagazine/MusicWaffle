using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Plugins.Services;

/// <summary>
/// The radio station that is played. The player holds its last minutes in memory (the "Online radio buffer" setting of the user decides how many):
/// a plugin can see how much that is and take a copy of the end of it
/// </summary>
public interface IPluginRadio
{
    /// <summary>
    /// How much of the station that is played is held in memory now, in seconds: 0 when no station is played. Permission: radio.buffer
    /// </summary>
    public double BufferedSeconds { get; }
    
    /// <summary>
    /// Writes the last seconds that are held of the station that is played to the stream, as an MP3 file. The stream is not closed, and the position of it
    /// is where it was left: a stream that can seek gets the length written into the file.
    /// A station that sends MP3 is copied as it came. Any other (and an MP3 without a bitrate in its frames) is decoded and encoded again,
    /// at the bitrate of the station: rounded to one that MP3 has and then down to 320, 256, 192 or 128 kbps (224 gives 192; below 128 it stays as rounded).
    /// More seconds than are held give what is held. The part that is written is kept in memory until the call ends, even when the buffer moves on.
    /// Runs on a thread of its own: the playback goes on. Several calls may run at the same time.
    /// Fails with InvalidOperationException when no station is played, or when less than a second is held;
    /// with ArgumentOutOfRangeException when "seconds" is 0 or below; with OperationCanceledException when cancelled or when the plugin is stopped
    /// (what was written is not complete then). Permission: radio.buffer
    /// </summary>
    /// <param name="seconds">How many of the last seconds to write</param>
    /// <param name="destination">Where to write the MP3</param>
    /// <param name="progress">Told how much is done, from 0 to 1 (1 when everything is written). May be called on any thread</param>
    /// <param name="cancel">Cancelling it ends the call</param>
    public Task<RadioClipInfo> GetClipAsync(double seconds, Stream destination, IProgress<double>? progress = null, CancellationToken cancel = default);
}
