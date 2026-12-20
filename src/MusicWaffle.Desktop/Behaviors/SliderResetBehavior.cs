using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace MusicWaffle.Desktop.Behaviors;

/// <summary>
/// Mouse right-click on a Slider sets it to its default value
/// </summary>
internal static class SliderResetBehavior
{
    /// <summary>
    /// The value the slider gets on right click. NaN (the default) leaves the slider alone
    /// </summary>
    public static readonly AttachedProperty<double> DefaultValueProperty = 
        AvaloniaProperty.RegisterAttached<Slider, double>("DefaultValue", typeof(SliderResetBehavior), double.NaN);

    static SliderResetBehavior()
    {
        DefaultValueProperty.Changed.AddClassHandler<Slider, double>(OnDefaultValueChanged);
    }

    /// <summary>
    /// Sets the DefaultValue property
    /// </summary>
    public static void SetDefaultValue(Slider element, double value)
    {
        element.SetValue(DefaultValueProperty, value);
    }

    /// <summary>
    /// Gets the DefaultValue property
    /// </summary>
    public static double GetDefaultValue(Slider element)
    {
        return element.GetValue(DefaultValueProperty);
    }

    /// <summary>
    /// Attaches or detaches the right click handler based on DefaultValue
    /// </summary>
    private static void OnDefaultValueChanged(Slider slider, AvaloniaPropertyChangedEventArgs<double> args)
    {
        slider.RemoveHandler(InputElement.PointerPressedEvent, OnPointerPressed);
        if (!double.IsNaN(args.NewValue.Value))
        {
            // tunnel: the press is taken before the slider reacts to it
            slider.AddHandler(InputElement.PointerPressedEvent, OnPointerPressed, RoutingStrategies.Tunnel);
        }
    }

    private static void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is Slider slider && e.Properties.IsRightButtonPressed)
        {
            slider.Value = Math.Clamp(GetDefaultValue(slider), slider.Minimum, slider.Maximum);
            e.Handled = true;
        }
    }
}
