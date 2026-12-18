namespace MusicWaffle.Core.Audio.Models.Playback;

public interface IPlayer
{
    public PlaybackState State { get; }
    public double Duration { get; }
    public double Position { get; set; }
    
    public void Play(IMediaItem mediaItem);
    public void Pause();
    public void Resume();
    public void Stop();
    public void SetVolume(double value);
}