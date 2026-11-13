using System;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using MusicWaffle.Desktop.Services.Formatting;
using MusicWaffle.Desktop.ViewModels.Main;
using Track = Avalonia.Controls.Primitives.Track;

namespace MusicWaffle.Desktop.Views.Main;

internal partial class PlaybackControls : UserControl
{
    private readonly DispatcherTimer _seekDebounce = new() { Interval = TimeSpan.FromMilliseconds(400) };
    private Track? _sliderTrack;
    
    public PlaybackControls()
    {
        InitializeComponent();
        
        _seekDebounce.Tick += (_, _) => EndSeek();
        ProgressBarSlider.TemplateApplied += (_, e) => _sliderTrack = e.NameScope.Find<Track>("PART_Track");
        
        ProgressBarSlider.AddHandler(PointerPressedEvent, ProgressBarSliderOnPointerPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
        ProgressBarSlider.AddHandler(PointerReleasedEvent, ProgressBarSliderOnPointerReleased, RoutingStrategies.Tunnel, handledEventsToo: true);
        ProgressBarSlider.AddHandler(Thumb.DragCompletedEvent, ProgressBarSliderOnDragCompleted, RoutingStrategies.Bubble);
        ProgressBarSlider.AddHandler(PointerWheelChangedEvent, ProgressBarSliderOnPointerWheelChanged, RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    private void ProgressBarSliderOnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_sliderTrack is { } track && !(ProgressBarSlider.Maximum <= ProgressBarSlider.Minimum))
        {
            var thumbWidth = track.Thumb?.Bounds.Width ?? 0d;
            var usableWidth = track.Bounds.Width - thumbWidth;
            if (usableWidth > 0)
            {
                var pos = e.GetPosition(track);
                var ratio = Math.Clamp((pos.X - thumbWidth / 2) / usableWidth, 0, 1);
                var value = ProgressBarSlider.Minimum + ratio * (ProgressBarSlider.Maximum - ProgressBarSlider.Minimum);
                
                SeekPopup.HorizontalOffset = pos.X - track.Bounds.Width / 2;
                SeekPopupText.Text = TimeConverterService.DoubleToTimeString(value);
            }
        }
    }

    private void ProgressBarSliderOnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is PlaybackControlsViewModel vm && e.GetCurrentPoint(ProgressBarSlider).Properties.IsLeftButtonPressed)
        {
            _seekDebounce.Stop();
            vm.BeginSeek();
        }
    }

    private void ProgressBarSliderOnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        EndSeek();
    }

    private void ProgressBarSliderOnDragCompleted(object? sender, VectorEventArgs e)
    {
        EndSeek();
    }

    private void ProgressBarSliderOnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        DebounceSeek();
    }

    private void DebounceSeek()
    {
        if (DataContext is PlaybackControlsViewModel vm)
        {
            vm.BeginSeek();
            _seekDebounce.Stop();
            _seekDebounce.Start();
        }
    }

    private void EndSeek()
    {
        if (DataContext is PlaybackControlsViewModel vm)
        {
            _seekDebounce.Stop();
            vm.EndSeek();
        }
    }

    private void ProgressMenuItemOnClick(object? sender, RoutedEventArgs e)
    {
        //TODO: low: add more options later
        if (DataContext is PlaybackControlsViewModel vm)
        {
            vm.LocateActiveItem();
        }
    }
}