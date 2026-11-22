using System;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// Menu of one plugin: what it adds is removed when the plugin is stopped
/// </summary>
internal sealed class PluginMenu : IPluginMenu, IDisposable
{
    private readonly string _pluginID;
    private readonly IPluginLog _log;
    private volatile bool _disposed;
    
    public PluginMenu(string pluginID, IPluginLog log)
    {
        _pluginID = pluginID;
        _log = log;
    }
    
    public void Add(MenuSlot slot, MenuItemDescriptor item)
    {
        // a plugin that did not finish its shutdown in time can still call: nothing of it may appear again
        ThrowIfDisposed();
        PluginMenuService.Add(_pluginID, _log, slot, item);
    }
    
    public void Remove(string id)
    {
        PluginMenuService.Remove(_pluginID, id);
    }
    
    public void Dispose()
    {
        _disposed = true;
        PluginMenuService.RemoveAll(_pluginID);
    }
    
    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
