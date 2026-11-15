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
    /// Options: encoder command-line style options, null = encoder defaults.
    /// Start/End: the part of the source to encode in seconds, the whole file by default
    /// </summary>
    public static void Convert(string source, string target, FileFormat format, string? options, double start = 0d, double? end = null)
    {
        // _ = BassEnc.Version;
        
        // seeking in MP3 is only exact after a pre-scan
        var trimmed = start > 0d || end != null;
        
        // lossy encoders get float samples, lossless targets get 16-bit
        var lossless = format is FileFormat.FLAC or FileFormat.WAV;
        var flags = lossless ? BassFlags.Decode : BassFlags.Decode | BassFlags.Float;
        var stream = Bass.CreateStream(source, 0, 0, trimmed ? flags | BassFlags.Prescan : flags);
        if (stream == 0)
        {
            throw new InvalidOperationException($"Cannot open the source: {Bass.LastError}");
        }
        
        try
        {
            // bytes left to encode: no limit unless the end of the range is set
            var remaining = long.MaxValue;
            if (trimmed)
            {
                var from = Bass.ChannelSeconds2Bytes(stream, start);
                if (start > 0d && !Bass.ChannelSetPosition(stream, from))
                {
                    throw new InvalidOperationException($"Cannot seek in the source: {Bass.LastError}");
                }
                if (end != null)
                {
                    remaining = Bass.ChannelSeconds2Bytes(stream, end.Value) - from;
                    if (remaining <= 0)
                    {
                        throw new ArgumentException("The range to encode is empty");
                    }
                }
            }
            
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
            while (remaining > 0)
            {
                var read = Bass.ChannelGetData(stream, buffer, (int)Math.Min(buffer.Length, remaining));
                if (read <= 0)
                {
                    break;
                }
                remaining -= read;
            }
            
            // the loop also ends when the stream died (e.g. the player re-initialized BASS):
            // only the end of the range or 'ended' is a full file
            var completed = remaining <= 0 || Bass.LastError == Errors.Ended;
            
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