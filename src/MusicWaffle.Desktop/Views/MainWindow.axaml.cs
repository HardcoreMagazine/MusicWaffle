using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Models.Playback;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Settings;
using MusicWaffle.Desktop.Services.App;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.ViewModels.Dialog;
using MusicWaffle.Desktop.Views.Dialog;

namespace MusicWaffle.Desktop.Views;

internal partial class MainWindow : Window
{
    private const int MaxKeyBufferSize = 3; // same as in SettingsWindow (rebind capture)
    private readonly DispatcherTimer _keyBufferTimer = new DispatcherTimer
    {
        Interval = TimeSpan.FromSeconds(2)
    };
    private List<Key> KeyBuffer { get; } = [];
    private bool _closeConfirmPending; // the question is on screen
    private bool _closeConfirmed; // the answer was yes: the next close goes through
    private bool _playbackLostPending; // the notice is on screen
    private bool _updateCheckStarted; // once per start, however many times the window is "loaded"

    public MainWindow(MainViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        
        Activated += ShowSetupOnFirstActivation;
        
        _keyBufferTimer.Tick += (_, _) => ClearKeyBuffer();
        Deactivated += (_, _) => ClearKeyBuffer();
    }
    
    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (DataContext is MainViewModel vm)
        {
            WindowState = vm.SettingsService.Live.GUI.WindowState;
            
            vm.PlayerService.PlaybackLost -= OnPlaybackLost;
            vm.PlayerService.PlaybackLost += OnPlaybackLost;
            
            if (vm.SettingsService.Live.General.CheckForUpdatesOnStartup && !_updateCheckStarted)
            {
                _updateCheckStarted = true;
                CheckForUpdate();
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
            
            // look for an existing binding for the typed keys
            var binding = vm.SettingsService.Live.General.Hotkeys.FirstOrDefault(x => x.Sequence.SequenceEqual(KeyBuffer));
            if (binding != null)
            {
                ClearKeyBuffer();
                e.Handled = true;
                ExecuteHotkeyAction(vm, binding.Action);
            }
        }
    }
    
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        
        if (e.Cancel || _closeConfirmed || !NeedsCloseConfirmation(e))
        {
            return;
        }
        
        // the window stays until the answer is yes; a second close request while the question is open just waits
        e.Cancel = true;
        if (!_closeConfirmPending)
        {
            _closeConfirmPending = true;
            Dispatcher.UIThread.Post(ConfirmClose); // not from inside the closing of the window
        }
    }
    
    // the first-run wizard opens on the first activation: by then the window manager has finished showing the window
    private void ShowSetupOnFirstActivation(object? sender, EventArgs e)
    {
        Activated -= ShowSetupOnFirstActivation;
        if (DataContext is MainViewModel vm)
        {
            if (!vm.SettingsService.Live.General.Initialized)
            {
                new InitialSetup
                {
                    DataContext = new InitialSetupViewModel(vm.SettingsService.Live)
                }.ShowDialog(this);
            }
        }
    }
    
    private void PushKey(Key key)
    {
        if (KeyBuffer.Count == MaxKeyBufferSize)
        {
            // the buffer is full: drop the oldest key, e.g. [A, B, C] + D becomes [B, C, D]
            KeyBuffer.RemoveAt(0);
        }
        KeyBuffer.Add(key);
        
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
            case HotkeyAction.Refresh:
                WeakReferenceMessenger.Default.Send(new Messages.RefreshRequested());
                break;
            case HotkeyAction.None:
            default:
                break;
        }
    }
    
    private bool NeedsCloseConfirmation(WindowClosingEventArgs e)
    {
        // only the user closing the window is asked: the system shutting down, or the app shutting down by itself (restart), is not
        if (e.CloseReason is not (WindowCloseReason.WindowClosing or WindowCloseReason.Undefined))
        {
            return false;
        }
        
        return DataContext is MainViewModel vm 
               && vm.SettingsService.Live.General.ConfirmAppCloseOnPlaying 
               && vm.PlayerService.Playing;
    }
    
    private async void CheckForUpdate()
    {
        var updateAvailable = await UpdateCheckService.CheckForUpdatesAsync();
        // no network, no answer, no newer release: nothing is shown
        if (updateAvailable 
            && await new Confirm("Dialog_UpdateAvailable", "Message_UpdateAvailable")
                .ShowDialog<bool>(this))
        {
            try
            {
                if (!await Launcher.LaunchUriAsync(new Uri(UpdateCheckService.ReleasePageUrl)))
                {
                    Log.Write(LogType.ERROR, $"[MainWindow] Failed to open '{UpdateCheckService.ReleasePageUrl}'");
                }
            }
            catch (Exception ex)
            {
                Log.Write(LogType.ERROR, $"[MainWindow] Failed to open '{UpdateCheckService.ReleasePageUrl}': '{ex.Message}'");
            }
        }
    }
    
    private async void OnPlaybackLost(IMediaItem item)
    {
        // one notice at a time: a second loss while it is open is only logged (by the player)
        if (!_playbackLostPending)
        {
            _playbackLostPending = true;
            await new Notice("Dialog_PlaybackLost", "Message_PlaybackLost").ShowDialog(this);
            _playbackLostPending = false;
        }
    }
    
    private async void ConfirmClose()
    {
        _closeConfirmed = await new Confirm("Dialog_ConfirmAction", "Message_ConfirmCloseWhenPlaying").ShowDialog<bool>(this);
        _closeConfirmPending = false;
        
        if (_closeConfirmed)
        {
            Close();
        }
    }
}