namespace MusicWaffle.Core.Audio.Models.Clips;

/// <summary>
/// Encodes the sound of a clip into a stream. Disposing it without Finish ends the stream too, but does not tell when that fails
/// </summary>
internal interface IClipEncoder : IDisposable
{
    /// <summary>
    /// Takes the samples (interleaved, as many channels as the encoder was opened with)
    /// </summary>
    public void Encode(Span<float> samples);
    
    /// <summary>
    /// Writes what the encoder still holds and ends the stream. Fails when that is not possible
    /// </summary>
    public void Finish();
}