using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MusicWaffle.Desktop.Models.Plugins;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// Buttons and checkboxes of the track editor of all plugins. An editor asks for the ones of a tab every time it shows a track
/// </summary>
internal static class PluginEditorService
{
    /// <summary>
    /// Raised (on any thread) when a button or a checkbox was added or removed: an editor that is open refreshes its tabs
    /// </summary>
    public static event Action? Changed;
    
    private static readonly object Gate = new();
    private static readonly List<PluginEditorEntry> Entries = [];
    private static readonly List<PluginEditorToggleEntry> ToggleEntries = [];
    private static long _sequence;
    
    /// <summary>
    /// Throws ArgumentException when the action is not usable or the plugin has an action or a checkbox with this ID already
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
            if (Entries.Any(x => x.PluginID == pluginID && x.Action.ID == action.ID) 
                || ToggleEntries.Any(x => x.PluginID == pluginID && x.Toggle.ID == action.ID))
            {
                throw new ArgumentException($"Editor action '{action.ID}' is added already");
            }
            Entries.Add(new PluginEditorEntry(pluginID, log, slot, action, Interlocked.Increment(ref _sequence)));
        }
        
        Changed?.Invoke();
    }
    
    /// <summary>
    /// Throws ArgumentException when the checkbox is not usable or the plugin has an action or a checkbox with this ID already
    /// </summary>
    public static void AddToggle(string pluginID, IPluginLog log, EditorSlot slot, EditorToggleDescriptor toggle)
    {
        if (string.IsNullOrWhiteSpace(toggle.ID))
        {
            throw new ArgumentException("An editor checkbox needs an ID");
        }
        if (string.IsNullOrWhiteSpace(toggle.Text))
        {
            throw new ArgumentException($"Editor checkbox '{toggle.ID}' needs a text");
        }
        if (toggle.GetValue == null)
        {
            throw new ArgumentException($"Editor checkbox '{toggle.ID}' needs a way to tell its state");
        }
        if (toggle.Apply == null)
        {
            throw new ArgumentException($"Editor checkbox '{toggle.ID}' needs an action");
        }
        
        lock (Gate)
        {
            if (Entries.Any(x => x.PluginID == pluginID && x.Action.ID == toggle.ID) 
                || ToggleEntries.Any(x => x.PluginID == pluginID && x.Toggle.ID == toggle.ID))
            {
                throw new ArgumentException($"Editor checkbox '{toggle.ID}' is added already");
            }
            ToggleEntries.Add(new PluginEditorToggleEntry(pluginID, log, slot, toggle, Interlocked.Increment(ref _sequence)));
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
    
    public static void RemoveToggle(string pluginID, string toggleID)
    {
        bool removed;
        lock (Gate)
        {
            removed = ToggleEntries.RemoveAll(x => x.PluginID == pluginID && x.Toggle.ID == toggleID) > 0;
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
            removed |= ToggleEntries.RemoveAll(x => x.PluginID == pluginID) > 0;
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
    /// The checkboxes of the slot: by "Order", then in the order they were added (visibility is not asked)
    /// </summary>
    public static IReadOnlyList<PluginEditorToggleEntry> GetToggleEntries(EditorSlot slot)
    {
        lock (Gate)
        {
            return ToggleEntries
                .Where(x => x.Slot == slot)
                .OrderBy(x => x.Toggle.Order)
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
    /// A failing "IsVisible" hides the checkbox
    /// </summary>
    public static bool IsVisible(PluginEditorToggleEntry entry, EditorContext context)
    {
        try
        {
            return entry.Toggle.IsVisible?.Invoke(context) ?? true;
        }
        catch (Exception ex)
        {
            entry.Log.Error($"Editor checkbox '{entry.Toggle.ID}' failed to tell if it is shown", ex);
            return false;
        }
    }
    
    /// <summary>
    /// A failing "IsEnabled" disables the checkbox
    /// </summary>
    public static bool IsEnabled(PluginEditorToggleEntry entry, EditorContext context)
    {
        try
        {
            return entry.Toggle.IsEnabled?.Invoke(context) ?? true;
        }
        catch (Exception ex)
        {
            entry.Log.Error($"Editor checkbox '{entry.Toggle.ID}' failed to tell if it is enabled", ex);
            return false;
        }
    }
    
    /// <summary>
    /// The state the checkbox starts with. A failing "GetValue" hides the checkbox (null): its state is not known, so no choice can be made
    /// </summary>
    public static bool? GetValue(PluginEditorToggleEntry entry, EditorContext context)
    {
        try
        {
            return entry.Toggle.GetValue(context);
        }
        catch (Exception ex)
        {
            entry.Log.Error($"Editor checkbox '{entry.Toggle.ID}' failed to tell its state", ex);
            return null;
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
    
    /// <summary>
    /// Tells the plugin the state the user chose, on a thread pool thread; never throws, a failure is logged
    /// </summary>
    public static Task ApplyAsync(PluginEditorToggleEntry entry, EditorContext context, bool value)
    {
        return Task.Run(async () =>
        {
            try
            {
                await entry.Toggle.Apply(context, value).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                entry.Log.Error($"Editor checkbox '{entry.Toggle.ID}' failed to apply its state", ex);
            }
        });
    }
}
