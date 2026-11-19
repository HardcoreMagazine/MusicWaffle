using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// Puts the items of the plugins into the menus of the application. Call it when a menu is about to open:
/// the items are asked for again every time (visibility, text, enabled)
/// </summary>
internal static class PluginMenuExtensions
{
    /// <summary>
    /// A context menu: the items of the slot go to the end, after a separator. Nothing is added when no plugin has an item
    /// for this context
    /// </summary>
    /// <returns>The number of items added</returns>
    public static int ShowPluginItems(this ContextMenu menu, MenuSlot slot, MenuContext context)
    {
        return Fill(menu, slot, context, true);
    }
    
    /// <summary>
    /// A submenu that belongs to the application (the "Auto-tag" submenu, the "Tools" - "Plugins" submenu of the window): the items of the slot
    /// replace the ones of the previous call. The caller hides the submenu when the result is 0
    /// </summary>
    /// <returns>The number of items added</returns>
    public static int ShowPluginItems(this MenuItem submenu, MenuSlot slot, MenuContext context)
    {
        return Fill(submenu, slot, context, false);
    }
    
    /// <summary>
    /// Removes what the previous call added (a menu that must not show plugin items for the current state)
    /// </summary>
    public static void ClearPluginItems(this ContextMenu menu)
    {
        foreach (var old in menu.Items.OfType<Control>().Where(x => x.Tag is PluginMark).ToList())
        {
            menu.Items.Remove(old);
        }
    }
    
    private static int Fill(ItemsControl target, MenuSlot slot, MenuContext context, bool withSeparator)
    {
        foreach (var old in target.Items.OfType<Control>().Where(x => x.Tag is PluginMark).ToList())
        {
            target.Items.Remove(old);
        }
        
        var created = new List<MenuItem>();
        foreach (var entry in PluginMenuService.GetVisible(slot, context))
        {
            var item = CreateItem(entry.Log, entry.Item, context);
            
            if (entry.Item.Children is { Count: > 0 })
            {
                foreach (var child in PluginMenuService.GetVisibleChildren(entry, context))
                {
                    item.Items.Add(CreateItem(entry.Log, child, context));
                }
                
                // a submenu with nothing to show is not shown
                if (item.Items.Count == 0)
                {
                    continue;
                }
            }
            
            created.Add(item);
        }
        
        if (created.Count > 0)
        {
            if (withSeparator)
            {
                target.Items.Add(new Separator { Tag = PluginMark.Instance });
            }
            foreach (var item in created)
            {
                target.Items.Add(item);
            }
        }
        
        return created.Count;
    }
    
    private static MenuItem CreateItem(IPluginLog log, MenuItemDescriptor descriptor, MenuContext context)
    {
        var item = new MenuItem
        {
            Header = PluginMenuService.GetText(log, descriptor, context),
            IsEnabled = PluginMenuService.IsEnabled(log, descriptor, context),
            Tag = PluginMark.Instance
        };
        
        if (descriptor.Execute != null)
        {
            item.Click += (_, _) => PluginMenuService.Run(log, descriptor, context);
        }
        return item;
    }
}
