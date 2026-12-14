using MusicWaffle.Core.Diagnostics;
using SoundFlow.Enums;
using SoundFlow.Interfaces;
using SoundFlow.Metadata.Models;
using SoundFlow.Structs;

namespace MusicWaffle.Core.Audio.Output;

/// <summary>
/// Feeds a SoundFlow player from a file. SoundFlow's own stream provider hides the channel count of the decoder,
/// and it does not guard the decoder: the native one must not decode and seek at the same time
/// </summary>
internal sealed class DecoderDataProvider : ISoundDataProvider
{
    public event EventHandler<EventArgs>? EndOfStreamReached;
    public event EventHandler<PositionChangedEventArgs>? PositionChanged;
    
    public int Length => _decoder.Length;
    public bool CanSeek => _stream.CanSeek;
    public SampleFormat SampleFormat => _decoder.SampleFormat;
    public int SampleRate => _decoder.SampleRate;
    public SoundFormatInfo? FormatInfo => null;
    
    /// <summary>
    /// What the decoder produces: the rate and the channels are the ones of the file
    /// </summary>
    public AudioFormat Format => new()
    {
        Format = SampleFormat.F32,
        Channels = _decoder.Channels,
        Layout = AudioFormat.GetLayoutFromChannels(_decoder.Channels),
        SampleRate = _decoder.SampleRate
    };
    
    public int Position { get; private set; }
    public bool IsDisposed { get; private set; }
    
    /// <summary>
    /// Samples (all channels together) after which the sound ends, -1 = the end of the file
    /// </summary>
    public int EndLimit { get; set; } = -1;
    
    private readonly ISoundDecoder _decoder;
    private readonly Stream _stream;
    private readonly object _lock = new();
    
    private DecoderDataProvider(ISoundDecoder decoder, Stream stream)
    {
        _decoder = decoder;
        _stream = stream;
        _decoder.EndOfStreamReached += OnEndOfStream;
    }
    
    /// <summary>
    /// Throws when the file can not be opened or decoded
    /// </summary>
    public static DecoderDataProvider Open(string path)
    {
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 65536);
        try
        {
            return new DecoderDataProvider(AudioHost.Engine.CreateDecoder(stream, out _), stream);
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }
    
    public int ReadBytes(Span<float> buffer)
    {
        lock (_lock)
        {
            if (IsDisposed)
            {
                return 0;
            }
            
            if (EndLimit >= 0)
            {
                var left = EndLimit - Position;
                if (left <= 0)
                {
                    return 0;
                }
                buffer = buffer[..Math.Min(buffer.Length, left)];
            }
            
            try
            {
                var count = _decoder.Decode(buffer);
                Position += count;
                PositionChanged?.Invoke(this, new PositionChangedEventArgs(Position));
                return count;
            }
            catch (Exception ex)
            {
                // runs on the audio thread: an exception here would take the whole app down. The sound ends instead
                Log.Write(LogType.ERROR, $"[DecoderDataProvider] Failed to decode: '{ex.Message}'");
                return 0;
            }
        }
    }
    
    public void Seek(int offset)
    {
        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(IsDisposed, this);
            if (!_decoder.Seek(offset))
            {
                Log.Write(LogType.ERROR, $"[DecoderDataProvider] Failed to seek to the sample {offset}");
            }
            
            Position = offset;
            PositionChanged?.Invoke(this, new PositionChangedEventArgs(Position));
        }
    }
    
    public void Dispose()
    {
        lock (_lock)
        {
            if (!IsDisposed)
            {
                IsDisposed = true;
                _decoder.EndOfStreamReached -= OnEndOfStream;
                _decoder.Dispose();
                _stream.Dispose();
            }
        }
    }
    
    private void OnEndOfStream(object? sender, EventArgs args) => EndOfStreamReached?.Invoke(this, args);
}
