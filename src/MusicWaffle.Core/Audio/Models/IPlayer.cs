namespace MusicWaffle.Core.Audio.Models;

public interface IPlayer
{
    public PlaybackState State { get; private protected set; }
    public double Duration { get; }
    public double Position { get; private protected set; }
    
    public void Play(IMediaItem mediaItem);
    public void Pause();
    public void Resume();
    public void Stop();
}