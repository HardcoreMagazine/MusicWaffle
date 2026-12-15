using System.Collections.Generic;
using System.Linq;
using MusicWaffle.Core.Audio.Output;
using MusicWaffle.Desktop.Models.Settings;

namespace MusicWaffle.Desktop.Services.Playback;

internal static class AudioDeviceService
{
    public static List<PlaybackDevice> GetAvailableDevices()
    {
        // "no sound" goes first, then the system default (null id: follows the choice of the system), then the devices themselves:
        // a device that is chosen by its own id stays in the list when the system makes it the default
        var devices = AudioHost.GetDevices()
            .OrderBy(d => !d.IsDefault)
            .Select(d => new PlaybackDevice(d.Id, d.Name))
            .ToList();
        devices.Insert(0, new PlaybackDevice(null, "System default"));
        devices.Insert(0, new PlaybackDevice(AudioHost.NoSoundId, "No sound"));
        return devices;
    }
}