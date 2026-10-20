using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace MusicWaffle.Desktop.Behaviors;

/// <summary>
/// Attached behavior that automatically scrolls an "ItemsControl" to keep the active item index in view
/// </summary>
internal static class AutoScrollBehavior
{
    /// <summary>
    /// Identifies the ActiveIndex attached property
    /// </summary>
    public static readonly AttachedProperty<int> ActiveIndexProperty = AvaloniaProperty
        .RegisterAttached<ItemsControl, int>("ActiveIndex", typeof(AutoScrollBehavior), defaultValue: -1);
    
    static AutoScrollBehavior()
    {
        ActiveIndexProperty.Changed.AddClassHandler<ItemsControl>(OnActiveIndexChanged);
    }
    
    /// <summary>
    /// Set "ActiveIndexProperty" value on "ItemsControl"
    /// </summary>
    public static void SetActiveIndex(ItemsControl element, int value) => element.SetValue(ActiveIndexProperty, value);
    
    /// <summary>
    /// Get "ActiveIndexProperty" value from "ItemsControl"
    /// </summary>
    public static int GetActiveIndex(ItemsControl element) => element.GetValue(ActiveIndexProperty);
    
    /// <summary>
    /// Handles changes to "ActiveIndexProperty" and brings the corresponding container into view
    /// </summary>
    private static void OnActiveIndexChanged(ItemsControl itemsControl, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.NewValue is int newIndex and >= 0)
        {
            Dispatcher.UIThread.Post(() =>
            {
                var container = itemsControl.ContainerFromIndex(newIndex);
                container?.BringIntoView(); // magic
            }, DispatcherPriority.Render);
        }
    }
}