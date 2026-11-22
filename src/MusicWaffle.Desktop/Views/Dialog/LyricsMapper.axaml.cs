using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using MusicWaffle.Desktop.ViewModels.Dialog;

namespace MusicWaffle.Desktop.Views.Dialog;

public partial class LyricsMapper : Window
{
    // a held key repeats: only its first press counts
    private readonly HashSet<Key> _held = [];
    
    public LyricsMapper()
    {
        InitializeComponent();
        
        AddHandler(KeyDownEvent, HandleShortcutKeyDown, RoutingStrategies.Tunnel);
        AddHandler(KeyUpEvent, HandleShortcutKeyUp, RoutingStrategies.Tunnel);
        Deactivated += (_, _) => _held.Clear();
    }
    
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        // the title-bar X is locked together with the buttons
        if (DataContext is LyricsMapperViewModel { IsBusy: true })
        {
            e.Cancel = true;
        }
        base.OnClosing(e);
    }
    
    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        if (DataContext is LyricsMapperViewModel vm)
        {
            vm.Dispose();
        }
    }
    
    private void SyncedBoxOnTextChanged(object? sender, TextChangedEventArgs e)
    {
        // the newest line stays in sight
        SyncedBox.CaretIndex = SyncedBox.Text?.Length ?? 0;
    }
    
    private async void PreviewBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is LyricsMapperViewModel vm)
        {
            await vm.TogglePreviewAsync();
        }
    }
    
    private void ResetBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is LyricsMapperViewModel vm)
        {
            vm.Reset();
        }
    }
    
    private void LastStampBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is LyricsMapperViewModel vm)
        {
            vm.GoToLastStamp();
        }
    }
    
    private void MapLineBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is LyricsMapperViewModel vm)
        {
            vm.MapNextLine();
        }
    }
    
    private void MapEmptyBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is LyricsMapperViewModel vm)
        {
            vm.MapEmpty();
        }
    }
    
    private void UndoBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is LyricsMapperViewModel vm)
        {
            vm.UndoLast();
        }
    }
    
    private async void ApplyBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is LyricsMapperViewModel vm && await vm.ApplyAsync())
        {
            Close();
        }
    }
    
    private void CancelBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
    
    // wired in the constructor (tunnel route), there is no such handler in the xaml
    private void HandleShortcutKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is LyricsMapperViewModel vm && e.KeyModifiers == KeyModifiers.None && !IsTyping(e.Source))
        {
            switch (e.Key)
            {
                case Key.Space:
                    // the next line of the text
                    if (_held.Add(e.Key))
                    {
                        vm.MapNextLine();
                    }
                    e.Handled = true;
                    break;
                case Key.Enter:
                    // a pause: a stamp without a text
                    if (_held.Add(e.Key))
                    {
                        vm.MapEmpty();
                    }
                    e.Handled = true;
                    break;
                case Key.Back:
                    vm.UndoLast();
                    e.Handled = true;
                    break;
                case Key.Left:
                    // a held key goes on: the play head runs
                    vm.SeekBack();
                    e.Handled = true;
                    break;
                case Key.Right:
                    vm.SeekForward();
                    e.Handled = true;
                    break;
                default:
                    break;
            }
        }
    }
    
    private void HandleShortcutKeyUp(object? sender, KeyEventArgs e)
    {
        _held.Remove(e.Key);
    }
    
    private static bool IsTyping(object? source)
    {
        // the box of the tolerance needs its keys
        return source is TextBox { IsReadOnly: false };
    }
}