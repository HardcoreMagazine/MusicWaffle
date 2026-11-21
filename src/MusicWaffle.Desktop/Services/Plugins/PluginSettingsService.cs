using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// Settings of one plugin: the values ("settings.json" in the data folder) and the declared page.
/// A change is saved a moment later (changes that come together are written once) and when the plugin is stopped
/// </summary>
internal sealed class PluginSettingsService : IPluginSettings, IDisposable
{
    /// <summary>
    /// For the plugin: raised on a thread pool thread, in order
    /// </summary>
    public event Action<string>? Changed;
    
    /// <summary>
    /// For the host (the settings page): raised on the thread that made the change
    /// </summary>
    public event Action<string>? ValueChanged;
    
    /// <summary>
    /// For the host (the Plugins tab): raised on the thread of the plugin that declared the page
    /// </summary>
    public event Action? PageChanged;
    
    /// <summary>
    /// Null when the plugin has no page
    /// </summary>
    public SettingsPage? Page { get; private set; }
    
    private const string FileName = "settings.json";
    private static readonly TimeSpan SaveDelay = TimeSpan.FromMilliseconds(500);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };
    private readonly string _path;
    private readonly IPluginLog _log;
    private readonly object _gate = new();
    private readonly object _fileGate = new();
    private readonly PluginSerialQueue _queue = new();
    private readonly Dictionary<string, JsonElement> _values;
    private bool _saveScheduled;
    private bool _dirty; // changed since the last write
    private bool _disposed;
    
    public PluginSettingsService(string dataFolder, IPluginLog log)
    {
        _path = Path.Combine(dataFolder, FileName);
        _log = log;
        _values = Load();
    }
    
    public T Get<T>(string key, T defaultValue)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        
        JsonElement element;
        lock (_gate)
        {
            if (!_values.TryGetValue(key, out element))
            {
                return defaultValue;
            }
        }
        
        try
        {
            return element.Deserialize<T>() ?? defaultValue;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or InvalidOperationException)
        {
            // the value was stored as something else (the plugin changed its mind): the default
            return defaultValue;
        }
    }
    
    public void Set<T>(string key, T value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        
        var element = JsonSerializer.SerializeToElement(value);
        bool changed;
        lock (_gate)
        {
            // the same value again changes nothing
            changed = !_disposed && !(_values.TryGetValue(key, out var old) && old.GetRawText() == element.GetRawText());
            if (changed)
            {
                _values[key] = element;
            }
        }
        
        if (changed)
        {
            OnChanged(key);
        }
    }
    
    public void Remove(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        
        bool removed;
        lock (_gate)
        {
            removed = !_disposed && _values.Remove(key);
        }
        
        if (removed)
        {
            OnChanged(key);
        }
    }
    
    /// <summary>
    /// Throws ArgumentException when a key is empty or used twice, or a choice list is empty
    /// </summary>
    public void SetPage(SettingsPage? page)
    {
        if (page != null)
        {
            Validate(page);
        }
        
        Page = page;
        PageChanged?.Invoke();
    }
    
    /// <summary>
    /// Runs the action of a button on the thread pool; a failure is logged
    /// </summary>
    public async Task RunButtonAsync(ButtonSetting button)
    {
        try
        {
            await Task.Run(button.Execute).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _log.Error($"The button '{button.Label}' failed", ex);
        }
    }
    
    /// <summary>
    /// Writes what is not written yet, and stops the changes: the plugin is gone
    /// </summary>
    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
        }
        
        _queue.Dispose();
        Changed = null;
        
        Save();
    }
    
    private static void Validate(SettingsPage page)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in page.Items)
        {
            if (string.IsNullOrWhiteSpace(item.Label))
            {
                throw new ArgumentException("Every item of the settings page needs a label");
            }
            
            switch (item)
            {
                case ValueSetting value:
                    if (string.IsNullOrWhiteSpace(value.Key) || !keys.Add(value.Key))
                    {
                        throw new ArgumentException($"The key '{value.Key}' of the settings page is empty or used twice");
                    }
                    if (value is ChoiceSetting { Choices.Count: 0 })
                    {
                        throw new ArgumentException($"The setting '{value.Key}' has no choices");
                    }
                    break;
                case ButtonSetting { Execute: null }:
                    throw new ArgumentException($"The button '{item.Label}' has no action");
            }
        }
    }
    
    private void OnChanged(string key)
    {
        ValueChanged?.Invoke(key);
        _queue.Post(() => RaiseChanged(key), ex => _log.Error("Settings failed", ex));
        ScheduleSave();
    }
    
    private void RaiseChanged(string key)
    {
        var handlers = Changed;
        if (handlers != null)
        {
            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<string>)handler)(key);
                }
                catch (Exception ex)
                {
                    _log.Error("A handler of Changed failed", ex);
                }
            }
        }
    }
    
    private void ScheduleSave()
    {
        bool schedule;
        lock (_gate)
        {
            _dirty = true;
            schedule = !_saveScheduled;
            _saveScheduled = true;
        }
        
        if (schedule)
        {
            _ = Task.Run(async () =>
            {
                await Task.Delay(SaveDelay).ConfigureAwait(false);
                Save();
            });
        }
    }
    
    private void Save()
    {
        string? json = null;
        lock (_gate)
        {
            _saveScheduled = false;
            
            // a plugin that never stored anything leaves no file
            if (_dirty)
            {
                _dirty = false;
                json = JsonSerializer.Serialize(_values, JsonOptions);
            }
        }
        
        if (json != null)
        {
            lock (_fileGate)
            {
                try
                {
                    var temporary = _path + ".tmp";
                    File.WriteAllText(temporary, json);
                    File.Move(temporary, _path, true);
                }
                catch (Exception ex)
                {
                    _log.Error("Failed to save the settings", ex);
                }
            }
        }
    }
    
    private Dictionary<string, JsonElement> Load()
    {
        try
        {
            if (File.Exists(_path))
            {
                var values = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(File.ReadAllText(_path));
                if (values != null)
                {
                    return new Dictionary<string, JsonElement>(values, StringComparer.Ordinal);
                }
            }
        }
        catch (Exception ex)
        {
            // a broken file: the plugin starts with its defaults, the next save replaces it
            _log.Error("Failed to read the settings", ex);
        }
        return new Dictionary<string, JsonElement>(StringComparer.Ordinal);
    }
}
