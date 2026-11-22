using System;
using System.Threading;
using System.Threading.Tasks;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// Runs the work on the thread pool, one piece after another, in the order it was posted
/// </summary>
internal sealed class PluginSerialQueue : IDisposable
{
    private readonly object _gate = new();
    private Task _tail = Task.CompletedTask;
    private bool _disposed;
    
    /// <summary>
    /// A failure of the work goes to "onError", the next piece runs anyway
    /// </summary>
    public void Post(Action work, Action<Exception> onError)
    {
        lock (_gate)
        {
            if (!_disposed)
            {
                _tail = _tail.ContinueWith(_ =>
                {
                    try
                    {
                        work();
                    }
                    catch (Exception ex)
                    {
                        onError(ex);
                    }
                }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
            }
        }
    }
    
    /// <summary>
    /// Nothing is posted after this; what is queued already still runs
    /// </summary>
    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
        }
    }
}
