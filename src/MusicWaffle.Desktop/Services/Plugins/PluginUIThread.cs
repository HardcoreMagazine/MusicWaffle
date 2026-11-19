using System;
using System.Threading.Tasks;
using Avalonia.Threading;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// Moves the work of a plugin (it runs on thread pool threads) to the UI thread: the views are bound to the objects
/// </summary>
internal static class PluginUIThread
{
    public static Task RunAsync(Action work)
    {
        return RunAsync(() =>
        {
            work();
            return Task.FromResult(true);
        });
    }
    
    public static Task<T> RunAsync<T>(Func<T> work)
    {
        return RunAsync(() => Task.FromResult(work()));
    }
    
    public static Task<T> RunAsync<T>(Func<Task<T>> work)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            return work();
        }
        
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        Dispatcher.UIThread.Post(async void () =>
        {
            try
            {
                completion.TrySetResult(await work());
            }
            catch (Exception ex)
            {
                completion.TrySetException(ex);
            }
        });
        return completion.Task;
    }
}
