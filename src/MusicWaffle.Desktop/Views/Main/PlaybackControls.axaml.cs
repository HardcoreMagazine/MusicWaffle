using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using MusicWaffle.Desktop.Services.Files;
using MusicWaffle.Desktop.Services.Formatting;
using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.ViewModels.Dialog;
using MusicWaffle.Desktop.ViewModels.Main;
using MusicWaffle.Desktop.Views.Dialog;
using MusicWaffle.Plugins.Models;
using Track = MusicWaffle.Desktop.Models.Player.Track;
using SliderTrack = Avalonia.Controls.Primitives.Track;

namespace MusicWaffle.Desktop.Views.Main;

internal partial class PlaybackControls : UserControl
{
    private readonly DispatcherTimer _seekDebounce = new() { Interval = TimeSpan.FromMilliseconds(400) };
    private static Window? _equalizerWindow = null;
    private SliderTrack? _sliderTrack;
    
    public PlaybackControls()
    {
        InitializeComponent();
        
        _seekDebounce.Tick += (_, _) => EndSeek();
        ProgressBarSlider.TemplateApplied += (_, e) => _sliderTrack = e.NameScope.Find<SliderTrack>("PART_Track");
        
        ProgressBarSlider.AddHandler(PointerPressedEvent, ProgressBarSliderOnPointerPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
        ProgressBarSlider.AddHandler(PointerReleasedEvent, ProgressBarSliderOnPointerReleased, RoutingStrategies.Tunnel, handledEventsToo: true);
        ProgressBarSlider.AddHandler(Thumb.DragCompletedEvent, ProgressBarSliderOnDragCompleted, RoutingStrategies.Bubble);
        ProgressBarSlider.AddHandler(PointerWheelChangedEvent, ProgressBarSliderOnPointerWheelChanged, RoutingStrategies.Tunnel, handledEventsToo: true);
        
        ProgressArea.AddHandler(ContextRequestedEvent, ProgressAreaOnContextRequested, RoutingStrategies.Tunnel);
    }
    
    private void ProgressAreaOnContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        if (DataContext is PlaybackControlsViewModel vm && ProgressArea.ContextMenu is { } menu)
        {
            // local files only: radio has no file
            var isTrack = vm.Queue.Active?.Item is Track;
            menu.ShowPluginItems(MenuSlot.PlaybackProgress, PluginMapper.ToMenuContext(MenuSlot.PlaybackProgress, vm.Queue.Active?.Item));
            foreach (var control in menu.Items.OfType<Control>())
            {
                control.IsVisible = control.Name switch
                {
                    nameof(ActiveItemShowInFileManager) => isTrack,
                    _ => true
                };
            }
        }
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
        // missclick must not cause seeking
        // https://github.com/HardcoreMagazine/MusicWaffle/issues/6
        if (DataContext is PlaybackControlsViewModel vm
            && e.GetCurrentPoint(ProgressBarSlider).Properties.IsLeftButtonPressed
            && _sliderTrack is { IsPointerOver: true })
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

    private async void ProgressMenuItemOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is PlaybackControlsViewModel vm && sender is MenuItem item)
        {
            switch (item.Name)
            {
                case nameof(ActiveItemLocateInSource):
                    vm.LocateActiveItem();
                    break;
                case nameof(ActiveItemShowInFileManager):
                    if (vm.Queue.Active?.Item is Track { Data: not null } track)
                    {
                        await FileManagerService.RevealAsync(track.Data.Location);
                    }
                    break;
                default:
                    break;
            }
        }
    }

    private void EqualizerBtnOnClick(object? sender, RoutedEventArgs e)
    {
        // only 1 equalizer window can exist at the time
        if (_equalizerWindow == null)
        {
            if (TopLevel.GetTopLevel(this) is Window { DataContext: MainViewModel vm } root)
            {
                _equalizerWindow = new Equalizer
                {
                    DataContext = new EqualizerViewModel(vm.SettingsService, vm.PlayerService)
                };
                _equalizerWindow.Closed += (_, _) => _equalizerWindow = null;
                _equalizerWindow.Show(root);
            }
        }
        else
        {
            _equalizerWindow.Activate();
        }
    }
}