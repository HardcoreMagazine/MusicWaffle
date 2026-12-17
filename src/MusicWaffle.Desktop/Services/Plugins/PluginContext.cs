using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using MusicWaffle.Desktop.Models.Plugins;
using MusicWaffle.Localization;
using MusicWaffle.Plugins;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// What one plugin gets from the host. Disposed after the plugin is shut down: its handlers, menu items, buttons and windows go
/// </summary>
internal sealed class PluginContext : IPluginContext, IDisposable
{
    public event Action<string>? LanguageChanged;
    
    /// <summary>
    /// The settings of the plugin as the host sees them: the page the Plugins tab shows
    /// </summary>
    public PluginSettingsService HostSettings => _settings;
    public IReadOnlySet<string> Permissions => _permissions.Granted;
    public IPluginEvents Events => _events;
    public IPluginRadio Radio => _radio;
    public IPluginSettings Settings => _settings;
    public IPluginMenu Menu => _menu;
    public IPluginEditor Editor => _editor;
    public IPluginUI UI => _ui;
    public PluginInfo Info { get; }
    public string PluginFolder { get; }
    public string DataFolder { get; }
    public IPluginLog Log { get; }
    public IPluginHTTP HTTP { get; }
    public IPluginLibrary Library { get; }
    public IPluginTracks Tracks { get; }
    public IPluginPlayback Playback { get; }
    public IPluginQueue Queue { get; }
    public string Language { get; private set; }
    
    private readonly PluginPermissions _permissions;
    private readonly PluginEvents _events;
    private readonly PluginRadioService _radio;
    private readonly PluginSettingsService _settings;
    private readonly PluginMenu _menu;
    private readonly PluginEditor _editor;
    private readonly PluginUIService _ui;
    private readonly PluginSerialQueue _languageQueue = new();
    private bool _disposed;
    
    public PluginContext(PluginManifest manifest, string pluginFolder, string dataFolder, PluginHost host)
    {
        Directory.CreateDirectory(dataFolder);
        
        Info = manifest.ToInfo();
        PluginFolder = pluginFolder;
        DataFolder = dataFolder;
        Language = GetLanguage();
        
        _permissions = new PluginPermissions(manifest.Permissions);
        Log = new PluginLog(manifest.ID);
        HTTP = new PluginHTTPService(manifest, _permissions);
        Library = new PluginLibraryService(host.Settings, _permissions);
        Tracks = new PluginTrackService(host.Events, _permissions, Log);
        Playback = new PluginPlaybackService(host, _permissions);
        Queue = new PluginQueueService(host, _permissions);
        
        _events = new PluginEvents(host.Events, _permissions, Log);
        _radio = new PluginRadioService(host, _permissions);
        _settings = new PluginSettingsService(dataFolder, Log);
        _menu = new PluginMenu(manifest.ID, Log);
        _editor = new PluginEditor(manifest.ID, Log);
        _ui = new PluginUIService();
        
        LocalizationManager.Instance.PropertyChanged += OnLocalizationChanged;
    }
    
    public void Dispose()
    {
        _disposed = true;
        LocalizationManager.Instance.PropertyChanged -= OnLocalizationChanged;
        
        _languageQueue.Dispose();
        LanguageChanged = null;
        
        _events.Dispose();
        _radio.Dispose();
        _menu.Dispose();
        _editor.Dispose();
        _ui.Dispose();
        _settings.Dispose();
    }
    
    private static string GetLanguage()
    {
        var culture = LocalizationManager.Instance.CurrentCulture;
        return string.IsNullOrWhiteSpace(culture) ? "en" : culture;
    }
    
    private void OnLocalizationChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!_disposed && e.PropertyName == nameof(LocalizationManager.CurrentCulture))
        {
            var language = GetLanguage();
            Language = language;
            
            _languageQueue.Post(() =>
            {
                var handlers = LanguageChanged;
                if (handlers != null)
                {
                    foreach (var handler in handlers.GetInvocationList())
                    {
                        try
                        {
                            ((Action<string>)handler)(language);
                        }
                        catch (Exception ex)
                        {
                            Log.Error("A handler of LanguageChanged failed", ex);
                        }
                    }
                }
            }, ex => Log.Error("LanguageChanged failed", ex));
        }
    }
}
