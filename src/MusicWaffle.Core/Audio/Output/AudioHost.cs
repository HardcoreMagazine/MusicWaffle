using System.Runtime.InteropServices;
using MusicWaffle.Core.Audio.Models.Devices;
using MusicWaffle.Core.Diagnostics;
using SoundFlow.Abstracts.Devices;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Codecs.FFMpeg;
using SoundFlow.Structs;

namespace MusicWaffle.Core.Audio.Output;

/// <summary>
/// The application's audio engine (one global instance) and the entry point to its sound output.
/// Players and previews open their own output through it
/// </summary>
public static class AudioHost
{
    public static MiniAudioEngine Engine
    {
        get
        {
            lock (Sync)
            {
                return _engine ??= CreateEngine();
            }
        }
    }
    
    /// <summary>
    /// Id of the "no sound" choice: nothing is heard, the playback goes on
    /// </summary>
    public const string NoSoundId = "none";
    
    /// <summary>
    /// The application's output device (see OutputDevice.Id). Null means the system default device, NoSoundId means no sound.
    /// A device that is no longer present also means no sound. A change applies to outputs opened afterwards
    /// </summary>
    public static string? DeviceId { get; set; }
    
    /// <summary>
    /// Volume of everything the application plays: 0 silent, 1 full
    /// </summary>
    public static float Volume { get; set; } = 1f;
    
    // size of ma_device_id, the miniaudio structure behind the device id: it holds a name or a GUID of the device
    private const int DeviceIdSize = 256;
    private static readonly object Sync = new();
    
    // set when the last output was opened: the output is muted, as there is no device to play on
    private static bool _silent = false;
    private static MiniAudioEngine? _engine;
    
    /// <summary>
    /// The devices that can play sound now
    /// </summary>
    public static IReadOnlyList<OutputDevice> GetDevices()
    {
        lock (Sync)
        {
            var engine = Engine;
            engine.UpdateAudioDevicesInfo();
            
            var devices = new List<OutputDevice>();
            var defaultTaken = false;
            foreach (var info in engine.PlaybackDevices)
            {
                if (info.Id != IntPtr.Zero)
                {
                    var isDefault = info.IsDefault && !defaultTaken;
                    defaultTaken |= isDefault;
                    devices.Add(new OutputDevice(ReadId(info), info.Name, isDefault));
                }
            }
            return devices;
        }
    }
    
    /// <summary>
    /// SoundFlow lowers a sound by 3 dB at the center of its pan (where the balance rests by default), and it does so twice: in the player, then in the mixer.
    /// To keep the original loudness, both lift the sound back by this gain. Mono sound has no pan
    /// </summary>
    public static float PanLawGain(int channels) => channels < 2 ? 1f : MathF.Sqrt(2f);
    
    /// <summary>
    /// Gain of the master mixer: the application volume, or silence when there is no sound
    /// </summary>
    public static float MixerGain(int channels)
    {
        lock (Sync)
        {
            return (_silent ? 0f : Volume) * PanLawGain(channels);
        }
    }
    
    /// <summary>
    /// Opens the output device (not started) in the format of the sound. SoundFlow does not convert the sound; the device does that for the hardware.
    /// With no sound selected, the default device is opened and muted, so the track still plays on, in silence
    /// </summary>
    public static AudioPlaybackDevice CreateDevice(AudioFormat format)
    {
        lock (Sync)
        {
            var engine = Engine;
            DeviceInfo? info = null;
            _silent = DeviceId == NoSoundId;
            if (DeviceId != null && !_silent)
            {
                // the ids of the previous device list are invalid once the list is refreshed: find the device and open it right away
                engine.UpdateAudioDevicesInfo();
                info = FindDevice(engine, DeviceId);
                if (info == null)
                {
                    _silent = true;
                    Log.Write(LogType.ERROR, "[AudioHost] Unable to locate the playback device, there will be no sound");
                }
            }
            
            var device = engine.InitializePlaybackDevice(info, format);
            device.MasterMixer.Volume = MixerGain(format.Channels);
            return device;
        }
    }
    
    private static MiniAudioEngine CreateEngine()
    {
        var engine = new MiniAudioEngine();
        engine.RegisterCodecFactory(new FFmpegCodecFactory()); // the engine's built-in codecs cannot read most of the formats the app plays
        return engine;
    }
    
    private static DeviceInfo? FindDevice(MiniAudioEngine engine, string id)
    {
        foreach (var info in engine.PlaybackDevices)
        {
            if (info.Id != IntPtr.Zero && ReadId(info) == id)
            {
                return info;
            }
        }
        return null;
    }
    
    // SoundFlow gives a pointer into miniaudio's device list, valid only until the list is updated: the bytes behind it are the real id
    private static string ReadId(DeviceInfo info)
    {
        var bytes = new byte[DeviceIdSize];
        Marshal.Copy(info.Id, bytes, 0, bytes.Length);
        
        // the id is a name or a GUID followed by empty bytes
        var length = bytes.Length;
        while (length > 1 && bytes[length - 1] == 0)
        {
            length--;
        }
        return Convert.ToHexString(bytes, 0, length);
    }
}
