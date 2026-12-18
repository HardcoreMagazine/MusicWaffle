using System.Collections.Generic;
using System.Linq;
using Avalonia.Input;

namespace MusicWaffle.Desktop.Models.Settings;

/// <summary>
/// Keys the app already uses (tables, queue, lyrics editor, main window): they can't be bound to a hotkey
/// </summary>
internal static class ReservedHotkeys
{
    private static readonly Key[] Plain =
    [
        Key.Delete,
        Key.Up,
        Key.Down,
        Key.Left,
        Key.Right,
        Key.PageUp,
        Key.PageDown,
        Key.Home,
        Key.End,
        Key.Enter,
        Key.Tab
    ];
    private static readonly Key[] WithCtrl =
    [
        Key.F,
        Key.S,
        Key.A,
        Key.C,
        Key.Insert
    ];
    
    /// <summary>
    /// Plain keys are reserved anywhere in the sequence, Ctrl combinations only after a Ctrl key
    /// </summary>
    public static bool IsReserved(IEnumerable<Key> sequence)
    {
        var reserved = false;
        var ctrlPressed = false;
        foreach (var key in sequence)
        {
            if (Plain.Contains(key) || (ctrlPressed && WithCtrl.Contains(key)))
            {
                reserved = true;
            }
            
            ctrlPressed |= key is Key.LeftCtrl or Key.RightCtrl;
        }
        return reserved;
    }
}