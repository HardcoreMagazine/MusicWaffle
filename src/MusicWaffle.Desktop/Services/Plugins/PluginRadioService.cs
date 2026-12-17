using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using MusicWaffle.Plugins;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// The radio station that is played, for one plugin. Disposed when the plugin is stopped: the clips that are still written are cancelled
/// </summary>
internal sealed class PluginRadioService : IPluginRadio, IDisposable
{
    public double BufferedSeconds
    {
        get
        {
            _permissions.Require(PluginPermission.RadioBuffer);
            return _host.Player.BufferedSeconds;
        }
    }
    
    private readonly PluginHost _host;
    private readonly PluginPermissions _permissions;
    private readonly CancellationTokenSource _shutdown = new();
    
    public PluginRadioService(PluginHost host, PluginPermissions permissions)
    {
        _host = host;
        _permissions = permissions;
    }
    
    public Task<RadioClipInfo> GetClipAsync(double seconds, Stream destination, IProgress<double>? progress = null, CancellationToken cancel = default)
    {
        _permissions.Require(PluginPermission.RadioBuffer);
        ArgumentNullException.ThrowIfNull(destination);
        
        return WriteClipAsync(seconds, destination, progress, cancel);
    }
    
    public void Dispose()
    {
        _shutdown.Cancel();
        _shutdown.Dispose();
    }
    
    private async Task<RadioClipInfo> WriteClipAsync(double seconds, Stream destination, IProgress<double>? progress, CancellationToken cancel)
    {
        using (var linked = CancellationTokenSource.CreateLinkedTokenSource(cancel, _shutdown.Token))
        {
            var clip = await _host.Player.WriteRadioClipAsync(seconds, destination, progress, linked.Token);
            return new RadioClipInfo { Seconds = clip.Seconds, BitRate = clip.BitRate };
        }
    }
}
