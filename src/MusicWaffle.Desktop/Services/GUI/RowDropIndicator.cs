using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Media;

namespace MusicWaffle.Desktop.Services.GUI;

/// <summary>
/// A frame around one row of a table: the row a drop would go into.
/// It lives in the adorner layer, as the drop indicator of the grid itself, so the rows and the layout are not touched
/// </summary>
internal sealed class RowDropIndicator
{
    private readonly DataGrid _grid;
    private Canvas? _adorner;
    private Rectangle? _frame;
    
    public RowDropIndicator(DataGrid grid)
    {
        _grid = grid;
    }
    
    public void Show(DataGridRow row)
    {
        if (GetOrCreate() != null && _frame != null && row.TransformToVisual(_grid) is { } transform)
        {
            var bounds = new Rect(row.Bounds.Size).TransformToAABB(transform);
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
        if (_adorner == null && AdornerLayer.GetAdornerLayer(_grid) is { } layer)
        {
            // the colour of the grid's own drop indicator (a placeholder when the theme has none)
            IBrush stroke = _grid.TryFindResource("DataGridRowDropIndicatorBrush", out var resource) && resource is IBrush brush
                ? brush
                : Brushes.DodgerBlue;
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
            AdornerLayer.SetAdornedElement(_adorner, _grid);
        }
        return _adorner;
    }
}