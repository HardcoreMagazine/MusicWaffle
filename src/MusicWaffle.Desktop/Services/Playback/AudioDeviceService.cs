using System.Collections.Generic;
using System.Linq;
using MusicWaffle.Core.Audio.Output;
using MusicWaffle.Desktop.Models.Settings;

namespace MusicWaffle.Desktop.Services.Playback;

internal static class AudioDeviceService
{
    public static List<PlaybackDevice> GetAvailableDevices()
    {
        // "no sound" goes first, then the system default (null id)
        var devices = AudioHost.GetDevices()
            .Select(d => new PlaybackDevice(d.Id, d.Name))
            .OrderBy(d => d.Id != null)
            .ToList();
        devices.Insert(0, new PlaybackDevice(AudioHost.NoSoundId, "Null"));
        return devices;
    }
}