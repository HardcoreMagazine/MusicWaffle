using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Services.App;
using MusicWaffle.Desktop.ViewModels.Main.Body;
using MusicWaffle.Plugins;
using PlayerService = MusicWaffle.Desktop.Services.Playback.PlayerService;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// Finds the plugins, starts the enabled ones, stops them. A broken plugin is marked Faulted and never takes the application down
/// (except for an unhandled exception on its own threads: that one is beyond the host's reach). A plugin that was enabled and is
/// gone from the disk, or that fails to start while the application starts, is disabled (and the choice is saved): it runs again
/// only after the user switches it on
/// </summary>
internal sealed class PluginManager
{
    /// <summary>
    /// Every subfolder with plugin.json is a plugin
    /// </summary>
    public static string PluginsFolder { get; } = 
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MusicWaffle", "Plugins");
    
    /// <summary>
    /// The version of the application, the same one the "About" window shows. A plugin compares its "minAppVersion" with it.
    /// ("MusicWaffle.Desktop.App" in full: here "App" is the namespace "MusicWaffle.Desktop.Services.App")
    /// </summary>
    public static Version AppVersion { get; } = typeof(MusicWaffle.Desktop.App).Assembly.GetName().Version!;
    
    /// <summary>
    /// Plugins found by "StartAsync": the list never changes after that, the plugins themselves do
    /// </summary>
    public IReadOnlyList<PluginHandle> Plugins => _plugins;
    
    private static readonly string DataFolder = 
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MusicWaffle", "PluginData");
    private static readonly TimeSpan InitializeTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(5);
    private readonly SettingsService _settingsService;
    private readonly SemaphoreSlim _gate = new(1, 1); // one operation at a time: start, stop, enable, disable
    private List<PluginHandle> _plugins = [];
    private PluginHost? _host;
    private bool _started;
    private volatile bool _stopping;
    
    public PluginManager(SettingsService settingsService)
    {
        _settingsService = settingsService;
    }
    
    /// <summary>
    /// Gives the plugins the parts of the application they work with. Call it once, as soon as the player and the queue exist,
    /// and before "StartAsync"
    /// </summary>
    public void Attach(PlayerService player, QueueViewModel queue)
    {
        _host ??= new PluginHost(player, queue, _settingsService);
    }
    
    /// <summary>
    /// Finds the plugins (once, changes on disk need a restart) and starts the enabled ones. An enabled plugin that is not on the
    /// disk any more, and one that fails to start, is disabled and saved as disabled
    /// </summary>
    public async Task StartAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (!_started)
            {
                if (_host != null)
                {
                    _started = true;
                    
                    // a scan that failed half way knows nothing about what is missing: nothing is forgotten then
                    var changed = Scan() && DisableMissingPlugins();
                    
                    foreach (var plugin in _plugins)
                    {
                        if (!_stopping)
                        {
                            if (plugin.IsEnabled && plugin.Status == PluginStatus.Disabled)
                            {
                                await StartPluginAsync(plugin).ConfigureAwait(false);
                                if (plugin.Status == PluginStatus.Faulted)
                                {
                                    DisableFailedPlugin(plugin);
                                    changed = true;
                                }
                            }
                        }
                        else
                        {
                            break;
                        }
                    }
                    
                    if (changed)
                    {
                        SaveSettings();
                    }
                }
                else
                {
                    Log.Write(LogType.ERROR, "Plugins are not started: PluginManager.Attach was not called");
                }
            }
        }
        finally
        {
            _gate.Release();
        }
    }
    
    /// <summary>
    /// Stops every running plugin. The "enabled" flags stay as they are: the next start runs the same plugins
    /// </summary>
    public async Task StopAsync()
    {
        _stopping = true; // a start in progress does not begin the next plugin
        
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            foreach (var plugin in _plugins.AsEnumerable().Reverse())
            {
                if (plugin.Status == PluginStatus.Running)
                {
                    await StopPluginAsync(plugin).ConfigureAwait(false);
                }
            }
        }
        finally
        {
            _gate.Release();
        }
    }
    
    /// <summary>
    /// Enables (starts) or disables (stops) the plugin and saves the choice
    /// </summary>
    public async Task SetEnabledAsync(string id, bool enabled)
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            var plugin = _plugins.FirstOrDefault(x => x.Manifest.ID == id);
            if (plugin != null && plugin.Status != PluginStatus.Incompatible && !_stopping)
            {
                var enabledIDs = _settingsService.Live.Plugins.Enabled;
                if (enabled)
                {
                    if (!enabledIDs.Contains(id))
                    {
                        enabledIDs.Add(id);
                    }
                    
                    plugin.IsEnabled = true;
                    
                    if (plugin.Status != PluginStatus.Running)
                    {
                        await StartPluginAsync(plugin).ConfigureAwait(false);
                    }
                }
                else
                {
                    enabledIDs.Remove(id);
                    plugin.IsEnabled = false;
                    
                    if (plugin.Status is PluginStatus.Running or PluginStatus.Faulted)
                    {
                        await StopPluginAsync(plugin).ConfigureAwait(false);
                    }
                }
                
                _settingsService.Save();
            }
        }
        finally
        {
            _gate.Release();
        }
    }
    
    /// <summary>
    /// False when the scan failed before it was done
    /// </summary>
    private bool Scan()
    {
        var found = new List<PluginHandle>();
        var completed = false;
        try
        {
            Directory.CreateDirectory(PluginsFolder);
            
            var enabledIDs = _settingsService.Live.Plugins.Enabled;
            foreach (var folder in Directory.EnumerateDirectories(PluginsFolder).Order(StringComparer.OrdinalIgnoreCase))
            {
                var manifestPath = Path.Combine(folder, PluginManifest.FileName);
                if (!File.Exists(manifestPath))
                {
                    continue;
                }
                
                PluginManifest manifest;
                try
                {
                    manifest = PluginManifest.Read(manifestPath);
                }
                catch (Exception ex)
                {
                    Log.Write(LogType.ERROR, $"Plugin skipped, bad '{manifestPath}': {ex.Message}");
                    continue;
                }
                
                if (found.Any(x => x.Manifest.ID == manifest.ID))
                {
                    Log.Write(LogType.ERROR, $"Plugin skipped, ID '{manifest.ID}' is already taken: '{folder}'");
                    continue;
                }
                
                var plugin = new PluginHandle
                {
                    Manifest = manifest, 
                    Folder = folder, 
                    IsEnabled = enabledIDs.Contains(manifest.ID)
                };
                
                var incompatibility = FindIncompatibility(manifest);
                if (incompatibility != null)
                {
                    plugin.Status = PluginStatus.Incompatible;
                    plugin.StatusReason = incompatibility;
                }
                
                found.Add(plugin);
            }
            
            completed = true;
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"Plugin scan failed: {ex}");
        }
        
        _plugins = found;
        return completed;
    }
    
    /// <summary>
    /// Takes the plugins that are saved as enabled and were not found by the scan (the folder is gone, or its "plugin.json" can not
    /// be read) out of the enabled list. True when the list changed
    /// </summary>
    private bool DisableMissingPlugins()
    {
        var enabledIDs = _settingsService.Live.Plugins.Enabled;
        var missing = enabledIDs.Where(id => _plugins.All(x => x.Manifest.ID != id)).Distinct().ToList();
        foreach (var id in missing)
        {
            enabledIDs.RemoveAll(x => x == id);
        }
        
        return missing.Count > 0;
    }
    
    /// <summary>
    /// The plugin failed to start while the application was starting: it is not tried again on every start, the user switches it on
    /// again. It stays Faulted so the "Plugins" tab says why
    /// </summary>
    private void DisableFailedPlugin(PluginHandle plugin)
    {
        plugin.IsEnabled = false;
        _settingsService.Live.Plugins.Enabled.RemoveAll(x => x == plugin.Manifest.ID);
        
        // the row of the tab has to see the cleared flag
        SetStatus(plugin, plugin.Status, plugin.StatusReason);
    }
    
    private void SaveSettings()
    {
        try
        {
            _settingsService.Save();
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"Plugin choices were not saved: {ex.Message}");
        }
    }
    
    /// <summary>
    /// The reason the application cannot run the plugin, null when it can
    /// </summary>
    private static string? FindIncompatibility(PluginManifest manifest)
    {
        string? reason = null;
        var minVersion = manifest.GetMinAppVersion();
        var unknownPermission = manifest.FindUnknownPermission();
        
        // the API version is the major version of the application: a plugin of another one was built for other windows and menus
        if (manifest.APIVersion != PluginAPI.Version)
        {
            reason = $"Plugin API {manifest.APIVersion}, but the application supports {PluginAPI.Version}";
        }
        else
        {
            if (minVersion != null && AppVersion < minVersion)
            {
                reason = $"Needs application {manifest.MinAppVersion} or newer";
            }
            else
            {
                if (unknownPermission != null)
                {
                    reason = $"Needs a newer application (permission '{unknownPermission}')";
                }
                else
                {
                    if (!manifest.SupportsCurrentPlatform())
                    {
                        reason = $"Not built for {PluginPlatform.RID}";
                    }
                }
            }
        }
        
        return reason;
    }
    
    private async Task StartPluginAsync(PluginHandle plugin)
    {
        var id = plugin.Manifest.ID;
        try
        {
            var entryPath = Path.Combine(plugin.Folder, plugin.Manifest.Entry);
            if (!File.Exists(entryPath))
            {
                throw new FileNotFoundException($"Entry assembly '{plugin.Manifest.Entry}' is not in the plugin folder");
            }
            
            plugin.LoadContext = new PluginLoadContext(id, entryPath, plugin.Folder);
            var instance = CreateInstance(plugin.LoadContext.LoadFromAssemblyPath(entryPath));
            plugin.Instance = instance;
            
            var context = new PluginContext(plugin.Manifest, plugin.Folder, Path.Combine(DataFolder, id), _host!);
            plugin.Context = context;
            await RunAsync(token => instance.InitializeAsync(context, token), InitializeTimeout).ConfigureAwait(false);
            
            SetStatus(plugin, PluginStatus.Running);
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"Plugin '{id}' failed to start: {ex}");
            
            await ReleaseAsync(plugin).ConfigureAwait(false);
            SetStatus(plugin, PluginStatus.Faulted, ex.Message.Trim());
        }
    }
    
    private async Task StopPluginAsync(PluginHandle plugin)
    {
        await ReleaseAsync(plugin).ConfigureAwait(false);
        
        SetStatus(plugin, PluginStatus.Disabled);
    }
    
    private static void SetStatus(PluginHandle plugin, PluginStatus status, string? reason = null)
    {
        plugin.Status = status;
        plugin.StatusReason = reason;
        
        // sent from a background thread: the receivers move to the UI thread themselves
        WeakReferenceMessenger.Default.Send(new Messages.PluginStatusChanged(plugin));
    }
    
    /// <summary>
    /// Shutdown, then unload. Never throws
    /// </summary>
    private async Task ReleaseAsync(PluginHandle plugin)
    {
        var instance = plugin.Instance;
        var loadContext = plugin.LoadContext;
        var context = plugin.Context;
        plugin.Instance = null;
        plugin.LoadContext = null;
        plugin.Context = null;
        
        if (instance != null)
        {
            try
            {
                await RunAsync(_ => instance.ShutdownAsync(), ShutdownTimeout).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Log.Write(LogType.ERROR, $"Plugin '{plugin.Manifest.ID}' failed to shut down: {ex}");
            }
            instance = null; // the unload waits for the last reference
        }
        
        // whatever the plugin registered goes with it: handlers, menu items, editor buttons, windows
        try
        {
            context?.Dispose();
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"Plugin '{plugin.Manifest.ID}' failed to release its context: {ex}");
        }
        
        try
        {
            loadContext?.Unload();
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"Plugin '{plugin.Manifest.ID}' failed to unload: {ex.Message}");
        }
    }
    
    /// <summary>
    /// Runs the plugin code on the thread pool: a plugin that blocks, loops or throws at once cannot hold the host
    /// </summary>
    private static async Task RunAsync(Func<CancellationToken, Task> action, TimeSpan timeout)
    {
        var cancellation = new CancellationTokenSource(); // not disposed: a plugin may still hold the token after a timeout
        var task = Task.Run(() => action(cancellation.Token));
        try
        {
            await task.WaitAsync(timeout).ConfigureAwait(false);
        }
        catch (TimeoutException) when (!task.IsCompleted)
        {
            cancellation.Cancel();
            _ = task.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted); // late failure: observed, not thrown
            throw new TimeoutException($"No answer in {timeout.TotalSeconds:0} seconds");
        }
    }
    
    private static IPlugin CreateInstance(Assembly assembly)
    {
        Type[] types;
        try
        {
            types = assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            // some of the types need an assembly we do not have: the rest is still usable
            types = ex.Types.Where(x => x != null).ToArray()!;
        }
        
        var candidates = types.Where(x => x.IsClass && x.IsPublic && !x.IsAbstract && typeof(IPlugin).IsAssignableFrom(x)).ToList();
        if (candidates.Count != 1)
        {
            throw new InvalidOperationException(candidates.Count == 0
                ? "The entry assembly has no public class that implements IPlugin"
                : $"The entry assembly has {candidates.Count} classes that implement IPlugin, there must be one");
        }
        
        try
        {
            return (IPlugin)Activator.CreateInstance(candidates[0])!;
        }
        catch (TargetInvocationException ex) when (ex.InnerException != null)
        {
            throw new InvalidOperationException($"The constructor failed: {ex.InnerException.Message}", ex.InnerException);
        }
    }
}
