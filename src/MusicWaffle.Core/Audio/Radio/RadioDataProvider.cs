using SoundFlow.Enums;
using SoundFlow.Interfaces;
using SoundFlow.Metadata.Models;
using SoundFlow.Structs;

namespace MusicWaffle.Core.Audio.Radio;

/// <summary>
/// Feeds a SoundFlow player from the queue of a radio stream. Runs on the audio thread, so it never waits for the network.
/// When the queue runs dry the player gets silence, and sound comes back only after the queue has filled up again (sound in crumbs is worse than a pause).
/// While paused it also gets silence, and the queue is left as it is
/// </summary>
internal sealed class RadioDataProvider : ISoundDataProvider
{
    public event EventHandler<EventArgs>? EndOfStreamReached;
    public event EventHandler<PositionChangedEventArgs>? PositionChanged;
    
    public int Position => 0;
    public int Length => 0; // 0 tells SoundFlow this is a live stream that does not end
    public bool CanSeek => false;
    public SampleFormat SampleFormat => SampleFormat.F32;
    public int SampleRate => _format.SampleRate;
    public SoundFormatInfo? FormatInfo => null;
    public bool IsDisposed => _isDisposed;
    
    public bool IsPaused
    {
        get => _isPaused;
        set => _isPaused = value;
    }
    
    private readonly PcmRing _ring;
    private readonly AudioFormat _format;
    private readonly int _prebuffer;
    private volatile bool _isDisposed;
    private volatile bool _isPaused;
    private bool _buffering = true;
    
    /// <param name="ring">The decoded sound</param>
    /// <param name="format">The format of the sound in the queue</param>
    /// <param name="prebuffer">Samples (all channels together) that must be in the queue before the sound starts</param>
    public RadioDataProvider(PcmRing ring, AudioFormat format, int prebuffer)
    {
        _ring = ring;
        _format = format;
        _prebuffer = prebuffer;
    }
    
    /// <summary>
    /// Always fills the whole buffer (a live stream has no end, so 0 would not signal one)
    /// </summary>
    public int ReadBytes(Span<float> buffer)
    {
        var read = 0;
        if (!_isDisposed && !_isPaused)
        {
            if (_buffering && (_ring.Count >= _prebuffer || _ring.IsCompleted))
            {
                _buffering = false;
            }
            
            if (!_buffering)
            {
                read = _ring.Read(buffer);
                _buffering = read < buffer.Length && !_ring.IsCompleted;
            }
        }
        
        buffer[read..].Clear();
        return buffer.Length;
    }
    
    public void Seek(int offset)
    {
        throw new NotSupportedException("A live stream can not be sought");
    }
    
    public void Dispose()
    {
        _isDisposed = true;
    }
}