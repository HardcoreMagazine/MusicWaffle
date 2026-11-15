using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;

namespace MusicWaffle.Desktop.Controls;

/// <summary>
/// Five stars for a whole-number rating (0-5):
/// - click star N: rating = N; click the star that equals the rating: rating = 0
/// - press and hold when there is no rating: slides over the stars (1-5), release sets the rating
/// - when there is a rating, press and release on the same star is a click, nothing slides
/// </summary>
internal class StarRating : Control
{
    public static readonly StyledProperty<int> ValueProperty = 
        AvaloniaProperty.Register<StarRating, int>(nameof(Value), 0, defaultBindingMode: BindingMode.TwoWay, coerce: (_, value) => Math.Clamp(value, 0, MaxValue));
    public static readonly StyledProperty<Geometry?> StarGeometryProperty = 
        AvaloniaProperty.Register<StarRating, Geometry?>(nameof(StarGeometry));
    public static readonly StyledProperty<IBrush?> FilledBrushProperty = 
        AvaloniaProperty.Register<StarRating, IBrush?>(nameof(FilledBrush));
    public static readonly StyledProperty<IBrush?> EmptyBrushProperty = 
        AvaloniaProperty.Register<StarRating, IBrush?>(nameof(EmptyBrush));
    
    private const int MaxValue = 5;
    private const double StarSize = 20d;
    private const double StarSpacing = 5d;
    private const double EmptyOpacity = 0.3d;
    
    private bool _pressed;
    private bool _slides;
    private int _pressedStar;
    private int _preview;
    
    static StarRating()
    {
        // runtime theme changes
        AffectsRender<StarRating>(ValueProperty, StarGeometryProperty, FilledBrushProperty, EmptyBrushProperty);
    }
    
    public int Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }
    
    public Geometry? StarGeometry
    {
        get => GetValue(StarGeometryProperty);
        set => SetValue(StarGeometryProperty, value);
    }
    
    /// <summary>
    /// Stars from 1 to the rating
    /// </summary>
    public IBrush? FilledBrush
    {
        get => GetValue(FilledBrushProperty);
        set => SetValue(FilledBrushProperty, value);
    }
    
    /// <summary>
    /// The rest of the stars, drawn dimmed
    /// </summary>
    public IBrush? EmptyBrush
    {
        get => GetValue(EmptyBrushProperty);
        set => SetValue(EmptyBrushProperty, value);
    }
    
    protected override Size MeasureOverride(Size availableSize)
    {
        return new Size(MaxValue * StarSize + (MaxValue - 1) * StarSpacing, StarSize);
    }
    
    public override void Render(DrawingContext context)
    {
        // a transparent fill makes the whole control react to the pointer
        context.FillRectangle(Brushes.Transparent, new Rect(0d, 0d, Bounds.Width, Bounds.Height));
        
        var geometry = StarGeometry;
        if (geometry != null && geometry.Bounds.Width > 0d && geometry.Bounds.Height > 0d)
        {
            // while sliding, the stars show where the pointer is
            var shown = _pressed && _slides ? _preview : Value;
            
            // the geometry's own box (any origin, any size) is fitted into the star's slot
            var box = geometry.Bounds;
            var scale = StarSize / Math.Max(box.Width, box.Height);
            var offsetX = (StarSize - box.Width * scale) / 2d;
            var offsetY = (StarSize - box.Height * scale) / 2d;
            
            for (var star = 1; star <= MaxValue; star++)
            {
                var left = (star - 1) * (StarSize + StarSpacing);
                var matrix = Matrix.CreateTranslation(-box.X, -box.Y) 
                             * Matrix.CreateScale(scale, scale) 
                             * Matrix.CreateTranslation(left + offsetX, offsetY);
                using (context.PushTransform(matrix))
                {
                    if (star <= shown)
                    {
                        context.DrawGeometry(FilledBrush, null, geometry);
                    }
                    else
                    {
                        using (context.PushOpacity(EmptyOpacity))
                        {
                            context.DrawGeometry(EmptyBrush, null, geometry);
                        }
                    }
                }
            }
        }
    }
    
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            var star = StarAt(e.GetPosition(this).X);
            _pressed = true;
            _slides = Value == 0;
            _pressedStar = star;
            _preview = Math.Clamp(star, 1, MaxValue);
            e.Pointer.Capture(this);
            e.Handled = true;
            InvalidateVisual();
        }
    }
    
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_pressed && _slides)
        {
            _preview = Math.Clamp(StarAt(e.GetPosition(this).X), 1, MaxValue);
            InvalidateVisual();
        }
    }
    
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_pressed)
        {
            var star = StarAt(e.GetPosition(this).X);
            if (_slides)
            {
                Value = Math.Clamp(star, 1, MaxValue);
            }
            else
            {
                if (star == _pressedStar)
                {
                    Value = star == Value ? 0 : star;
                }
            }
            _pressed = false;
            _preview = 0;
            e.Pointer.Capture(null);
            InvalidateVisual();
        }
    }
    
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _pressed = false;
        _preview = 0;
        InvalidateVisual();
    }
    
    /// <summary>
    /// Star under the x position (1-5 inside the control, outside 1-5 when the pointer is outside)
    /// </summary>
    private static int StarAt(double x)
    {
        return (int)Math.Floor(x / (StarSize + StarSpacing)) + 1;
    }
}