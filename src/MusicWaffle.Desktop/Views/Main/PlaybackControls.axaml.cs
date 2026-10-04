using System;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using MusicWaffle.Desktop.ViewModels;

namespace MusicWaffle.Desktop.Views.Main;

public partial class PlaybackControls : UserControl
{
    public PlaybackControls()
    {
        InitializeComponent();
        
        // capture slider track clicks && thumb grabs
        ProgressBarSlider.AddHandler(PointerPressedEvent, ProgressBarSliderOnDrag, 
            RoutingStrategies.Tunnel | RoutingStrategies.Bubble, handledEventsToo: true);

        // capture slider pointer release
        ProgressBarSlider.AddHandler(PointerReleasedEvent, ProgressBarSliderOnRelease, 
            RoutingStrategies.Tunnel | RoutingStrategies.Bubble, handledEventsToo: true);
    }

    private void ProgressBarSliderOnPointerMoved(object? sender, PointerEventArgs e)
    {
        var sliderTrack = ProgressBarSlider.FindDescendantOfType<Track>();
        if (sliderTrack != null)
        {
            var thumbWidth = sliderTrack.Thumb?.Bounds.Width ?? 0;
            var usableWidth = sliderTrack.Bounds.Width - thumbWidth;
            if (usableWidth > 0)
            {
                var pos = e.GetPosition(sliderTrack);
                var adjustedX = pos.X - (thumbWidth / 2);
                var ratio = Math.Clamp(adjustedX / usableWidth, 0, 1);

                // calculate next X pos for SeekPopup
                var hoverValue = ProgressBarSlider.Minimum + ratio * (ProgressBarSlider.Maximum - ProgressBarSlider.Minimum);
                // :including ProgressBarSlider ticks
                hoverValue = Math.Round(hoverValue / ProgressBarSlider.TickFrequency) * ProgressBarSlider.TickFrequency;
                // note: this is not a single formula due to readability issues.
                
                SeekPopup.HorizontalOffset = pos.X - (sliderTrack.Bounds.Width / 2);
                SeekPopupText.Text = Services.TimeConverterService.DoubleToTimeString(hoverValue);
            }
        }
    }
    
    private void ProgressBarSliderOnDrag(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.Player.SliderSeekCommand.Execute(e);
        }
    }
    
    private void ProgressBarSliderOnRelease(object? sender, PointerReleasedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is Slider slider)
        {
            vm.Player.SliderReleaseCommand.Execute(slider.Value);
        }
    }
    
    private void ProgressMenuItemOnClick(object? sender, RoutedEventArgs e)
    {
        //TODO: low: more options will be added later
        if (DataContext is MainViewModel vm && sender is MenuItem menuItem)
        {
            switch (menuItem.Name)
            {
                case nameof(ActiveItemLocateOnDisk):
                    vm.LocateOnLocalDiskCommand.Execute(vm.Player.ActiveTrack);
                    break;
                default:
                    break;
            }
        }
    }
}