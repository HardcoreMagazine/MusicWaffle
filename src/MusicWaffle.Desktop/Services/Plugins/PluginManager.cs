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
using MusicWaffle.Plugins;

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
    private bool _started;
    private volatile bool _stopping;
    
    public PluginManager(SettingsService settingsService)
    {
        _settingsService = settingsService;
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
                _started = true;
                Scan();
                
                foreach (var plugin in _plugins)
                {
                    if (_stopping)
                    {
                        break;
                    }

                    if (plugin.IsEnabled && plugin.Status == PluginStatus.Disabled)
                    {
                        await StartPluginAsync(plugin).ConfigureAwait(false);
                    }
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
    
    private void Scan()
    {
        var found = new List<PluginHandle>();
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
                
                if (manifest.APIVersion != PluginAPI.Version)
                {
                    plugin.Status = PluginStatus.Incompatible;
                    plugin.StatusReason = $"Plugin API {manifest.APIVersion}, but the application supports {PluginAPI.Version}";
                }
                else
                {
                    if (!manifest.SupportsCurrentPlatform())
                    {
                        plugin.Status = PluginStatus.Incompatible;
                        plugin.StatusReason = $"Not built for {PluginPlatform.RID}";
                    }
                }
                
                found.Add(plugin);
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"Plugin scan failed: {ex}");
        }
        
        _plugins = found;
        Log.Write(LogType.INFO, $"Plugins found: {found.Count}");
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
            
            var context = new PluginContext(plugin.Manifest, Path.Combine(DataFolder, id));
            await RunAsync(token => instance.InitializeAsync(context, token), InitializeTimeout).ConfigureAwait(false);
            
            SetStatus(plugin, PluginStatus.Running);
            Log.Write(LogType.INFO, $"Plugin started: {id} {plugin.Manifest.Version}");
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
        Log.Write(LogType.INFO, $"Plugin stopped: {plugin.Manifest.ID}");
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
        plugin.Instance = null;
        plugin.LoadContext = null;
        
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
