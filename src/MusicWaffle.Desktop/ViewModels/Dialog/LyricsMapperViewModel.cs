using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Players;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.Player.Lyrics;
using MusicWaffle.Desktop.Services.Formatting;
using MusicWaffle.Desktop.Services.Library;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.ViewModels.Dialog;

/// <summary>
/// Gives the unsynchronized lyrics of a track their timings by hand: the track plays (a preview, like in the trimmer), 
/// a press of the space bar gives the next line the time of the press moved back by the tolerance (the time the user needs to react),
/// a press of the enter key (a pause: an intro, an instrumental part, the end) gives a stamp without a text the same way.
/// The play head can be moved (slider, arrow keys, reset), but the rows stay in the order of time: nothing is stamped
/// while the play head is before the last stamp. "Apply" writes the rows as the synchronized lyrics of the file, once every line has its time
/// </summary>
internal partial class LyricsMapperViewModel : ViewModelBase
{
    public string SourceName { get; }
    public string UnsyncedText { get; }
    
    /// <summary>
    /// The file has synchronized lyrics now: "Apply" replaces them
    /// </summary>
    public bool ReplacesSynced { get; }
    
    public decimal ToleranceMinimum => MinTolerance;
    public decimal ToleranceMaximum => MaxTolerance;
    public decimal ToleranceStep => StepTolerance;
    public string SyncedText => _map.GetText();
    public string NextLineText => _map.NextLine;
    public string ProgressText => $"{_map.Count} / {_map.Total}";
    public string PlayHeadText => TimeConverterService.DoubleToPreciseString(PlayHead);
    public double SeekMaximum => _end;
    public bool CanApply => _map.IsComplete;
    public bool CanUndo => _map.HasRows;
    public bool CanReset => PlayHead > 0d;
    public bool CanGoToLastStamp => _map.HasRows;
    
    /// <summary>
    /// The play head is before the last stamp: nothing can be stamped until it gets there
    /// </summary>
    public bool IsBehind => _map.IsBehind(PlayHead);
    public bool CanMapLine => IsPreviewing && !_map.IsComplete && !IsBehind;
    
    /// <summary>
    /// While the preview plays: after a line or at the very start. Before the play begins: once, as the first row
    /// </summary>
    public bool CanMapEmpty => IsPreviewing ? !_map.EndsWithEmpty && !IsBehind : !_map.HasRows;
    
    // milliseconds; whatever is put in (typed, cleared, bound) ends up as a whole number between the minimum and the maximum
    [ObservableProperty]
    private decimal? _tolerance = DefaultTolerance;
    
    // the preview position
    [ObservableProperty] 
    [NotifyPropertyChangedFor(nameof(PlayHeadText))]
    [NotifyPropertyChangedFor(nameof(CanReset))]
    [NotifyPropertyChangedFor(nameof(IsBehind))]
    [NotifyPropertyChangedFor(nameof(CanMapLine))]
    [NotifyPropertyChangedFor(nameof(CanMapEmpty))]
    private double _playHead = 0d;
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanMapLine))]
    [NotifyPropertyChangedFor(nameof(CanMapEmpty))]
    private bool _isPreviewing = false;
    
    [ObservableProperty]
    private bool _isBusy = false;
    
    [ObservableProperty]
    private bool _failed = false;
    
    // the message for the window, set when the lyrics could not be written
    [ObservableProperty]
    private string _failedText = string.Empty;
    
    // milliseconds: a human needs 0.15-0.3 s to react, up to a second is for slow reading
    private const decimal MinTolerance = 0m;
    private const decimal MaxTolerance = 1000m;
    private const decimal StepTolerance = 10m;
    private const decimal DefaultTolerance = 200m;
    
    // the length the library knows is rounded to seconds: the preview may go a little past it
    private const double EndMargin = 2d;
    
    // the arrow keys move the play head by this many seconds
    private const double SeekStep = 5d;
    
    private readonly Track _track;
    private readonly LyricsMap _map;
    private readonly string _source;
    private readonly double _end;
    private readonly DispatcherTimer _timer = new()
    {
        Interval = TimeSpan.FromMilliseconds(40)
    };
    private Task<SoundFlowPreviewPlayer?>? _previewOpening;
    private SoundFlowPreviewPlayer? _preview;
    
    // the play head is set by the code, not by the user: the preview must not be sought
    private bool _ticking = false;
    
    public LyricsMapperViewModel(Track track)
    {
        _track = track;
        _source = track.Data.Location;
        SourceName = Path.GetFileName(_source);
        UnsyncedText = track.Lyrics.UnsyncedLyrics ?? string.Empty;
        ReplacesSynced = track.Lyrics.SyncedLyrics != null;
        _map = new LyricsMap(UnsyncedText);
        _end = track.Data.Duration + EndMargin;
        
        _timer.Tick += (_, _) => OnTick();
        
        // opened in the background: the pre-scan of a long file takes a moment
        _previewOpening = Task.Run(() => SoundFlowPreviewPlayer.Open(_source));
    }
    
    // the generated "Tolerance" calls this after every change: the box gets the corrected number back
    partial void OnToleranceChanged(decimal? value)
    {
        var normalized = NormalizeTolerance(value);
        if (value != normalized)
        {
            Tolerance = normalized;
        }
    }
    
    partial void OnPlayHeadChanged(double value)
    {
        // moved by the user (the slider) while playing: the preview follows
        if (IsPreviewing && !_ticking)
        {
            _preview?.Seek(value);
        }
    }
    
    public async Task TogglePreviewAsync()
    {
        if (IsPreviewing)
        {
            StopPreview();
        }
        else
        {
            // the main player makes room and stays paused when the preview ends
            WeakReferenceMessenger.Default.Send(new Messages.PauseRequested());
            
            // opened again when "Apply" gave the file up
            _previewOpening ??= Task.Run(() => SoundFlowPreviewPlayer.Open(_source));
            _preview = await _previewOpening;
            if (_preview != null)
            {
                _preview.Play(PlayHead, _end);
                IsPreviewing = true;
                _timer.Start();
            }
        }
    }
    
    /// <summary>
    /// Gives the next line the time of now; nothing happens when the preview is not playing,
    /// or the play head is before the last stamp
    /// </summary>
    public void MapNextLine()
    {
        if (IsPreviewing && _preview != null)
        {
            var position = _preview.Position;
            if (_map.Add(position, GetTolerance()))
            {
                SetPlayHead(position);
                Refresh();
            }
        }
    }
    
    /// <summary>
    /// Adds a stamp without a text (a part where nothing is sung).
    /// While the preview plays it gets the time of now, nothing happens when the play head is before the last stamp
    /// or the last row is such a stamp already.
    /// Before the play begins it is possible once, as the very first row: it gets the time of the play head (the start)
    /// </summary>
    public void MapEmpty()
    {
        bool added;
        if (IsPreviewing && _preview != null)
        {
            var position = _preview.Position;
            added = _map.AddEmpty(position, GetTolerance());
            if (added)
            {
                SetPlayHead(position);
            }
        }
        else
        {
            // no reaction time to take off: nobody has pressed anything while listening
            added = !IsPreviewing && !_map.HasRows && _map.AddEmpty(PlayHead, 0d);
        }
        
        if (added)
        {
            Refresh();
        }
    }
    
    /// <summary>
    /// Moves the play head (and the preview, when it plays) to the time, kept inside the file
    /// </summary>
    /// <param name="seconds">Seconds</param>
    public void Seek(double seconds)
    {
        var target = Math.Clamp(double.IsFinite(seconds) ? seconds : 0d, 0d, _end);
        SetPlayHead(target);
        if (IsPreviewing)
        {
            _preview?.Seek(target);
        }
    }
    
    public void SeekBack()
    {
        Seek(GetPosition() - SeekStep);
    }
    
    public void SeekForward()
    {
        Seek(GetPosition() + SeekStep);
    }
    
    /// <summary>
    /// Back to the start of the file; the stamps stay
    /// </summary>
    public void Reset()
    {
        StopPreview();
        Seek(0d);
    }
    
    /// <summary>
    /// To the time of the last stamp: the place where the stamping goes on
    /// </summary>
    public void GoToLastStamp()
    {
        Seek(_map.LastTime.TotalSeconds);
    }
    
    /// <summary>
    /// Takes the last row back (a line or a stamp without a text): the preview goes back to the row above, so it can be mapped again
    /// </summary>
    public void UndoLast()
    {
        if (_map.RemoveLast())
        {
            Seek(_map.LastTime.TotalSeconds);
            Refresh();
        }
    }
    
    /// <summary>
    /// Returns true when the synchronized lyrics were written into the file
    /// </summary>
    public async Task<bool> ApplyAsync()
    {
        var saved = false;
        
        StopPreview();
        Failed = false;
        if (_map.IsComplete)
        {
            IsBusy = true;
            var lyrics = _track.Lyrics;
            
            // the preview keeps the file open and the tag writer needs the file for itself
            await ReleasePreviewAsync();
            
            // kept for the failure path: this edit is made on the live object
            var previous = lyrics.SyncedLyrics;
            lyrics.Update(_map.GetText(), ATL.LyricsInfo.LyricsFormat.LRC);
            
            WeakReferenceMessenger.Default.Send(new Messages.TrackTwoStageUpdate(_track, true));
            try
            {
                await _track.SaveChangesAsync();
                TrackManagerService.Merge(_track);
                saved = true;
            }
            catch (Exception ex)
            {
                // not written -> not shown
                lyrics.SyncedLyrics = previous;
                FailedText = LocalizationManager.Instance["Message_MapFailed"];
                Failed = true;
                Log.Write(LogType.ERROR, $"[LyricsMapperViewModel] Failed to save the synced lyrics of '{_track.Data.Location}', ex: '{ex}'");
            }
            finally
            {
                WeakReferenceMessenger.Default.Send(new Messages.TrackTwoStageUpdate(_track, false));
            }
            
            // table rows and other queue entries of the same file follow
            WeakReferenceMessenger.Default.Send(new Messages.QueueRequest(_track, TableAction.UpdateItem));
            IsBusy = false;
        }
        
        return saved;
    }
    
    public void Dispose()
    {
        StopPreview();
        _ = _previewOpening?.ContinueWith(task =>
        {
            if (task.IsCompletedSuccessfully)
            {
                task.Result?.Dispose();
            }
        }, TaskScheduler.Default);
    }
    
    // the preview stream is closed (the next play opens it again)
    private async Task ReleasePreviewAsync()
    {
        StopPreview();
        var opening = _previewOpening;
        _previewOpening = null;
        _preview = null;
        if (opening != null)
        {
            (await opening)?.Dispose();
        }
    }
    
    private void Refresh()
    {
        OnPropertyChanged(nameof(SyncedText));
        OnPropertyChanged(nameof(NextLineText));
        OnPropertyChanged(nameof(ProgressText));
        OnPropertyChanged(nameof(CanApply));
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanGoToLastStamp));
        OnPropertyChanged(nameof(IsBehind));
        OnPropertyChanged(nameof(CanMapLine));
        OnPropertyChanged(nameof(CanMapEmpty));
    }
    
    // the play head is set by the code: the preview must not be sought by the change
    private void SetPlayHead(double seconds)
    {
        _ticking = true;
        PlayHead = seconds;
        _ticking = false;
    }
    
    // where the preview is now; the play head when it does not play
    private double GetPosition()
    {
        return IsPreviewing && _preview != null ? _preview.Position : PlayHead;
    }
    
    private double GetTolerance()
    {
        return (double)NormalizeTolerance(Tolerance);
    }
    
    // the box is cleared -> the default; a number is rounded to a whole millisecond and kept between the minimum and the maximum
    private static decimal NormalizeTolerance(decimal? value)
    {
        return value.HasValue
            ? Math.Clamp(Math.Round(value.Value, 0, MidpointRounding.AwayFromZero), MinTolerance, MaxTolerance)
            : DefaultTolerance;
    }
    
    private void OnTick()
    {
        if (_preview is { IsPlaying: true })
        {
            SetPlayHead(_preview.Position);
        }
        else
        {
            // reached the end of the file: the next play goes on from the last line that has a time
            StopPreview();
            SetPlayHead(_map.LastTime.TotalSeconds);
        }
    }
    
    private void StopPreview()
    {
        _timer.Stop();
        _preview?.Stop();
        IsPreviewing = false;
    }
}