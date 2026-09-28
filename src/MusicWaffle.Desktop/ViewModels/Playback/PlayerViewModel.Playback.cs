using System;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Core.Audio;
using MusicWaffle.Desktop.Models;

namespace MusicWaffle.Desktop.ViewModels.Playback;

internal partial class PlayerViewModel
{
    [ObservableProperty]
    private bool _playing = false; // should always be initialized with FALSE

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ActiveTrack))]
    [NotifyPropertyChangedFor(nameof(ActiveTrackFullName))]
    [NotifyPropertyChangedFor(nameof(ActiveTrackFileInfo))]
    [NotifyPropertyChangedFor(nameof(QueuePlaytimeRemaining))]
    private int _activeTrackIndex;
        
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(QueuePlaytimeRemaining))]
    private double _activeTrackPlaytime;
    
    private int _activeLyricIndex = -1;
    
    public event Action<SyncLyricLine>? ActiveLyricChanged;
    
    public void SeekToLyric(SyncLyricLine? line)
    {
        if (line != null)
        {
            ActiveTrackPlaytime = line.Timestamp.TotalSeconds;
        }
    }
    
    partial void OnActiveTrackIndexChanged(int oldValue, int newValue)
    {
        if (oldValue >= 0 && oldValue < Queue.Count)
        {
            Queue[oldValue].IsActive = false;
        }
        
        if (newValue >= 0 && newValue < Queue.Count)
        {
            Queue[newValue].IsActive = true;
        }
        
        ActiveTrackPlaytime = 0d;
        
        if (ActiveTrack != null)
        {
            // notify change on valid ActiveTrack 
            OnPropertyChanged(nameof(ActiveTrack));
        }
        
        // after '_bassPlayer' is initialized:
        // if currently paused|playing -> release (stop) playback
        if (_bassPlayer != null && _bassPlayer.State != PlaybackState.Stopped)
        {
            _bassPlayer.Stop();
            
            // then: if currently playing -> play new track
            if (ActiveTrack != null && Playing)
            {
                _bassPlayer.Play(ActiveTrack.FullPath);
            }
        }
    }
    
    partial void OnPlayingChanged(bool value)
    {
        if (value) // play
        {
            _progressTimer.Start();
            if (_bassPlayer.State == PlaybackState.Paused)
            {
                if (ActiveTrack != null)
                {
                    _bassPlayer.Resume();
                }
                else
                {
                    _bassPlayer.Stop();
                }
            }
            else
            {
                if (ActiveTrack != null)
                {
                    UpdateTrackDurationFromStream();
                    _bassPlayer.Play(ActiveTrack.FullPath);
                }
                else
                {
                    // user attempted to start playback with no active track -> reset state
                    Dispatcher.UIThread.Post(() => Playing = false);
                }
            }
        }
        else // pause|stop
        {
            _progressTimer.Stop();
            
            if (ActiveTrack != null)
            {
                if (ActiveTrackPlaytime >= 0d && ActiveTrackPlaytime < ActiveTrack.Duration && _bassPlayer.State == PlaybackState.Playing)
                {
                    _bassPlayer.Pause();
                }
                else
                {
                    _bassPlayer.Stop();
                }
            }
            else
            {
                _bassPlayer.Stop();
            }
        }
    }
    
    partial void OnActiveTrackPlaytimeChanged(double value)
    {
        // playback complete -> move to the next item
        if (ActiveTrack != null && value >= ActiveTrack.Duration)
        {
            NextTrack();
        }
        
        if (!_isTimerTick && !_isSeeking)
        {
            if (ActiveTrack != null)
            {
                _bassPlayer.Position = value;
            }
            else
            {
                Dispatcher.UIThread.Post(() => ActiveTrackPlaytime = 0d);
            }
        }
        
        UpdateSyncedLyrics(value);
    }
    
    private void UpdateSyncedLyrics(double seconds)
    {
        if (ActiveTrack != null
            && ActiveTrack.Lyrics.SyncedLyrics != null
            && ActiveTrack.Lyrics.SyncedLyrics.Count > 0)
        {
            var nextIndex = ActiveTrack.Lyrics.SyncedLyrics
                .FindLastIndex(x => x.Timestamp <= TimeSpan.FromSeconds(seconds));
            
            if (nextIndex != _activeLyricIndex)
            {
                //TODO: low: Dispatcher is not required for this to work, but it seemingly enables more consistency;
                // additional testing/opinion is required
                Dispatcher.UIThread.Post(() =>
                {
                    if (_activeLyricIndex >= 0 && _activeLyricIndex < ActiveTrack.Lyrics.SyncedLyrics.Count)
                    {
                        ActiveTrack.Lyrics.SyncedLyrics[_activeLyricIndex].IsActive = false;
                    }
                    
                    _activeLyricIndex = nextIndex;
                    
                    if (_activeLyricIndex >= 0 && _activeLyricIndex < ActiveTrack.Lyrics.SyncedLyrics.Count)
                    {
                        var activeLine = ActiveTrack.Lyrics.SyncedLyrics[_activeLyricIndex];
                        activeLine.IsActive = true;
                        ActiveLyricChanged?.Invoke(activeLine);
                    }
                });
            }
        }
        else
        {
            _activeLyricIndex = -1;
        }
    }
    
    [RelayCommand]
    private void SliderSeek()
    {
        _isSeeking = true;
    }

    [RelayCommand]
    private void SliderRelease(double newPosition)
    {
        _isSeeking = false;
        
        if (ActiveTrack != null)
        {
            ActiveTrackPlaytime = newPosition;
            _bassPlayer.Position = newPosition;
        }
    }

    [RelayCommand]
    private void NextTrack()
    {
        if (Queue.Count > 0 && ActiveTrackIndex >= 0)
        {
            switch (RepeatMode)
            {
                case Repeat.ONE:
                    ActiveTrackPlaytime = 0d;
                    break;
                case Repeat.ALL:
                    if (ActiveTrackIndex < Queue.Count - 1)
                    {
                        // if last element in queue is not reached -> take next item
                        ActiveTrackIndex++;
                    }
                    else
                    {
                        // otherwise -> begin playback from first item
                        ActiveTrackIndex = 0;
                    }
                    break;
                case Repeat.OFF:
                default:
                    if (ActiveTrackIndex < Queue.Count - 1)
                    {
                        // if last element in queue is not reached -> take next item
                        ActiveTrackIndex++;
                    }
                    else
                    {
                        // last item has been reached
                        _bassPlayer.Stop();
                        Playing = false;
                        ActiveTrackPlaytime = 0d;
                    }
                    break;
            }
            
            if (Playing && ActiveTrack != null)
            {
                UpdateTrackDurationFromStream();
            }
        }
    }

    [RelayCommand]
    private void PreviousTrack()
    {
        if (Queue.Count > 0 && ActiveTrackIndex >= 0)
        {
            // if playback has begun && 20s has passed -> reset time to 0s instead
            if (ActiveTrackPlaytime > 20d)
            {
                ActiveTrackPlaytime = 0d;
            }
            else
            {
                if (ActiveTrackIndex - 1 >= 0)
                {
                    // if previous item exists -> take previous item
                    ActiveTrackIndex--;
                }
                else
                {
                    if (RepeatMode == Repeat.ALL)
                    {
                        // else if repeat ALL is on -> take last item in the queue
                        ActiveTrackIndex = Queue.Count - 1;
                    }
                }
            }
            
            if (Playing && ActiveTrack != null)
            {
                UpdateTrackDurationFromStream();
            }
        }
    }

    private void UpdateTrackDurationFromStream()
    {
        // ATL.net uses ESTIMATE duration, which includes additional length (e.g. LAME tags)
        // BASS gives precise duration, but requires reading a file (a costly operation)
        Dispatcher.UIThread.Post(() => ActiveTrack?.Duration = _bassPlayer.Duration);
    }
}