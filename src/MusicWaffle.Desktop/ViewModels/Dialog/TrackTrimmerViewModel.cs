using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Players;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Services.Files;
using MusicWaffle.Desktop.Services.Formatting;

namespace MusicWaffle.Desktop.ViewModels.Dialog;

internal partial class TrackTrimmerViewModel : ViewModelBase
{
    public string SourceName { get; }
    public double Duration { get; }
    public string LengthText => TimeConverterService.DoubleToPreciseString(End - Start);
    public string ViewText => $"{TimeConverterService.DoubleToPreciseString(ViewStart)} - {TimeConverterService.DoubleToPreciseString(ViewEnd)}";
    public string PlayHeadText => TimeConverterService.DoubleToPreciseString(PlayHead);
    
    [ObservableProperty] 
    [NotifyPropertyChangedFor(nameof(LengthText))]
    private double _start = 0d;
    
    [ObservableProperty] 
    [NotifyPropertyChangedFor(nameof(LengthText))]
    private double _end;
    
    [ObservableProperty]
    private string _startText = string.Empty;
    
    [ObservableProperty]
    private string _endText = string.Empty;
    
    // the visible part of the track: the markers and the play head can be anywhere, also outside of it
    [ObservableProperty] 
    [NotifyPropertyChangedFor(nameof(ViewText))]
    private double _viewStart = 0d;
    
    [ObservableProperty] 
    [NotifyPropertyChangedFor(nameof(ViewText))]
    private double _viewEnd;
    
    // the preview position: always inside start-end
    [ObservableProperty] 
    [NotifyPropertyChangedFor(nameof(PlayHeadText))]
    private double _playHead = 0d;
    
    [ObservableProperty]
    private string _outputDirectory = string.Empty;
    
    [ObservableProperty]
    private bool _isPreviewing = false;
    
    [ObservableProperty]
    private bool _isBusy = false;
    
    [ObservableProperty]
    private bool _badPath = false;
    
    [ObservableProperty]
    private bool _failed = false;
    
    private const double MinLength = 1d;
    private readonly string _source;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(40) };
    private readonly Task<SoundFlowPreviewPlayer?> _previewOpening;
    private SoundFlowPreviewPlayer? _preview;
    private bool _ticking; // the play head is moved by the playback, not by the user
    
    public TrackTrimmerViewModel(Track track)
    {
        _source = track.Data.Location;
        SourceName = Path.GetFileName(_source);
        //Duration = track.Data.Duration;
        Duration = new ATL.Track(_source).DurationMs / 1000d;
        OutputDirectory = Path.GetDirectoryName(_source) ?? string.Empty;
        
        End = Duration;
        ViewEnd = Duration;
        StartText = TimeConverterService.DoubleToPreciseString(Start);
        EndText = TimeConverterService.DoubleToPreciseString(End);
        
        _timer.Tick += (_, _) => OnTick();
        
        // opened in the background: the pre-scan of a long file takes a moment
        var source = _source;
        _previewOpening = Task.Run(() => SoundFlowPreviewPlayer.Open(source));
    }
    
    partial void OnStartChanged(double value)
    {
        // the preview plays the old range
        StopPreview();
        PlayHead = Math.Clamp(PlayHead, Start, End);
        if (!TimeConverterService.TryParsePreciseString(StartText, out var typed) || Math.Abs(typed - value) >= 0.001d)
        {
            StartText = TimeConverterService.DoubleToPreciseString(value);
        }
    }
    
    partial void OnEndChanged(double value)
    {
        StopPreview();
        PlayHead = Math.Clamp(PlayHead, Start, End);
        if (!TimeConverterService.TryParsePreciseString(EndText, out var typed) || Math.Abs(typed - value) >= 0.001d)
        {
            EndText = TimeConverterService.DoubleToPreciseString(value);
        }
    }
    
    partial void OnStartTextChanged(string value)
    {
        // text that is not a valid start is ignored (the box is rewritten when it loses focus)
        if (TimeConverterService.TryParsePreciseString(value, out var seconds) 
            && seconds >= 0d 
            && seconds <= End - MinLength 
            && Math.Abs(seconds - Start) >= 0.001d)
        {
            Start = seconds;
        }
    }
    
    partial void OnEndTextChanged(string value)
    {
        if (TimeConverterService.TryParsePreciseString(value, out var seconds) 
            && seconds >= Start + MinLength 
            && seconds <= Duration 
            && Math.Abs(seconds - End) >= 0.001d)
        {
            End = seconds;
        }
    }
    
    partial void OnPlayHeadChanged(double value)
    {
        // moved by the user while playing: the preview follows
        if (IsPreviewing && !_ticking)
        {
            _preview?.Seek(value);
        }
    }
    
    public void NormalizeTexts()
    {
        StartText = TimeConverterService.DoubleToPreciseString(Start);
        EndText = TimeConverterService.DoubleToPreciseString(End);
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
            
            _preview = await _previewOpening;
            if (_preview != null)
            {
                // plays from the play head, at the end of the range it starts over
                if (PlayHead >= End - 0.01d)
                {
                    PlayHead = Start;
                }
                _preview.Play(PlayHead, End);
                IsPreviewing = true;
                _timer.Start();
            }
        }
    }
    
    /// <summary>
    /// Returns true when the new file was created
    /// </summary>
    public async Task<bool> TrimAsync()
    {
        var trimmed = false;
        
        StopPreview();
        Failed = false;
        BadPath = !FileConverterService.IsValidDirectory(OutputDirectory);
        if (!BadPath)
        {
            IsBusy = true;
            
            var source = _source;
            var directory = OutputDirectory;
            var start = Start;
            var end = End;
            try
            {
                await Task.Run(() =>
                {
                    // same format as the source (FLAC when there is no preset for it), never overwrites: "name (1).ext"
                    var preset = FileConverterService.GetSourcePreset(source);
                    var target = FileConverterService.GetFreePath(directory, Path.GetFileNameWithoutExtension(source), preset.Extension);
                    FileConverterService.Convert(source, target, preset, start, end);
                });
                trimmed = true;
                WeakReferenceMessenger.Default.Send(new Messages.FolderContentChanged(directory));
            }
            catch (Exception ex)
            {
                Log.Write(LogType.ERROR, $"[TrackTrimmerViewModel] Failed to trim '{source}' ({start:F3} - {end:F3} s), exception: '{ex.Message}'");
                Failed = true;
            }
            
            IsBusy = false;
        }
        
        return trimmed;
    }
    
    public void Dispose()
    {
        StopPreview();
        _ = _previewOpening.ContinueWith(task =>
        {
            if (task.IsCompletedSuccessfully)
            {
                task.Result?.Dispose();
            }
        }, TaskScheduler.Default);
    }
    
    [RelayCommand]
    private void ZoomToSelection()
    {
        // a margin on both sides keeps the markers off the edges
        var margin = Math.Max((End - Start) * 0.1d, MinLength);
        ViewStart = Math.Max(Start - margin, 0d);
        ViewEnd = Math.Min(End + margin, Duration);
    }
    
    [RelayCommand]
    private void ZoomOut()
    {
        ViewStart = 0d;
        ViewEnd = Duration;
    }
    
    private void OnTick()
    {
        if (_preview is { IsPlaying: true })
        {
            _ticking = true;
            PlayHead = Math.Clamp(_preview.Position, Start, End);
            _ticking = false;
        }
        else
        {
            // reached the end of the range: back to the start
            StopPreview();
            PlayHead = Start;
        }
    }
    
    private void StopPreview()
    {
        _timer.Stop();
        _preview?.Stop();
        IsPreviewing = false;
    }
}