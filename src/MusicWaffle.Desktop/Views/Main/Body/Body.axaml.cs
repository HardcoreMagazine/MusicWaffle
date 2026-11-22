using System;
using Avalonia.Controls;

namespace MusicWaffle.Desktop.Views.Main.Body;

internal partial class Body : UserControl
{
    public Body()
    {
        InitializeComponent();
    }

    private void UpcomingPaneOnSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (sender is Grid grid)
        {
            var queueRow = grid.RowDefinitions[0];
            var splitterRow = grid.RowDefinitions[1];
            var detailsRow = grid.RowDefinitions[2];
            queueRow.MaxHeight = Math.Max(queueRow.MinHeight, e.NewSize.Height - splitterRow.ActualHeight - detailsRow.MinHeight);
        }
    }
}