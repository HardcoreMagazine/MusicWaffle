using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace MusicWaffle.Desktop.Behaviors;

/// <summary>
/// Adds mouse wheel scrolling support to Sliders
/// </summary>
internal static class SliderWheelBehavior
{
    /// <summary>
    /// Step size per scroll tick
    /// </summary>
    public static readonly AttachedProperty<double> StepProperty = 
        AvaloniaProperty.RegisterAttached<Slider, double>("Step", typeof(SliderWheelBehavior), 0d);

    static SliderWheelBehavior()
    {
        // Replaces .Subscribe with Avalonia's strongly-typed class handler
        StepProperty.Changed.AddClassHandler<Slider, double>(OnStepChanged);
    }

    /// <summary>
    /// Sets the Step property && enforces step value to always be >= 0
    /// </summary>
    public static void SetStep(Slider element, double value) => element.SetValue(StepProperty, Math.Max(0d, value));
    
    /// <summary>
    /// Gets the Step property
    /// </summary>
    public static double GetStep(Slider element) => element.GetValue(StepProperty);
    
    /// <summary>
    /// Attaches or detaches the wheel handler based on Step value
    /// </summary>
    private static void OnStepChanged(Slider slider, AvaloniaPropertyChangedEventArgs<double> args)
    {
        slider.RemoveHandler(InputElement.PointerWheelChangedEvent, OnPointerWheelChanged);
        
        if (args.NewValue.Value > 0)
        {
            slider.AddHandler(InputElement.PointerWheelChangedEvent, OnPointerWheelChanged, 
                RoutingStrategies.Bubble, handledEventsToo: true);
        }
    }
    
    /// <summary>
    /// Updates slider value when the mouse wheel moves
    /// </summary>
    private static void OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (sender is Slider slider)
        {
            var step = GetStep(slider);
            if (step > 0)
            {
                slider.Value = e.Delta.Y switch
                {
                    > 0 => Math.Min(slider.Maximum, slider.Value + step),
                    < 0 => Math.Max(slider.Minimum, slider.Value - step),
                    _ => slider.Value
                };
            }
            
            e.Handled = true; 
        }
    }
}