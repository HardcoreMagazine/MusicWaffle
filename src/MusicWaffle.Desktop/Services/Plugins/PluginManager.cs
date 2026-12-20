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
using MusicWaffle.Desktop.Models.Plugins;
using MusicWaffle.Desktop.Services.App;
using MusicWaffle.Desktop.ViewModels.Main.Body;
using MusicWaffle.Plugins;
using PlayerService = MusicWaffle.Desktop.Services.Playback.PlayerService;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// Finds the plugins, starts the enabled ones, stops them. A broken plugin is marked Faulted and never takes the application down
/// (except for an unhandled exception on its own threads: that one is beyond the host's reach)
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
    
    private bool IsStopping
    {
        get
        {
            lock (_stoppingLock)
            {
                return _stopping;
            }
        }
    }
    
    private static readonly string DataFolder = 
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MusicWaffle", "PluginData");
    private static readonly TimeSpan InitializeTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(5);
    private readonly SettingsService _settingsService;
    private readonly SemaphoreSlim _gate = new(1, 1); // one operation at a time: start, stop, enable, disable
    private readonly object _stoppingLock = new();
    private List<PluginHandle> _plugins = [];
    private PluginHost? _host;
    private bool _started;
    private bool _stopping;
    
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
    /// Finds the plugins (once, changes on disk need a restart) and starts the enabled ones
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
                    var switchedOff = Scan();
                    
                    foreach (var plugin in _plugins)
                    {
                        if (!IsStopping)
                        {
                            if (plugin.IsEnabled && plugin.Status == PluginStatus.Disabled)
                            {
                                if (!await StartPluginAsync(plugin).ConfigureAwait(false))
                                {
                                    switchedOff = true;
                                }
                            }
                        }
                        else
                        {
                            break;
                        }
                    }
                    
                    if (switchedOff)
                    {
                        // the flags that were taken away must not come back with the next start
                        _settingsService.Save();
                    }
                }
                else
                {
                    Log.Write(LogType.ERROR, "[PluginManager] Plugins are not started: PluginManager.Attach was not called");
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
        // a start in progress does not begin the next plugin
        lock (_stoppingLock)
        {
            _stopping = true;
        }
        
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
            if (plugin != null && plugin.Status != PluginStatus.Incompatible && !IsStopping)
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
    
    /// <returns>True when a plugin was switched off: the settings are to be saved</returns>
    private bool Scan()
    {
        var found = new List<PluginHandle>();
        var switchedOff = false;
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
                    Log.Write(LogType.ERROR, $"[PluginManager] Plugin skipped, bad '{manifestPath}': {ex.Message}");
                    continue;
                }
                
                if (found.Any(x => x.Manifest.ID == manifest.ID))
                {
                    Log.Write(LogType.ERROR, $"[PluginManager] Plugin skipped, ID '{manifest.ID}' is already taken: '{folder}'");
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
                    
                    // it never starts: a tick on it would only mislead (its checkbox is locked, the tick could not be taken away)
                    switchedOff |= SwitchOff(plugin, incompatibility);
                }
                
                found.Add(plugin);
            }
            
            // an ID that no plugin has any more (the folder is deleted or renamed, its plugin.json is not usable) would stay in the
            // settings for good. Not reached when the scan fails half way: a plugin that was not seen is not a plugin that is gone
            var missing = enabledIDs.Where(id => found.All(x => x.Manifest.ID != id)).Distinct().ToList();
            foreach (var id in missing)
            {
                enabledIDs.RemoveAll(x => x == id);
                Log.Write(LogType.INFO, $"[PluginManager] Plugin '{id}' is not found, switched off");
            }
            
            switchedOff |= missing.Count > 0;
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[PluginManager] Plugin scan failed: {ex}");
        }
        
        _plugins = found;
        Log.Write(LogType.INFO, $"[PluginManager] Plugins found: {found.Count}");
        return switchedOff;
    }
    
    /// <summary>
    /// The reason the application cannot run the plugin, null when it can
    /// </summary>
    private static string? FindIncompatibility(PluginManifest manifest)
    {
        string? reason = null;
        var minVersion = manifest.GetMinAppVersion();
        var unknownPermission = manifest.FindUnknownPermission();
        
        // a plugin of another API version was built for other windows and menus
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
    
    /// <summary>
    /// Starts the plugin. One that fails is switched off: it is not tried again with every start of the application
    /// </summary>
    /// <returns>False when the plugin failed to start; the settings are to be saved then</returns>
    private async Task<bool> StartPluginAsync(PluginHandle plugin)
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
            Log.Write(LogType.INFO, $"[PluginManager] Plugin started: {id} {plugin.Manifest.Version}");
            return true;
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[PluginManager] Plugin '{id}' failed to start: {ex}");
            
            await ReleaseAsync(plugin).ConfigureAwait(false);
            
            // before the status is announced: the row reads both when it refreshes
            var reason = ex.Message.Trim();
            SwitchOff(plugin, reason);
            SetStatus(plugin, PluginStatus.Faulted, reason);
            return false;
        }
    }
    
    private async Task StopPluginAsync(PluginHandle plugin)
    {
        await ReleaseAsync(plugin).ConfigureAwait(false);
        
        SetStatus(plugin, PluginStatus.Disabled);
        Log.Write(LogType.INFO, $"[PluginManager] Plugin stopped: {plugin.Manifest.ID}");
    }
    
    /// <summary>
    /// Takes the plugin out of the enabled ones (the caller saves the settings)
    /// </summary>
    /// <returns>True when it was enabled</returns>
    private bool SwitchOff(PluginHandle plugin, string reason)
    {
        var id = plugin.Manifest.ID;
        var listed = _settingsService.Live.Plugins.Enabled.RemoveAll(x => x == id) > 0;
        var wasEnabled = plugin.IsEnabled || listed;
        plugin.IsEnabled = false;
        
        if (wasEnabled)
        {
            Log.Write(LogType.INFO, $"[PluginManager] Plugin '{id}' is switched off: {reason}");
        }
        return wasEnabled;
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
                Log.Write(LogType.ERROR, $"[PluginManager] Plugin '{plugin.Manifest.ID}' failed to shut down: {ex}");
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
            Log.Write(LogType.ERROR, $"[PluginManager] Plugin '{plugin.Manifest.ID}' failed to release its context: {ex}");
        }
        
        try
        {
            loadContext?.Unload();
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[PluginManager] Plugin '{plugin.Manifest.ID}' failed to unload: {ex.Message}");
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
            // some of the types need an assembly that is not available, but the rest are still usable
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
