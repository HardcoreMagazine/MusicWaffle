using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using MusicWaffle.Desktop.Models.Settings;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.Views.Dialog;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Views;

public partial class SettingsWindow
{
    private const int MaxKeyBufferSize = 3;
    private readonly DispatcherTimer _keyCaptureTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
    private List<Key> KeyBuffer { get; } = [];
    private HotkeyBinding? _hotkeyRebind = null;
    
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        
        // only capture keys when rebinding is in progress
        if (_hotkeyRebind != null)
        {
            // captured keys must not reach the window buttons (Enter -> default button, Escape -> cancel button)
            e.Handled = true;
            
            if (e.Key == Key.Escape) // rebind canceled
            {
                _keyCaptureTimer.Stop();
                ClearRebind();
                return;
            }
            
            // start the timer if not active
            if (!_keyCaptureTimer.IsEnabled)
            {
                _keyCaptureTimer.Start();
            }
            
            KeyBuffer.Add(e.Key);
            
            _hotkeyRebind.TransitionText = string.Join(" + ", KeyBuffer);
            
            if (KeyBuffer.Count == MaxKeyBufferSize)
            {
                _keyCaptureTimer.Stop();
                ApplyHotkeyBinding();
            }
        }
    }
    
    private void KeyCaptureTimeout(object? sender, EventArgs e)
    {
        _keyCaptureTimer.Stop();
        
        if (_hotkeyRebind != null && KeyBuffer.Count > 0)
        {
            // captured any keys -> apply
            ApplyHotkeyBinding();
        }
        else
        {
            // captured no keys -> cancel operation
            ClearRebind();
        }
    }
    
    private void ClearRebind()
    {
        _hotkeyRebind?.TransitionText = null;
        _hotkeyRebind = null;
        KeyBuffer.Clear();
    }
    
    private async void ApplyHotkeyBinding()
    {
        if (_hotkeyRebind != null && DataContext is SettingsViewModel vm)
        {
            var target = _hotkeyRebind;
            var sequence = KeyBuffer.ToList();
            ClearRebind();
            
            if (ReservedHotkeys.IsReserved(sequence))
            {
                // hardcoded in the app -> notice only, the binding stays as it was
                await new Notice("Dialog_Warning", "Message_HotkeyReserved").ShowDialog(this);
            }
            else
            {
                // same sequence as it already has is not a conflict
                var conflictingBind = target.Sequence.SequenceEqual(sequence)
                    ? null
                    : vm.Snapshot.General.Hotkeys.FirstOrDefault(x => x.Sequence.SequenceEqual(sequence));
                
                if (conflictingBind != null)
                {
                    // if conflicting binding exists -> confirm override
                    var dialog = new Confirm("Dialog_ConfirmAction", "Message_ConfirmHotkeyOverride");
                    if (await dialog.ShowDialog<bool>(this))
                    {
                        conflictingBind.Sequence = [];
                        target.Sequence = sequence;
                    }
                }
                else
                {
                    // otherwise -> apply keybind update
                    target.Sequence = sequence;
                }
            }
        }
    }

    private void HotkeyItemOnDoubleClick(object? sender, TappedEventArgs e)
    {
        if (sender is Control control && control.Tag is HotkeyBinding binding)
        {
            // finish the previous rebind first: apply it if any keys were captured, cancel otherwise
            KeyCaptureTimeout(null, EventArgs.Empty);
            
            _hotkeyRebind = binding;
            _hotkeyRebind.TransitionText = LocalizationManager.Instance["Message_PressKey"];
            
            _keyCaptureTimer.Start();
        }
    }

    private void ClearHotkeyOnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Control ctrl && ctrl.Tag is HotkeyBinding binding)
        {
            binding.Sequence = [];
        }
    }
}