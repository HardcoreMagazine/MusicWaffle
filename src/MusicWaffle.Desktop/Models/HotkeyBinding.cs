using System.Collections.Generic;
using Avalonia.Input;

namespace MusicWaffle.Desktop.Models;

internal class HotkeyBinding
{ 
    public HotkeyAction Action { get; set; }
    public List<Key> Sequence { get; set; }

    public HotkeyBinding(HotkeyAction action, List<Key> sequence)
    {
        Action = action;
        Sequence = sequence;
    }
}