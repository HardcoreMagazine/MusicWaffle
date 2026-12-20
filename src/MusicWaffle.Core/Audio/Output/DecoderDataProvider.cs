using MusicWaffle.Core.Diagnostics;
using SoundFlow.Enums;
using SoundFlow.Interfaces;
using SoundFlow.Metadata.Models;
using SoundFlow.Structs;

namespace MusicWaffle.Core.Audio.Output;

/// <summary>
/// Feeds a SoundFlow player from a file. SoundFlow's own stream provider hides the decoder's channel count and does not guard the decoder,
/// but the native decoder must not decode and seek at the same time
/// </summary>
internal sealed class DecoderDataProvider : ISoundDataProvider
{
    public event EventHandler<EventArgs>? EndOfStreamReached;
    public event EventHandler<PositionChangedEventArgs>? PositionChanged;
    
    public int Length => _decoder.Length;
    public bool CanSeek => _stream.CanSeek;
    
    /// <summary>
    /// True when the file stays open while the sound plays, so nobody else can write it. A small file is read into memory instead
    /// </summary>
    public bool HoldsFile => _stream is FileStream;
    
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
    /// The number of samples (all channels together) after which the sound ends; -1 means the end of the file
    /// </summary>
    public int EndLimit { get; set; } = -1;
    
    // the sound begins and ends with a ramp of 1/100 of a second: a sound that starts or stops at once is heard as a click
    private const int RampsPerSecond = 100;
    // a file up to this size is read into memory at the open and closed at once: it can be saved or moved while it plays
    private const long MaxMemoryBytes = 128L * 1024 * 1024;
    private readonly ISoundDecoder _decoder;
    private readonly Stream _stream;
    private readonly object _lock = new();
    private int _rampedFrames = 0; // frames of the start ramp already played; opening the file or the last seek restarts it
    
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
        var stream = OpenStream(path);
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
                if (count > 0)
                {
                    Ramp(buffer[..count], count < buffer.Length);
                }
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
            _rampedFrames = 0;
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
    
    /// <summary>
    /// A file up to the limit is read into memory and closed. A larger one is read from the disk as it plays: its stream holds the file
    /// </summary>
    private static Stream OpenStream(string path)
    {
        var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 65536);
        try
        {
            Stream stream = file;
            if (file.Length <= MaxMemoryBytes)
            {
                var data = new byte[file.Length];
                file.ReadExactly(data);
                stream = new MemoryStream(data, writable: false);
                file.Dispose();
            }
            return stream;
        }
        catch
        {
            file.Dispose();
            throw;
        }
    }
    
    private void OnEndOfStream(object? sender, EventArgs args) => EndOfStreamReached?.Invoke(this, args);
    
    /// <param name="samples">The samples that were read; they start at "Position"</param>
    /// <param name="decoderEnded">Whether the decoder had less to give than was asked, which means this is the end of the file</param>
    private void Ramp(Span<float> samples, bool decoderEnded)
    {
        var channels = _decoder.Channels;
        var rampFrames = Math.Max(1, _decoder.SampleRate / RampsPerSecond);
        
        // where the sound ends: the limit set for a part of the file, else the length of the file, else where the decoder ran out
        var end = EndLimit >= 0 ? EndLimit : Length;
        if (decoderEnded)
        {
            end = end > 0 ? Math.Min(end, Position + samples.Length) : Position + samples.Length;
        }
        
        var inEndRamp = end > 0 && end - Position - samples.Length < rampFrames * channels;
        if (_rampedFrames < rampFrames || inEndRamp)
        {
            for (var i = 0; i < samples.Length; i += channels)
            {
                var gain = 1f;
                if (_rampedFrames < rampFrames)
                {
                    gain = (float)_rampedFrames / rampFrames;
                    _rampedFrames++;
                }
                
                if (end > 0)
                {
                    var framesLeft = (end - Position - i) / channels;
                    if (framesLeft < rampFrames)
                    {
                        gain *= Math.Max(0, framesLeft) / (float)rampFrames;
                    }
                }
                
                for (var channel = 0; channel < channels && i + channel < samples.Length; channel++)
                {
                    samples[i + channel] *= gain;
                }
            }
        }
    }
}
