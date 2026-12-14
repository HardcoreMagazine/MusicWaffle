using System.Runtime.InteropServices;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Core.Diagnostics;
using SoundFlow.Abstracts.Devices;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Codecs.FFMpeg;
using SoundFlow.Structs;

namespace MusicWaffle.Core.Audio.Output;

/// <summary>
/// The audio engine of the application and the way to its sound output (the engine is global).
/// Players and previews open their own output through it
/// </summary>
public static class AudioHost
{
    internal static MiniAudioEngine Engine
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
    /// Output device of the application (see OutputDevice.Id), null = the system default, NoSoundId = no sound.
    /// A device that is not there any more means no sound too. Applies to outputs opened after the change
    /// </summary>
    public static string? DeviceId { get; set; }
    
    /// <summary>
    /// Volume of everything the application plays: 0 silent, 1 full
    /// </summary>
    public static float Volume { get; set; } = 1f;
    
    // set when the last output was opened: the output is muted, as there is no device to play on
    private static bool _silent = false;
    
    // size of ma_device_id, the miniaudio structure behind the device id: it holds a name or a GUID of the device
    private const int DeviceIdSize = 256;
    private static readonly object Sync = new();
    private static MiniAudioEngine? _engine;
    
    /// <summary>
    /// The devices that can play sound now. The one the system uses by default comes with a null id, it is the only one that follows the system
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
                    devices.Add(new OutputDevice(isDefault ? null : ReadId(info), info.Name));
                }
            }
            return devices;
        }
    }
    
    /// <summary>
    /// SoundFlow lowers a sound by 3 dB in the center of its pan (where the balance rests by default), and does it twice (player, then mixer).
    /// To keep the original loudness, both lift the sound back by this gain. Mono sound has no pan
    /// </summary>
    internal static float PanLawGain(int channels) => channels < 2 ? 1f : MathF.Sqrt(2f);
    
    /// <summary>
    /// Gain of the master mixer: the volume of the application, nothing when there is no sound
    /// </summary>
    internal static float MixerGain(int channels)
    {
        lock (Sync)
        {
            return (_silent ? 0f : Volume) * PanLawGain(channels);
        }
    }
    
    /// <summary>
    /// Opens the output device (not started) in the format of the sound: the sound is not converted by SoundFlow, the device does it for the hardware.
    /// With no sound, the default device is opened and muted: the track still plays on, in silence
    /// </summary>
    internal static AudioPlaybackDevice CreateDevice(AudioFormat format)
    {
        lock (Sync)
        {
            var engine = Engine;
            DeviceInfo? info = null;
            _silent = DeviceId == NoSoundId;
            if (DeviceId != null && !_silent)
            {
                // the ids of the previous list are gone with the next one: find the device and open it right away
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
        engine.RegisterCodecFactory(new FFmpegCodecFactory()); // the codecs of the engine itself can not read most of the formats the app plays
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
    
    // SoundFlow gives a pointer into the list of miniaudio, that is valid only until the list is updated: the bytes behind it are the real id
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
