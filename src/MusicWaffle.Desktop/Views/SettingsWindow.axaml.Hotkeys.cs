using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using MusicWaffle.Desktop.Models;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Desktop.Views.Dialog;
using MusicWaffle.Localization;
using HotkeyBinding = MusicWaffle.Desktop.Models.Settings.HotkeyBinding;

namespace MusicWaffle.Desktop.Views;

internal partial class SettingsWindow : Window
{
    private DispatcherTimer _keyCaptureTimer;
    
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        
        // only capture keys when rebinding is in progress
        if (DataContext is SettingsViewModel vm && vm.HotkeyRebind != null)
        {
            if (e.Key == Key.Escape) // rebind canceled
            {
                _keyCaptureTimer.Stop();
                vm.ClearRebind();
                e.Handled = true;
                return;
            }
            
            // start the timer if not active
            if (!_keyCaptureTimer.IsEnabled)
            {
                _keyCaptureTimer.Start();
            }
            
            vm.KeyBuffer.Add(e.Key);
            
            vm.HotkeyRebind.TransitionText = string.Join(" + ", vm.KeyBuffer);
            
            if (vm.IsKeyBufferFull())
            {
                _keyCaptureTimer.Stop();
                ApplyHotkeyBinding(vm);
                e.Handled = true;
            }
        }
    }
    
    private void HotkeyItemOnDoubleClick(object? sender, TappedEventArgs e)
    {
        if (sender is Control control && control.Tag is HotkeyBinding binding)
        {
            if (DataContext is SettingsViewModel vm)
            {
                ApplyHotkeyBinding(vm);
                
                vm.HotkeyRebind = binding;
                vm.HotkeyRebind.TransitionText = LocalizationManager.Instance["Message_PressKey"];
                
                _keyCaptureTimer.Start();
            }
        }
    }
    
    private void ClearHotkeyOnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Control ctrl && ctrl.Tag is HotkeyBinding binding)
        {
            if (DataContext is SettingsViewModel vm)
            {
                vm.ClearBindingCommand.Execute(binding.Action);
            }
        }
    }
    
    private void KeyCaptureTimeout(object? sender, EventArgs e)
    {
        _keyCaptureTimer.Stop();
        
        if (DataContext is SettingsViewModel vm)
        {
            if (vm.HotkeyRebind != null && vm.KeyBuffer.Count > 0)
            {
                // captured any keys -> apply
                ApplyHotkeyBinding(vm);
            }
            else
            {
                // captured no keys -> cancel operation
                vm.ClearRebind();
            }
        }
    }
    
    private async void ApplyHotkeyBinding(SettingsViewModel vm)
    {
        if (vm.HotkeyRebind != null)
        {
            var conflictingBind = vm.FindConflictingBinding();
            if (conflictingBind != null)
            {
                // if conflicting binding exists -> confirm override
                var dialog = new Confirm("Dialog_ConfirmAction", "Message_ConfirmHotkeyOverride");
                if (await dialog.ShowDialog<bool>(this))
                {
                    vm.ClearBindingCommand.Execute(conflictingBind.Action);
                    vm.ApplyBinding();
                }
            }
            else
            {
                // otherwise -> apply keybind update
                vm.ApplyBinding();
            }
            
            vm.ClearRebind();
        }
    }
}