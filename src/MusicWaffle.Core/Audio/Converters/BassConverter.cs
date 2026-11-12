using ManagedBass;
using ManagedBass.Enc;
using MusicWaffle.Core.Audio.Models;

namespace MusicWaffle.Core.Audio.Converters;

/// <summary>
/// Converts audio files with BASS (decode) and BASSenc (encode).
/// Relies on the player: BASS has to be initialized and its decoder plugins loaded
/// </summary>
public static class BassConverter
{
    /// <summary>
    /// Blocking, call from a background thread.
    /// Handle with care: throws when the conversion failed.
    /// Options: encoder command-line style options, null = encoder defaults
    /// </summary>
    public static void Convert(string source, string target, FileFormat format, string? options)
    {
        //CLAIM UNVERIFIED, TESTING IS REQUIRED:
        // the format encoders depend on BASSenc: make sure its loaded
        // _ = BassEnc.Version;
        
        // lossy encoders get float samples, lossless targets get 16-bit
        var lossless = format is FileFormat.FLAC or FileFormat.WAV;
        var stream = Bass.CreateStream(source, 0, 0, lossless ? BassFlags.Decode : BassFlags.Decode | BassFlags.Float);
        if (stream == 0)
        {
            throw new InvalidOperationException($"Cannot open the source: {Bass.LastError}");
        }
        
        try
        {
            var encoder = format switch
            {
                FileFormat.FLAC => BassEnc_Flac.Start(stream, options, EncodeFlags.Default, target),
                FileFormat.MP3 => BassEnc_Mp3.Start(stream, options, EncodeFlags.Default, target),
                FileFormat.OGG => BassEnc_Ogg.Start(stream, options, EncodeFlags.Default, target),
                FileFormat.OPUS => BassEnc_Opus.Start(stream, options, EncodeFlags.Default, target),
                FileFormat.AIFF => BassEnc.EncodeStart(stream, target, EncodeFlags.PCM | EncodeFlags.AIFF, (EncodeProcedure)null!),
                _ => BassEnc.EncodeStart(stream, target, EncodeFlags.PCM, (EncodeProcedure)null!),
            };
            if (encoder == 0)
            {
                throw new InvalidOperationException($"Cannot start the encoder: {Bass.LastError}");
            }
            
            // pulling decoded data through the stream feeds the encoder
            var buffer = new byte[64 * 1024];
            while (Bass.ChannelGetData(stream, buffer, buffer.Length) > 0)
            {
            }
            
            // the loop also ends when the stream died (e.g. the player re-initialized BASS): only 'ended' is a full file
            var completed = Bass.LastError == Errors.Ended;
            
            BassEnc.EncodeStop(encoder);
            if (!completed)
            {
                throw new InvalidOperationException($"Decoding stopped early: {Bass.LastError}");
            }
        }
        finally
        {
            Bass.StreamFree(stream);
        }
    }
}