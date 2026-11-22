using System;
using Avalonia.Threading;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// Hands an event of a plugin's service to a view model without keeping the view model alive (the services outlive the windows).
/// The work runs on the UI thread. With a key, the events of other keys are ignored
/// </summary>
internal sealed class WeakListener<T> where T : class
{
    private readonly WeakReference<T> _target;
    private readonly Action<T> _work;
    private readonly string? _key;
    
    public WeakListener(T target, Action<T> work, string? key = null)
    {
        _target = new WeakReference<T>(target);
        _work = work;
        _key = key;
    }
    
    public void Handle()
    {
        if (_target.TryGetTarget(out var target))
        {
            Dispatcher.UIThread.Post(() => _work(target));
        }
    }
    
    public void Handle(string key)
    {
        if (_key == null || _key == key)
        {
            Handle();
        }
    }
}
