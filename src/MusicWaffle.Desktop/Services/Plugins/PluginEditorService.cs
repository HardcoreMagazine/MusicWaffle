using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// Buttons of the track editor of all plugins. An editor asks for the buttons of a tab every time it shows a track
/// </summary>
internal static class PluginEditorService
{
    /// <summary>
    /// Raised (on any thread) when a button was added or removed: an editor that is open refreshes its tabs
    /// </summary>
    public static event Action? Changed;
    
    private static readonly object Gate = new();
    private static readonly List<PluginEditorEntry> Entries = [];
    private static long _sequence;
    
    /// <summary>
    /// Throws ArgumentException when the action is not usable or the plugin has an action with this ID already
    /// </summary>
    public static void Add(string pluginID, IPluginLog log, EditorSlot slot, EditorActionDescriptor action)
    {
        if (string.IsNullOrWhiteSpace(action.ID))
        {
            throw new ArgumentException("An editor action needs an ID");
        }
        if (string.IsNullOrWhiteSpace(action.Text))
        {
            throw new ArgumentException($"Editor action '{action.ID}' needs a text");
        }
        if (action.Execute == null)
        {
            throw new ArgumentException($"Editor action '{action.ID}' needs an action");
        }
        
        lock (Gate)
        {
            if (Entries.Any(x => x.PluginID == pluginID && x.Action.ID == action.ID))
            {
                throw new ArgumentException($"Editor action '{action.ID}' is added already");
            }
            Entries.Add(new PluginEditorEntry(pluginID, log, slot, action, Interlocked.Increment(ref _sequence)));
        }
        
        Changed?.Invoke();
    }
    
    public static void Remove(string pluginID, string actionID)
    {
        bool removed;
        lock (Gate)
        {
            removed = Entries.RemoveAll(x => x.PluginID == pluginID && x.Action.ID == actionID) > 0;
        }
        
        if (removed)
        {
            Changed?.Invoke();
        }
    }
    
    public static void RemoveAll(string pluginID)
    {
        bool removed;
        lock (Gate)
        {
            removed = Entries.RemoveAll(x => x.PluginID == pluginID) > 0;
        }
        
        if (removed)
        {
            Changed?.Invoke();
        }
    }
    
    /// <summary>
    /// The buttons of the slot: by "Order", then in the order they were added (visibility is not asked)
    /// </summary>
    public static IReadOnlyList<PluginEditorEntry> GetEntries(EditorSlot slot)
    {
        lock (Gate)
        {
            return Entries
                .Where(x => x.Slot == slot)
                .OrderBy(x => x.Action.Order)
                .ThenBy(x => x.Sequence)
                .ToList();
        }
    }
    
    /// <summary>
    /// A failing "IsVisible" hides the button
    /// </summary>
    public static bool IsVisible(PluginEditorEntry entry, EditorContext context)
    {
        try
        {
            return entry.Action.IsVisible?.Invoke(context) ?? true;
        }
        catch (Exception ex)
        {
            entry.Log.Error($"Editor action '{entry.Action.ID}' failed to tell if it is shown", ex);
            return false;
        }
    }
    
    /// <summary>
    /// A failing "IsEnabled" disables the button
    /// </summary>
    public static bool IsEnabled(PluginEditorEntry entry, EditorContext context)
    {
        try
        {
            return entry.Action.IsEnabled?.Invoke(context) ?? true;
        }
        catch (Exception ex)
        {
            entry.Log.Error($"Editor action '{entry.Action.ID}' failed to tell if it is enabled", ex);
            return false;
        }
    }
    
    /// <summary>
    /// Runs the action on a thread pool thread; never throws, a failure is logged
    /// </summary>
    public static Task RunAsync(PluginEditorEntry entry, EditorContext context)
    {
        return Task.Run(async () =>
        {
            try
            {
                await entry.Action.Execute(context).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                entry.Log.Error($"Editor action '{entry.Action.ID}' failed", ex);
            }
        });
    }
}
