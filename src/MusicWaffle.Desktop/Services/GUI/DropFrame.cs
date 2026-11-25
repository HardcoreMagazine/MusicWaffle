using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Media;

namespace MusicWaffle.Desktop.Services.GUI;

/// <summary>
/// A frame around one element inside of a control (a row of a table, a node of a tree): the place a drop would go into.
/// It lives in the adorner layer, as the drop indicator of the grid itself, so the elements and the layout are not touched
/// </summary>
internal sealed class DropFrame
{
    private readonly Control _host;
    private Canvas? _adorner;
    private Rectangle? _frame;
    
    public DropFrame(Control host)
    {
        _host = host;
    }
    
    public void Show(Control target)
    {
        if (GetOrCreate() != null && _frame != null && target.TransformToVisual(_host) is { } transform)
        {
            var bounds = new Rect(target.Bounds.Size).TransformToAABB(transform);
            Canvas.SetLeft(_frame, bounds.Left);
            Canvas.SetTop(_frame, bounds.Top);
            _frame.Width = bounds.Width;
            _frame.Height = bounds.Height;
            _frame.IsVisible = true;
        }
        else
        {
            Hide();
        }
    }
    
    public void Hide()
    {
        if (_adorner?.Parent is AdornerLayer layer)
        {
            layer.Children.Remove(_adorner);
        }
        _adorner = null;
        _frame = null;
    }
    
    private Canvas? GetOrCreate()
    {
        if (_adorner == null && AdornerLayer.GetAdornerLayer(_host) is { } layer)
        {
            // the color of the grid's own drop indicator (a placeholder when the theme has none)
            // var stroke = _host.TryFindResource("TextHighlightForeground", _host.ActualThemeVariant, out var resource) 
            //              && resource is IBrush brush
            //     ? brush
            //     : Brushes.White;
            var stroke = (IBrush)_host.FindResource("TextHighlightForeground");
            _frame = new Rectangle
            {
                Stroke = stroke,
                StrokeThickness = 3,
                RadiusX = 2,
                RadiusY = 2,
                IsVisible = false
            };
            _adorner = new Canvas
            {
                Children = { _frame },
                IsHitTestVisible = false
            };
            layer.Children.Add(_adorner);
            AdornerLayer.SetAdornedElement(_adorner, _host);
        }
        return _adorner;
    }
}