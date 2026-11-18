using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// Loads one plugin with its own dependencies. Can be unloaded: after "Unload" and once nothing references the plugin
/// the assemblies are released
/// </summary>
internal sealed class PluginLoadContext : AssemblyLoadContext
{
    private readonly AssemblyDependencyResolver _resolver;
    private readonly string _folder;
    
    public PluginLoadContext(string name, string entryPath, string folder) : base(name, isCollectible: true)
    {
        _resolver = new AssemblyDependencyResolver(entryPath);
        _folder = folder;
    }
    
    protected override Assembly? Load(AssemblyName assemblyName)
    {
        // anything the application can provide - it provides: otherwise a type of the contracts (IPlugin...)
        // loaded from the plugin folder would not be the same type for the host
        if (TryLoadFromHost(assemblyName, out var shared))
        {
            return shared;
        }
        
        // the rest comes from the plugin folder: deps.json first, a file next to the entry assembly second
        var path = _resolver.ResolveAssemblyToPath(assemblyName);
        if (path == null && assemblyName.Name != null)
        {
            var sibling = Path.Combine(_folder, assemblyName.Name + ".dll");
            path = File.Exists(sibling) ? sibling : null;
        }
        
        return path != null ? LoadFromAssemblyPath(path) : null;
    }
    
    protected override IntPtr LoadUnmanagedDll(string unmanagedDllName)
    {
        // absolute paths and the names with folders are not ours: the runtime looks for them by itself
        if (Path.GetFileName(unmanagedDllName) != unmanagedDllName)
        {
            return IntPtr.Zero;
        }
        
        var path = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
        if (path == null)
        {
            // no deps.json: "runtimes/[RID]/native" and the plugin folder itself
            foreach (var candidate in GetNativeCandidates(unmanagedDllName))
            {
                if (File.Exists(candidate))
                {
                    path = candidate;
                    break;
                }
            }
        }
        
        return path != null ? LoadUnmanagedDllFromPath(path) : IntPtr.Zero;
    }
    
    private IEnumerable<string> GetNativeCandidates(string name)
    {
        var prefix = OperatingSystem.IsLinux() ? "lib" : string.Empty;
        var suffix = OperatingSystem.IsLinux() ? ".so" : ".dll";
        
        var names = new List<string> { name };
        if (!name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
        {
            names.Add(name + suffix);
            if (prefix.Length > 0 && !name.StartsWith(prefix, StringComparison.Ordinal))
            {
                names.Add(prefix + name + suffix);
            }
        }
        
        foreach (var folder in new[] { Path.Combine(_folder, "runtimes", PluginPlatform.RID, "native"), _folder })
        {
            foreach (var fileName in names)
            {
                yield return Path.Combine(folder, fileName);
            }
        }
    }
    
    private static bool TryLoadFromHost(AssemblyName assemblyName, out Assembly? assembly)
    {
        try
        {
            assembly = Default.LoadFromAssemblyName(assemblyName);
            return true;
        }
        catch (Exception)
        {
            // not found (or the host has an older version than requested): not ours to provide
            assembly = null;
            return false;
        }
    }
}
