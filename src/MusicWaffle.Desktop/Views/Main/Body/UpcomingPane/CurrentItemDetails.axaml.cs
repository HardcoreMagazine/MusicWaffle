using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.Player.Lyrics;
using MusicWaffle.Desktop.ViewModels.Dialog;
using MusicWaffle.Desktop.ViewModels.Main.Body;
using MusicWaffle.Desktop.Views.Dialog;

namespace MusicWaffle.Desktop.Views.Main.Body.UpcomingPane;

internal partial class CurrentItemDetails : UserControl
{
    private TopLevel? _topLevel;
    
    public CurrentItemDetails()
    {
        InitializeComponent();
        LyricsListBox.AddHandler(PointerPressedEvent, LyricsListBoxOnPointerClick, RoutingStrategies.Tunnel, true);
        LyricsGrid.AddHandler(ContextRequestedEvent, LyricsGridOnContextRequested, RoutingStrategies.Tunnel);
        DataContextChanged += OnDataContextChanged;
    }
    
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        // presses anywhere in the window, including on controls that never take focus
        _topLevel = TopLevel.GetTopLevel(this);
        _topLevel?.AddHandler(PointerPressedEvent, WindowOnPointerPressed, RoutingStrategies.Tunnel, true);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _topLevel?.RemoveHandler(PointerPressedEvent, WindowOnPointerPressed);
        _topLevel = null;
        base.OnDetachedFromVisualTree(e);
    }
    
    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is QueueViewModel vm)
        {
            vm.ActiveLyricChanged -= OnActiveLyricChanged;
            vm.ActiveLyricChanged += OnActiveLyricChanged;
        }
    }

    private void OnActiveLyricChanged(SyncLyricLine activeLine)
    {
        Dispatcher.UIThread.Post(() => ScrollToLyric(activeLine), DispatcherPriority.Loaded);
    }

    private void ScrollToLyric(SyncLyricLine activeLine)
    {
        var index = LyricsListBox.Items.IndexOf(activeLine);
        if (index >= 0)
        {
            const double lineHeightPx = 23d;
            var containerHeight = LyricsListBox.Bounds.Height;
            var visibleLines = containerHeight > 0 ? Math.Max(4, (int)(containerHeight / lineHeightPx)) : 4;
            var halfViewport = visibleLines / 2;
            var topIndex = Math.Max(0, index - halfViewport);
            var bottomIndex = Math.Min(LyricsListBox.Items.Count - 1, index + halfViewport);
            var bottomItem = LyricsListBox.Items[bottomIndex];
            var topItem = LyricsListBox.Items[topIndex];
            if (bottomItem != null)
            {
                LyricsListBox.ScrollIntoView(bottomItem);
            }
            if (topItem != null)
            {
                LyricsListBox.ScrollIntoView(topItem);
            }
        }
    }
    
    private void LyricGridOnDoubleClick(object? sender, TappedEventArgs e)
    {
        if (DataContext is QueueViewModel vm && !vm.LyricEditMode)
        {
            vm.LyricEditMode = true;
        }
    }

    private void LyricGridMenuItemOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is QueueViewModel vm && sender is MenuItem menuItem)
        {
            switch (menuItem.Name)
            {
                case nameof(LyricGridEnableEdit):
                    vm.LyricEditMode = true;
                    break;
                case nameof(LyricGridMapLyrics):
                    OpenLyricsMapper(vm);
                    break;
                case nameof(LyricsGridSaveChange):
                    vm.UpdateActiveItemLyricsCommand.Execute(null);
                    break;
                case nameof(LyricsGridCancelChange):
                    vm.LyricEditMode = false;
                    break;
            }
        }
    }

    private void OnLyricsSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (DataContext is QueueViewModel vm && LyricsListBox.SelectedItem is SyncLyricLine line)
        {
            vm.SeekToLyricCommand.Execute(line);
            LyricsListBox.SelectedItem = null;
            e.Handled = true;
        }
    }

    private void LyricsListBoxOnPointerClick(object? sender, PointerPressedEventArgs e)
    {
        // right-click must only open the ContextMenu, not seek to the lyric line
        if (e.Properties.IsRightButtonPressed)
        {
            e.Handled = true;
        }
    }

    private void LyricsGridOnContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        if (DataContext is QueueViewModel vm && LyricsGrid.ContextMenu is { } menu)
        {
            ShowMapLyrics(menu, vm);
            
            // plugins get no say while the lyrics are edited
            if (vm.LyricEditMode)
            {
                menu.ClearPluginItems();
            }
            else
            {
                menu.ShowPluginItems(MenuSlot.Lyrics, PluginMapper.ToMenuContext(MenuSlot.Lyrics, vm.Active?.Item));
            }
        }
    }

    private static void ShowMapLyrics(ContextMenu menu, QueueViewModel vm)
    {
        if (menu.Items.OfType<MenuItem>().FirstOrDefault(x => x.Name == nameof(LyricGridMapLyrics)) is { } item)
        {
            item.IsVisible = !vm.LyricEditMode && GetMappableTrack(vm) != null;
        }
    }
    
    private void OpenLyricsMapper(QueueViewModel vm)
    {
        if (GetMappableTrack(vm) is { } track && TopLevel.GetTopLevel(this) is Window owner)
        {
            new LyricsMapper
            {
                DataContext = new LyricsMapperViewModel(track)
            }.Show(owner);
        }
    }
    
    /// <summary>
    /// The playing track when it can be written and its file has unsynchronized lyrics of its own
    /// </summary>
    private static Track? GetMappableTrack(QueueViewModel vm)
    {
        return vm.Active?.Item is Track { Inaccessible: false, Data: not null, Lyrics.HasEmbeddedUnsynced: true } track ? track : null;
    }

    private void LyricsEditBoxOnKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is QueueViewModel vm)
        {
            if (e.Key == Key.S && e.KeyModifiers == KeyModifiers.Control)
            {
                vm.UpdateActiveItemLyricsCommand.Execute(null);
                e.Handled = true;
            }
            else
            {
                if (e.Key == Key.Escape)
                {
                    vm.LyricEditMode = false;
                    e.Handled = true;
                }
            }
        }
    }

    private void LyricsEditBoxOnLostFocus(object? sender, FocusChangedEventArgs e)
    {
        // the menu of the box (right-click) takes the focus while it is open: the edit goes on, the menu decides
        if (DataContext is QueueViewModel vm && LyricsEditBox.ContextMenu is not { IsOpen: true })
        {
            vm.LyricEditMode = false;
        }
    }
    
    private void LyricsEditModeContextMenuOnClosed(object? sender, RoutedEventArgs e)
    {
        // the menu does not give the focus back: the edit goes on in the box
        if (DataContext is QueueViewModel { LyricEditMode: true })
        {
            LyricsEditBox.Focus();
        }
    }
    
    private void WindowOnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        // a press outside the edit box ends the edit; presses on the box itself (right-click -> its menu) do not
        if (DataContext is QueueViewModel { LyricEditMode: true } vm
            && e.Source is Visual source
            && !ReferenceEquals(source, LyricsEditBox)
            && !LyricsEditBox.IsVisualAncestorOf(source))
        {
            vm.LyricEditMode = false;
        }
    }
}