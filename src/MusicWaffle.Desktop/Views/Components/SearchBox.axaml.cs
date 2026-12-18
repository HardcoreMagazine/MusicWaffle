using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MusicWaffle.Core.Search;
using MusicWaffle.Core.Search.Models;

namespace MusicWaffle.Desktop.Views.Components;

/// <summary>
/// Text box for search queries. Offers field names for the word being typed (never forced):
/// - Down / Up move over the offered names, Tab takes the highlighted one (or the first), Enter takes the highlighted one only
/// - Enter with nothing highlighted raises 'Submitted'. Esc closes the list first, then raises 'Escaped'
/// </summary>
internal partial class SearchBox : UserControl
{
    public event EventHandler? Submitted;
    public event EventHandler? Escaped;
    
    public static readonly StyledProperty<string?> TextProperty = 
        AvaloniaProperty.Register<SearchBox, string?>(nameof(Text), string.Empty, defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<SearchOptions?> OptionsProperty = 
        AvaloniaProperty.Register<SearchBox, SearchOptions?>(nameof(Options));
    public static readonly StyledProperty<SearchTarget> TargetProperty = 
        AvaloniaProperty.Register<SearchBox, SearchTarget>(nameof(Target), SearchTarget.Track);
    public static readonly StyledProperty<string?> WatermarkProperty = 
        AvaloniaProperty.Register<SearchBox, string?>(nameof(Watermark));
    
    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }
    
    /// <summary>
    /// Culture and localized field names. Without it there is nothing to suggest
    /// </summary>
    public SearchOptions? Options
    {
        get => GetValue(OptionsProperty);
        set => SetValue(OptionsProperty, value);
    }
    
    /// <summary>
    /// What is searched when the text has no "type:"
    /// </summary>
    public SearchTarget Target
    {
        get => GetValue(TargetProperty);
        set => SetValue(TargetProperty, value);
    }
    
    public string? Watermark
    {
        get => GetValue(WatermarkProperty);
        set => SetValue(WatermarkProperty, value);
    }
    
    private SearchSuggestionSet? _set = null;
    private List<string> _names = [];
    private bool _syncing = false;
    private bool _updatePending = false;
    
    public SearchBox()
    {
        InitializeComponent();
        
        SuggestionPopup.PlacementTarget = Box;
        Box.PropertyChanged += BoxOnPropertyChanged;
        Box.LostFocus += BoxOnLostFocus;
        Box.AddHandler(KeyDownEvent, BoxOnKeyDown, RoutingStrategies.Tunnel);
    }
    
    public void FocusAndSelectAll()
    {
        Box.Focus();
        Box.SelectAll();
    }
    
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        
        if (change.Property == TextProperty)
        {
            // text set from outside (the query builder, an example): no suggestions for it
            if (!_syncing && Box.Text != (Text ?? string.Empty))
            {
                _syncing = true;
                Box.Text = Text ?? string.Empty;
                _syncing = false;
            }
        }
        else
        {
            if (change.Property == WatermarkProperty)
            {
                Box.PlaceholderText = Watermark;
            }
            else
            {
                if (change.Property == TargetProperty)
                {
                    CloseSuggestions();
                }
            }
        }
    }
    
    private void BoxOnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == TextBox.TextProperty && !_syncing)
        {
            _syncing = true;
            Text = Box.Text ?? string.Empty;
            _syncing = false;
        }
        
        // the caret moves after the text does: suggestions are made once both are final
        if ((e.Property == TextBox.TextProperty || e.Property == TextBox.CaretIndexProperty) && !_updatePending)
        {
            _updatePending = true;
            Dispatcher.UIThread.Post(UpdateSuggestions, DispatcherPriority.Input);
        }
    }
    
    private void BoxOnLostFocus(object? sender, RoutedEventArgs e)
    {
        // a click on a name does not take the focus away, but stay safe when it does
        if (!SuggestionList.IsPointerOver)
        {
            CloseSuggestions();
        }
    }
    
    private void BoxOnKeyDown(object? sender, KeyEventArgs e)
    {
        var isOpen = SuggestionPopup.IsOpen && _set != null;
        
        switch (e.Key)
        {
            case Key.Down when isOpen:
                MoveHighlight(1);
                e.Handled = true;
                break;
            case Key.Up when isOpen:
                MoveHighlight(-1);
                e.Handled = true;
                break;
            case Key.Tab when isOpen && e.KeyModifiers == KeyModifiers.None:
                Accept(Math.Max(0, SuggestionList.SelectedIndex));
                e.Handled = true;
                break;
            case Key.Enter:
                if (isOpen && SuggestionList.SelectedIndex >= 0)
                {
                    Accept(SuggestionList.SelectedIndex);
                }
                else
                {
                    CloseSuggestions();
                    Submitted?.Invoke(this, EventArgs.Empty);
                }
                e.Handled = true;
                break;
            case Key.Escape:
                if (isOpen)
                {
                    CloseSuggestions();
                    e.Handled = true;
                }
                else
                {
                    Escaped?.Invoke(this, EventArgs.Empty);
                }
                break;
            default:
                break;
        }
    }
    
    private void SuggestionListOnTapped(object? sender, TappedEventArgs e)
    {
        if ((e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true) is { DataContext: string name })
        {
            Accept(_names.IndexOf(name));
        }
    }
    
    private void UpdateSuggestions()
    {
        _updatePending = false;
        
        if (Options == null || !Box.IsFocused)
        {
            CloseSuggestions();
            return;
        }
        
        var suggestions = SearchAutocomplete.GetSuggestions(Box.Text, Box.CaretIndex, Target, Options);
        if (suggestions == null || suggestions.Names.Count == 0)
        {
            CloseSuggestions();
            return;
        }
        
        _set = suggestions;
        _names = suggestions.Names.ToList();
        SuggestionList.ItemsSource = _names;
        SuggestionList.SelectedIndex = -1;
        SuggestionHost.MinWidth = Box.Bounds.Width;
        SuggestionPopup.IsOpen = true;
    }
    
    private void MoveHighlight(int step)
    {
        // -1 (nothing highlighted) is a stop of its own, so Up from the first name leaves the list
        var stops = _names.Count + 1;
        var index = (SuggestionList.SelectedIndex + 1 + step + stops) % stops - 1;
        SuggestionList.SelectedIndex = index;
    }
    
    private void Accept(int index)
    {
        if (_set != null && index >= 0 && index < _set.Names.Count)
        {
            var text = _set.Accept(Box.Text ?? string.Empty, index, out var caret);
            CloseSuggestions();
            
            Box.Text = text;
            Box.CaretIndex = caret;
            Box.Focus();
        }
    }
    
    private void CloseSuggestions()
    {
        _set = null;
        SuggestionPopup.IsOpen = false;
    }
}
