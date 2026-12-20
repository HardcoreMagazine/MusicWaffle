using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using MusicWaffle.Desktop.Models.UI;

namespace MusicWaffle.Desktop.Controls;

/// <summary>
/// One time axis (in seconds) with three handles and a scroll strip:
/// - upper half: the "start" and "end" markers (the one closest to the pointer takes the press)
/// - lower half: the play head (always between start and end)
/// - bottom strip: scroll, only when zoomed in
/// The wheel zooms at the pointer; Shift+wheel or sideways scroll moves the visible part.
/// The markers and the play head never depend on the visible part: zooming and scrolling do not change them
/// </summary>
internal class TrimSlider : Control
{
    public static readonly StyledProperty<double> MaximumProperty = 
        AvaloniaProperty.Register<TrimSlider, double>(nameof(Maximum), 1d);
    
    public static readonly StyledProperty<double> StartProperty = 
        AvaloniaProperty.Register<TrimSlider, double>(nameof(Start), 0d, defaultBindingMode: BindingMode.TwoWay);
    
    public static readonly StyledProperty<double> EndProperty = 
        AvaloniaProperty.Register<TrimSlider, double>(nameof(End), 1d, defaultBindingMode: BindingMode.TwoWay);
    
    public static readonly StyledProperty<double> PositionProperty = 
        AvaloniaProperty.Register<TrimSlider, double>(nameof(Position), 0d, defaultBindingMode: BindingMode.TwoWay);
    
    public static readonly StyledProperty<double> ViewStartProperty = 
        AvaloniaProperty.Register<TrimSlider, double>(nameof(ViewStart), 0d, defaultBindingMode: BindingMode.TwoWay);
    
    public static readonly StyledProperty<double> ViewEndProperty = 
        AvaloniaProperty.Register<TrimSlider, double>(nameof(ViewEnd), 1d, defaultBindingMode: BindingMode.TwoWay);
    
    public static readonly StyledProperty<IBrush?> TrackBrushProperty = 
        AvaloniaProperty.Register<TrimSlider, IBrush?>(nameof(TrackBrush));
    
    public static readonly StyledProperty<IBrush?> TickBrushProperty = 
        AvaloniaProperty.Register<TrimSlider, IBrush?>(nameof(TickBrush));
    
    public static readonly StyledProperty<IBrush?> RangeBrushProperty = 
        AvaloniaProperty.Register<TrimSlider, IBrush?>(nameof(RangeBrush));
    
    public static readonly StyledProperty<IBrush?> MarkerBrushProperty = 
        AvaloniaProperty.Register<TrimSlider, IBrush?>(nameof(MarkerBrush));
    
    public static readonly StyledProperty<IBrush?> PlayHeadBrushProperty = 
        AvaloniaProperty.Register<TrimSlider, IBrush?>(nameof(PlayHeadBrush));
    
    public double Maximum
    {
        get => GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }
    
    public double Start
    {
        get => GetValue(StartProperty);
        set => SetValue(StartProperty, value);
    }
    
    public double End
    {
        get => GetValue(EndProperty);
        set => SetValue(EndProperty, value);
    }
    
    /// <summary>
    /// Play head
    /// </summary>
    public double Position
    {
        get => GetValue(PositionProperty);
        set => SetValue(PositionProperty, value);
    }
    
    public double ViewStart
    {
        get => GetValue(ViewStartProperty);
        set => SetValue(ViewStartProperty, value);
    }
    
    public double ViewEnd
    {
        get => GetValue(ViewEndProperty);
        set => SetValue(ViewEndProperty, value);
    }
    
    public IBrush? TrackBrush
    {
        get => GetValue(TrackBrushProperty);
        set => SetValue(TrackBrushProperty, value);
    }
    
    public IBrush? TickBrush
    {
        get => GetValue(TickBrushProperty);
        set => SetValue(TickBrushProperty, value);
    }
    
    public IBrush? RangeBrush
    {
        get => GetValue(RangeBrushProperty);
        set => SetValue(RangeBrushProperty, value);
    }
    
    public IBrush? MarkerBrush
    {
        get => GetValue(MarkerBrushProperty);
        set => SetValue(MarkerBrushProperty, value);
    }
    
    public IBrush? PlayHeadBrush
    {
        get => GetValue(PlayHeadBrushProperty);
        set => SetValue(PlayHeadBrushProperty, value);
    }
    
    private const double MarkerWidth = 8d;
    private const double PlayHeadWidth = 6d;
    private const double EdgeBarWidth = 3d;
    private const double ScrollHeight = 10d;
    private const double ScrollGap = 4d;
    private const double ScrollThumbMinWidth = 12d;
    private const double GrabDistance = 10d; // px: a press this close to a marker's handle does not move the marker
    private const double MinGap = 1d; // seconds between the markers
    private const double MinView = 0.1d; // seconds visible at the maximum zoom
    private static readonly double[] TickSteps = [0.01, 0.02, 0.05, 0.1, 0.2, 0.5, 1, 2, 5, 10, 15, 30, 60, 120, 300, 600, 1800, 3600];
    private double ViewLength => Math.Max(ViewEnd - ViewStart, MinView);
    private double MainHeight => Math.Max(Bounds.Height - ScrollHeight - ScrollGap, 0d);
    private bool IsZoomed => Maximum > 0d && ViewLength < Maximum - 0.001d;
    private SliderSeekTarget _target = SliderSeekTarget.None;
    private double _grabOffset;
    
    static TrimSlider()
    {
        // brushes change at runtime (theme): a new brush repaints the control
        AffectsRender<TrimSlider>(
            MaximumProperty, StartProperty, EndProperty, PositionProperty, ViewStartProperty, ViewEndProperty,
            TrackBrushProperty, TickBrushProperty, RangeBrushProperty, MarkerBrushProperty, PlayHeadBrushProperty);
    }
    
    public override void Render(DrawingContext context)
    {
        var width = Bounds.Width;
        var height = Bounds.Height;
        
        // a transparent fill makes the whole control react to the pointer
        context.FillRectangle(Brushes.Transparent, new Rect(0d, 0d, width, height));
        if (Maximum > 0d && width > 0d)
        {
            var main = MainHeight;
            var midY = main / 2d;
            
            context.FillRectangle(TrackBrush, new Rect(0d, 0d, width, main));
            
            // the axis: a line with ticks
            var tickPen = new Pen(TickBrush, 1d);
            context.DrawLine(tickPen, new Point(0d, midY), new Point(width, midY));
            var step = GetTickStep();
            for (var time = Math.Ceiling(ViewStart / step) * step; time <= ViewEnd; time += step)
            {
                var x = ToX(time);
                context.DrawLine(tickPen, new Point(x, midY - 4d), new Point(x, midY + 4d));
            }
            
            var startX = ToX(Start);
            var endX = ToX(End);
            var left = Math.Clamp(startX, 0d, width);
            var right = Math.Clamp(endX, 0d, width);
            if (right > left)
            {
                context.FillRectangle(RangeBrush, new Rect(left, 0d, right - left, midY));
            }
            
            // markers hang from the top, the play head rises from the bottom
            DrawHandle(context, MarkerBrush, startX, width, 0d, midY + 4d, MarkerWidth);
            DrawHandle(context, MarkerBrush, endX, width, 0d, midY + 4d, MarkerWidth);
            DrawHandle(context, PlayHeadBrush, ToX(Position), width, midY - 4d, main, PlayHeadWidth);
            
            if (IsZoomed)
            {
                var top = main + ScrollGap;
                context.FillRectangle(TrackBrush, new Rect(0d, top, width, ScrollHeight));
                
                var thumbWidth = Math.Max(ViewLength / Maximum * width, ScrollThumbMinWidth);
                var thumbLeft = Math.Min(ViewStart / Maximum * width, width - thumbWidth);
                using (context.PushOpacity(0.5d))
                {
                    context.FillRectangle(TickBrush, new Rect(thumbLeft, top, thumbWidth, ScrollHeight));
                }
            }
        }
    }
    
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && Maximum > 0d && Bounds.Width > 0d)
        {
            var point = e.GetPosition(this);
            var time = ToTime(point.X);
            var main = MainHeight;
            
            _target = SliderSeekTarget.None;
            if (point.Y < main / 2d)
            {
                // the marker closest in time takes the press, wherever it is (also outside the visible part)
                _target = Math.Abs(time - Start) <= Math.Abs(time - End) ? SliderSeekTarget.Start : SliderSeekTarget.End;
                
                // grabbed by its handle: no jump, the marker keeps its distance to the pointer
                var marker = _target == SliderSeekTarget.Start ? Start : End;
                _grabOffset = Math.Abs(ToX(marker) - point.X) <= GrabDistance ? marker - time : 0d;
            }
            else
            {
                if (point.Y < main)
                {
                    _target = SliderSeekTarget.PlayThumb;
                }
                else
                {
                    if (IsZoomed)
                    {
                        // pressed on the thumb: it stays where it was grabbed, else it centers on the pointer
                        _target = SliderSeekTarget.Scroll;
                        var trackTime = point.X / Bounds.Width * Maximum;
                        _grabOffset = trackTime >= ViewStart && trackTime <= ViewEnd ? trackTime - ViewStart : ViewLength / 2d;
                    }
                }
            }
            
            if (_target != SliderSeekTarget.None)
            {
                e.Pointer.Capture(this);
                Move(point.X);
                e.Handled = true;
            }
        }
    }
    
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_target != SliderSeekTarget.None)
        {
            Move(e.GetPosition(this).X);
        }
    }
    
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_target != SliderSeekTarget.None)
        {
            _target = SliderSeekTarget.None;
            e.Pointer.Capture(null);
        }
    }
    
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _target = SliderSeekTarget.None;
    }
    
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (Maximum > 0d && Bounds.Width > 0d)
        {
            if (e.KeyModifiers.HasFlag(KeyModifiers.Shift) || Math.Abs(e.Delta.X) > Math.Abs(e.Delta.Y))
            {
                // move: a tenth of the visible part per notch
                var notch = Math.Abs(e.Delta.X) > Math.Abs(e.Delta.Y) ? e.Delta.X : e.Delta.Y;
                SetView(ViewStart - notch * ViewLength * 0.1d, ViewLength);
            }
            else
            {
                // zoom: the time under the pointer stays under the pointer
                var anchor = ToTime(e.GetPosition(this).X);
                var ratio = (anchor - ViewStart) / ViewLength;
                var length = ViewLength * (e.Delta.Y > 0d ? 0.8d : 1.25d);
                length = Math.Clamp(length, Math.Min(MinView, Maximum), Maximum);
                SetView(anchor - ratio * length, length);
            }
            e.Handled = true;
        }
    }
    
    private double ToX(double time) => (time - ViewStart) / ViewLength * Bounds.Width;
    
    private double ToTime(double x) => ViewStart + x / Bounds.Width * ViewLength;
    
    private double GetTickStep()
    {
        // about one tick per 60 px
        var wanted = ViewLength / Math.Max(Bounds.Width / 60d, 1d);
        foreach (var step in TickSteps)
        {
            if (step >= wanted)
            {
                return step;
            }
        }
        return TickSteps[^1];
    }
    
    private void DrawHandle(DrawingContext context, IBrush? brush, double x, double width, double top, double bottom, double handleWidth)
    {
        // outside the visible part: a bar at that edge says that the handle is there
        if (x < 0d)
        {
            context.FillRectangle(brush, new Rect(0d, top, EdgeBarWidth, bottom - top));
        }
        else
        {
            if (x > width)
            {
                context.FillRectangle(brush, new Rect(width - EdgeBarWidth, top, EdgeBarWidth, bottom - top));
            }
            else
            {
                context.FillRectangle(brush, new Rect(x - handleWidth / 2d, top, handleWidth, bottom - top));
            }
        }
    }
    
    private void SetView(double start, double length)
    {
        length = Math.Clamp(length, Math.Min(MinView, Maximum), Maximum);
        start = Math.Clamp(start, 0d, Maximum - length);
        ViewStart = start;
        ViewEnd = start + length;
    }
    
    private void Move(double x)
    {
        switch (_target)
        {
            case SliderSeekTarget.Start:
                Start = Math.Clamp(ToTime(x) + _grabOffset, 0d, Math.Max(End - MinGap, 0d));
                Reveal(Start);
                break;
            case SliderSeekTarget.End:
                End = Math.Clamp(ToTime(x) + _grabOffset, Math.Min(Start + MinGap, Maximum), Maximum);
                Reveal(End);
                break;
            case SliderSeekTarget.PlayThumb:
                // never outside the range; the visible part does not follow it
                Position = Math.Clamp(ToTime(x), Start, End);
                break;
            case SliderSeekTarget.Scroll:
                SetView(x / Bounds.Width * Maximum - _grabOffset, ViewLength);
                break;
            default:
                break;
        }
    }
    
    private void Reveal(double time)
    {
        // the visible part follows a marker that is dragged out of it
        var length = ViewLength;
        if (time < ViewStart)
        {
            SetView(time, length);
        }
        else
        {
            if (time > ViewEnd)
            {
                SetView(time - length, length);
            }
        }
    }
}