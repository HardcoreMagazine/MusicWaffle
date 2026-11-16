using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using MusicWaffle.Desktop.Models.Settings;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.ViewModels.Dialog;
using MusicWaffle.Desktop.Views.Dialog;

namespace MusicWaffle.Desktop.Views;

internal partial class MainWindow : Window
{
    private const int MaxKeyBufferSize = 3; // same as in SettingsWindow (rebind capture)
    private readonly DispatcherTimer _keyBufferTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
    private List<Key> KeyBuffer { get; } = [];

    public MainWindow()
    {
        InitializeComponent();
        _keyBufferTimer.Tick += (_, _) => ClearKeyBuffer();
        Deactivated += (_, _) => ClearKeyBuffer();
    }
    
    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (DataContext is MainViewModel vm)
        {
            //TODO: in theory this should make app "remember" the last window state (properly)
            WindowState = vm.SettingsService.Live.GUI.WindowState;
            
            if (!vm.SettingsService.Live.General.Initialized)
            {
                // first launch -> display welcome window
                new InitialSetup
                {
                    DataContext = new InitialSetupViewModel(vm.SettingsService.Live)
                }.ShowDialog(this);
            }
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        
        if (e.Key == Key.F && e.KeyModifiers == KeyModifiers.Control)
        {
            e.Handled = true;
            HeaderMenuView.FocusSearchBox();
            return;
        }
        
        if (DataContext is MainViewModel vm && FocusManager?.GetFocusedElement() is not TextBox)
        {
            PushKey(e.Key);
            
            // try find existing keybind
            var binding = vm.SettingsService.Live.General.Hotkeys.FirstOrDefault(x => x.Sequence.SequenceEqual(KeyBuffer));
            if (binding != null)
            {
                ClearKeyBuffer();
                e.Handled = true;
                ExecuteHotkeyAction(vm, binding.Action);
            }
        }
    }
    
    private void PushKey(Key key)
    {
        if (KeyBuffer.Count == MaxKeyBufferSize)
        {
            // [A, B, C] + D -> [B, C, D]
            KeyBuffer.RemoveAt(0);
        }
        KeyBuffer.Add(key);
        
        // start the timer if not active
        if (!_keyBufferTimer.IsEnabled)
        {
            _keyBufferTimer.Start();
        }
    }
    
    private void ClearKeyBuffer()
    {
        _keyBufferTimer.Stop();
        KeyBuffer.Clear();
    }
    
    private static void ExecuteHotkeyAction(MainViewModel vm, HotkeyAction action)
    {
        switch (action)
        {
            case HotkeyAction.TogglePlay:
                vm.PlayerService.Playing = !vm.PlayerService.Playing;
                break;
            case HotkeyAction.NextItem:
                vm.PlaybackControls.Queue.NextItemCommand.Execute(null);
                break;
            case HotkeyAction.PreviousItem:
                vm.PlaybackControls.PreviousCommand.Execute(null);
                break;
            case HotkeyAction.ToggleMute:
                vm.PlayerService.Muted = !vm.PlayerService.Muted;
                break;
            case HotkeyAction.ToggleShuffle:
                vm.PlaybackControls.Queue.ShuffleEnabled = !vm.PlaybackControls.Queue.ShuffleEnabled;
                break;
            case HotkeyAction.ToggleRepeat:
                vm.PlaybackControls.ToggleRepeatModeCommand.Execute(null);
                break;
            case HotkeyAction.None:
            default:
                break;
        }
    }
}