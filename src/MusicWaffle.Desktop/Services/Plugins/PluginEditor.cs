using System;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// Editor buttons and checkboxes of one plugin: what it adds is removed when the plugin is stopped
/// </summary>
internal sealed class PluginEditor : IPluginEditor, IDisposable
{
    private readonly string _pluginID;
    private readonly IPluginLog _log;
    private readonly object _gate = new();
    private bool _disposed;
    
    public PluginEditor(string pluginID, IPluginLog log)
    {
        _pluginID = pluginID;
        _log = log;
    }
    
    public void AddAction(EditorSlot slot, EditorActionDescriptor action)
    {
        // a plugin that did not finish its shutdown in time can still call: nothing of it may appear again
        ThrowIfDisposed();
        PluginEditorService.Add(_pluginID, _log, slot, action);
    }
    
    public void RemoveAction(string id)
    {
        PluginEditorService.Remove(_pluginID, id);
    }
    
    public void AddToggle(EditorSlot slot, EditorToggleDescriptor toggle)
    {
        // the same as for an action: nothing of a stopped plugin may appear again
        ThrowIfDisposed();
        PluginEditorService.AddToggle(_pluginID, _log, slot, toggle);
    }
    
    public void RemoveToggle(string id)
    {
        PluginEditorService.RemoveToggle(_pluginID, id);
    }
    
    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
        }
        
        PluginEditorService.RemoveAll(_pluginID);
    }
    
    private void ThrowIfDisposed()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
        }
    }
}
