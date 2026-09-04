using System;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace MusicWaffle.Desktop.Services;

/// <summary>
/// Provides MainWindow column definition; 3 columns
/// </summary>
internal class MainWindowColumnsExtension : MarkupExtension
{
    // modifying this string will affect the entire MainWindow
    private const string Definition = "0.2*, 0.6*, 0.2*"; //default: 20% 60% 20%
    
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        return ColumnDefinitions.Parse(Definition);
    }
}