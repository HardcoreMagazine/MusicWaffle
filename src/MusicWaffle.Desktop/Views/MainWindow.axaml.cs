using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using MusicWaffle.Desktop.Models;
using MusicWaffle.Desktop.Models.Settings;
using MusicWaffle.Desktop.ViewModels;

namespace MusicWaffle.Desktop.Views;

internal partial class MainWindow : Window
{
    /// <summary>
    /// Max supported shortcut length 
    /// </summary>
    private const int MaxBufferSize = 3;
    
    /// <summary>
    /// Key press buffer
    /// </summary>
    private readonly List<Key> _keyBuffer = [];
    
    /// <summary>
    /// Timestamp: when was the last key press
    /// </summary>
    private DateTime _lastKeyPressTime = DateTime.Now;
    
    /// <summary>
    /// Key press timeout
    /// </summary>
    private const int KeyPressTimeout = 1000; // in milliseconds
    
    public MainWindow()
    {
        InitializeComponent();
    }
    
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        
        if (DataContext is MainViewModel vm)
        {
            var hotkeys = vm.AppSettingsService.Current.General.Hotkeys;
            
            // when time difference exceeds timeout -> reset buffer, save current timestamp
            if (DateTime.Now is var now && (now - _lastKeyPressTime).TotalMilliseconds > KeyPressTimeout && _keyBuffer.Count > 0)
            {
                _keyBuffer.Clear();
                _lastKeyPressTime = now;
            }
            
            _keyBuffer.Add(e.Key);
            
            // if we somehow managed to get past the timer and hit 4+ keys instead of 'MaxBufferSize' -> remove first element
            if (_keyBuffer.Count >= MaxBufferSize)
            {
                _keyBuffer.RemoveAt(0);
            }
            
            // try to find action matching key sequence
            var match = hotkeys.FirstOrDefault(x => x.Sequence.SequenceEqual(_keyBuffer));
            if (match != null)
            {
                ExecuteHotkeyAction(match.Action, vm);
                _keyBuffer.Clear();
                // mark event handled
                // only placed here because marking in every other case will break interaction (search, navigation) [unverified]
                e.Handled = true;
            }
        }
    }
    
    private void ExecuteHotkeyAction(HotkeyAction action, MainViewModel vm)
    {
        switch (action)
        {
            case HotkeyAction.TogglePlay:
                vm.Player.Playing = !vm.Player.Playing;
                break;
            case HotkeyAction.NextTrack:
                vm.Player.NextTrackCommand.Execute(null);
                break;
            case HotkeyAction.PreviousTrack:
                vm.Player.PreviousTrackCommand.Execute(null);
                break;
            case HotkeyAction.ToggleMute:
                vm.Player.Muted = !vm.Player.Muted;
                break;
            case HotkeyAction.ToggleShuffle:
                vm.Player.ShuffleEnabled = !vm.Player.ShuffleEnabled;
                break;
            case HotkeyAction.ToggleRepeat:
                vm.Player.ToggleRepeatModeCommand.Execute(null);
                break;
            case HotkeyAction.None:
            default:
                break;
        }
    }
}