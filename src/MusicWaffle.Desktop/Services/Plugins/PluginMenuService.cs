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
/// Menu items of all plugins. The views ask for the items of their menu every time it opens (see "PluginMenuExtensions")
/// </summary>
internal static class PluginMenuService
{
    /// <summary>
    /// Raised (on any thread) when an item was added or removed: a menu that is always on screen (the "Tools" - "Plugins" submenu of the window)
    /// shows or hides itself
    /// </summary>
    public static event Action? Changed;
    
    private static readonly object Gate = new();
    private static readonly List<PluginMenuEntry> Entries = [];
    private static long _sequence;
    
    /// <summary>
    /// Throws ArgumentException when the item is not usable or the plugin has an item with this ID already
    /// </summary>
    public static void Add(string pluginID, IPluginLog log, MenuSlot slot, MenuItemDescriptor item)
    {
        Validate(item, false);
        
        lock (Gate)
        {
            if (Entries.Any(x => x.PluginID == pluginID && x.Item.ID == item.ID))
            {
                throw new ArgumentException($"Menu item '{item.ID}' is added already");
            }
            Entries.Add(new PluginMenuEntry(pluginID, log, slot, item, Interlocked.Increment(ref _sequence)));
        }
        
        Changed?.Invoke();
    }
    
    public static void Remove(string pluginID, string itemID)
    {
        bool removed;
        lock (Gate)
        {
            removed = Entries.RemoveAll(x => x.PluginID == pluginID && x.Item.ID == itemID) > 0;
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
    /// Whether some plugin has an item in the slot (the visibility of the items is not asked)
    /// </summary>
    public static bool HasItems(MenuSlot slot)
    {
        lock (Gate)
        {
            return Entries.Any(x => x.Slot == slot);
        }
    }
    
    /// <summary>
    /// The items of the slot that want to be shown for this context: by "Order", then in the order they were added
    /// </summary>
    public static IReadOnlyList<PluginMenuEntry> GetVisible(MenuSlot slot, MenuContext context)
    {
        List<PluginMenuEntry> candidates;
        lock (Gate)
        {
            candidates = Entries
                .Where(x => x.Slot == slot)
                .OrderBy(x => x.Item.Order)
                .ThenBy(x => x.Sequence)
                .ToList();
        }
        
        return candidates.Where(x => IsShown(x.Log, x.Item, context)).ToList();
    }
    
    /// <summary>
    /// The children of an item that want to be shown: in the order of the list
    /// </summary>
    public static IReadOnlyList<MenuItemDescriptor> GetVisibleChildren(PluginMenuEntry entry, MenuContext context)
    {
        return entry.Item.Children?.Where(x => IsShown(entry.Log, x, context)).ToList() ?? [];
    }
    
    /// <summary>
    /// The text of the item for this context ("GetText" wins over "Text"); a failing "GetText" gives the plain text
    /// </summary>
    public static string GetText(IPluginLog log, MenuItemDescriptor item, MenuContext context)
    {
        if (item.GetText != null)
        {
            try
            {
                var text = item.GetText(context);
                if (!string.IsNullOrWhiteSpace(text))
                {
                    return text;
                }
            }
            catch (Exception ex)
            {
                log.Error($"Menu item '{item.ID}' failed to give its text", ex);
            }
        }
        return item.Text;
    }
    
    public static bool IsEnabled(IPluginLog log, MenuItemDescriptor item, MenuContext context)
    {
        try
        {
            return item.IsEnabled?.Invoke(context) ?? true;
        }
        catch (Exception ex)
        {
            log.Error($"Menu item '{item.ID}' failed to tell if it is enabled", ex);
            return false;
        }
    }
    
    /// <summary>
    /// Runs the action of the item on a thread pool thread; a failure is logged
    /// </summary>
    public static void Run(IPluginLog log, MenuItemDescriptor item, MenuContext context)
    {
        var execute = item.Execute;
        if (execute != null)
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    await execute(context).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    log.Error($"Menu item '{item.ID}' failed", ex);
                }
            });
        }
    }
    
    private static bool IsShown(IPluginLog log, MenuItemDescriptor item, MenuContext context)
    {
        // a menu opened on a selection of several items: only the items that say they can work with them
        if (context.Items.Count > 1 && !item.AllowMultiple)
        {
            return false;
        }
        
        try
        {
            return item.IsVisible?.Invoke(context) ?? true;
        }
        catch (Exception ex)
        {
            log.Error($"Menu item '{item.ID}' failed to tell if it is shown", ex);
            return false;
        }
    }
    
    private static void Validate(MenuItemDescriptor item, bool isChild)
    {
        if (string.IsNullOrWhiteSpace(item.ID))
        {
            throw new ArgumentException("A menu item needs an ID");
        }
        if (string.IsNullOrWhiteSpace(item.Text))
        {
            throw new ArgumentException($"Menu item '{item.ID}' needs a text");
        }
        
        var hasChildren = item.Children is { Count: > 0 };
        if (isChild && item.Children != null)
        {
            throw new ArgumentException($"Menu item '{item.ID}' is a child: it cannot have children of its own");
        }
        if (item.Execute == null && !hasChildren)
        {
            throw new ArgumentException($"Menu item '{item.ID}' needs an action or children");
        }
        
        if (item.Children != null)
        {
            foreach (var child in item.Children)
            {
                Validate(child, true);
            }
        }
    }
}
