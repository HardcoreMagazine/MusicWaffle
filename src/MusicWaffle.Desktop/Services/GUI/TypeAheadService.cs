using System;
using System.Collections.Generic;

namespace MusicWaffle.Desktop.Services.GUI;

internal static class TypeAheadService
{
    /// <summary>
    /// Finds the next item that starts with the typed character, wrapping around. Returns -1 if there is none
    /// </summary>
    public static int FindNext<T>(IReadOnlyList<T> ordered, int current, string? input, Func<T, string?> text)
    {
        if (!string.IsNullOrEmpty(input) && !char.IsControl(input[0]))
        {
            var key = char.ToUpperInvariant(input[0]);
            for (var step = 1; step <= ordered.Count; step++)
            {
                var i = (current + step) % ordered.Count;
                var value = text(ordered[i]);
                if (!string.IsNullOrEmpty(value) && char.ToUpperInvariant(value[0]) == key)
                {
                    return i;
                }
            }
        }
        return -1;
    }
}