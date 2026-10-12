using System.Collections.Generic;
using System.Linq;
using Avalonia.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Desktop.Models;
using MusicWaffle.Desktop.Models.Settings;
using HotkeyBinding = MusicWaffle.Desktop.Models.Settings.HotkeyBinding;

namespace MusicWaffle.Desktop.ViewModels;

internal partial class SettingsViewModel
{
    public List<Key> KeyBuffer = [];
    
    [ObservableProperty]
    private HotkeyBinding? _hotkeyRebind = null;
    
    private const int MaxBufferSize = 3;
    
    public HotkeyBinding? FindConflictingBinding()
    {
        if (HotkeyRebind?.Sequence.SequenceEqual(KeyBuffer) == true)
        {
            return null;
        }
        else
        {
            return Snapshot.General.Hotkeys
                .FirstOrDefault(x => x.Sequence.SequenceEqual(KeyBuffer));
        }
    }
    
    public void ClearRebind()
    {
        HotkeyRebind?.TransitionText = null;
        HotkeyRebind = null;
        KeyBuffer.Clear();
    }
    
    public bool IsKeyBufferFull()
    {
        return KeyBuffer.Count == MaxBufferSize;
    }
    
    public void ApplyBinding()
    {
        Snapshot.General.Hotkeys
            .FirstOrDefault(x => x.Action == HotkeyRebind?.Action)?.Sequence = KeyBuffer.ToList();
    }
    
    [RelayCommand]
    private void ClearBinding(HotkeyAction? targetAction)
    {
        Snapshot.General.Hotkeys
            .FirstOrDefault(x => x.Action == targetAction)?.Sequence = [];
    }
}