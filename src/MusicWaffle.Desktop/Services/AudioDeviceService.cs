using System.Collections.Generic;
using System.Linq;
using ManagedBass;
using MusicWaffle.Desktop.Models;
using MusicWaffle.Desktop.Models.Settings;

namespace MusicWaffle.Desktop.Services;

internal static class AudioDeviceService
{
    public static List<PlaybackDevice> GetAvailableDevices()
    {
        var devices = new List<PlaybackDevice>();
        
        for (var i = 0; i < Bass.DeviceCount; i++)
        {
            if (Bass.GetDeviceInfo(i, out var info) && info.IsEnabled)
            {
                devices.Add(new PlaybackDevice(i, info.Name));
            }
        }
        
        return devices.OrderBy(d => d.Index).ToList();
    }
}