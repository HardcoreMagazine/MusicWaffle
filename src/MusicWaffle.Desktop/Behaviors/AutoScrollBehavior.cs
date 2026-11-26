using System;
using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace MusicWaffle.Desktop.Behaviors;

/// <summary>
/// Attached behavior that automatically scrolls an "ItemsControl" to keep the active item index in the middle of the view
/// </summary>
internal static class AutoScrollBehavior
{
    /// <summary>
    /// Identifies the ActiveIndex attached property
    /// </summary>
    public static readonly AttachedProperty<int> ActiveIndexProperty = AvaloniaProperty
        .RegisterAttached<ItemsControl, int>("ActiveIndex", typeof(AutoScrollBehavior), defaultValue: -1);
    
    /// <summary>
    /// Marks the scroll animation that is running on a "ScrollViewer": a newer one replaces it
    /// </summary>
    private static readonly AttachedProperty<object?> ScrollAnimationProperty = AvaloniaProperty
        .RegisterAttached<ScrollViewer, object?>("ScrollAnimation", typeof(AutoScrollBehavior));
    
    private static readonly TimeSpan ScrollDuration = TimeSpan.FromMilliseconds(150);
    private static readonly Easing ScrollEasing = new CubicEaseOut();
    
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
    /// Handles changes to "ActiveIndexProperty" and puts the corresponding container in the middle of the view
    /// </summary>
    private static void OnActiveIndexChanged(ItemsControl itemsControl, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.NewValue is int newIndex and >= 0)
        {
            Dispatcher.UIThread.Post(() => ScrollToContainer(itemsControl, newIndex), DispatcherPriority.Render);
        }
    }
    
    /// <summary>
    /// Puts the container in the middle of the viewport (the most informative place: context on both sides), whether it is visible or not:
    /// every step (next/previous, a double click, a new queue) behaves the same
    /// </summary>
    private static void ScrollToContainer(ItemsControl itemsControl, int index)
    {
        if (itemsControl.ContainerFromIndex(index) is { } container)
        {
            if (itemsControl.FindAncestorOfType<ScrollViewer>() is { Content: Visual content } scroll 
                && container.TranslatePoint(new Point(0, container.Bounds.Height / 2), content) is { } center)
            {
                // the offset that puts the center of the container in the middle of the viewport
                // (a short list, the start and the end of the items are limited by the extent)
                var max = Math.Max(0, scroll.Extent.Height - scroll.Viewport.Height);
                AnimateOffset(scroll, Math.Clamp(center.Y - scroll.Viewport.Height / 2, 0, max));
            }
            else
            {
                container.BringIntoView(); // magic
            }
        }
    }
    
    /// <summary>
    /// Moves the vertical offset to the target in a short eased animation (a jump is too sudden to follow with the eyes).
    /// A newer call takes over from wherever the running one is
    /// </summary>
    private static void AnimateOffset(ScrollViewer scroll, double targetY)
    {
        if (TopLevel.GetTopLevel(scroll) is { } topLevel)
        {
            var animation = new object();
            scroll.SetValue(ScrollAnimationProperty, animation);
            var startY = scroll.Offset.Y;
            TimeSpan? startedAt = null;
            
            void Step(TimeSpan now)
            {
                // a newer animation has taken over: this one has nothing more to do
                if (ReferenceEquals(scroll.GetValue(ScrollAnimationProperty), animation))
                {
                    startedAt ??= now;
                    var progress = Math.Min(1d, (now - startedAt.Value) / ScrollDuration);
                    scroll.Offset = scroll.Offset.WithY(startY + (targetY - startY) * ScrollEasing.Ease(progress));
                    if (progress < 1d)
                    {
                        topLevel.RequestAnimationFrame(Step);
                    }
                }
            }
            
            topLevel.RequestAnimationFrame(Step);
        }
        else
        {
            scroll.Offset = scroll.Offset.WithY(targetY);
        }
    }
}