using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Services.App;
using MusicWaffle.Desktop.Services.Playback;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.ViewModels.Dialog;

/// <summary>
/// Equalizer window: every change goes to the settings (SettingsService.Live.Effects) and to the playing track at once
/// </summary>
internal partial class EqualizerViewModel : ViewModelBase
{
    public IReadOnlyList<EqualizerPreset> Presets => EqualizerPreset.All;
    
    public string PreampText => EqualizerBandViewModel.FormatGain(Preamp);
    
    public string SpeedText => $"{Speed.ToString("0.00", CultureInfo.CurrentCulture)}x";
    
    public string BalanceText => Math.Round(Balance * 100d) switch
    {
        < 0d and var left => $"{LocalizationManager.Instance["Equalizer_Left"]} {-left:0}%",
        > 0d and var right => $"{LocalizationManager.Instance["Equalizer_Right"]} {right:0}%",
        _ => LocalizationManager.Instance["Equalizer_Center"]
    };
    
    public IReadOnlyList<EqualizerBandViewModel> Bands { get; }
    
    [ObservableProperty]
    private bool _isEqualizerEnabled;
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreampText))]
    private double _preamp;
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BalanceText))]
    private double _balance;
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SpeedText))]
    private double _speed;
    
    /// <summary>
    /// Speed slider position -1..1 with 1x in the middle: left half 0.2x..1x, right half 1x..3x
    /// </summary>
    [ObservableProperty]
    private double _speedPosition;
    
    /// <summary>
    /// Preset that matches the bands, null (shown as "Custom") when none does
    /// </summary>
    [ObservableProperty]
    private EqualizerPreset? _selectedPreset;
    
    private readonly SettingsService _settingsService;
    private readonly PlayerService _player;
    private bool _loading; // values are set by code: nothing is stored until all of them are in place
    
    public EqualizerViewModel(SettingsService settingsService, PlayerService player)
    {
        _settingsService = settingsService;
        _player = player;
        
        Bands = AudioEffects.Frequencies.Select(x => new EqualizerBandViewModel(x, UpdateBandChanged)).ToList();
        Load(_settingsService.Live.Effects);
    }
    
    partial void OnIsEqualizerEnabledChanged(bool value) => Store();
    partial void OnPreampChanged(double value) => Store();
    partial void OnBalanceChanged(double value) => Store();
    partial void OnSpeedChanged(double value) => Store();
    
    partial void OnSpeedPositionChanged(double value)
    {
        if (!_loading)
        {
            Speed = ToSpeed(value);
        }
    }
    
    partial void OnSelectedPresetChanged(EqualizerPreset? value)
    {
        if (!_loading && value != null)
        {
            _loading = true;
            for (var i = 0; i < Bands.Count; i++)
            {
                Bands[i].Gain = i < value.Gains.Length ? value.Gains[i] : 0d;
            }
            _loading = false;
            
            Store();
        }
    }
    
    /// <summary>
    /// Writes the settings to the database (they are saved on exit too)
    /// </summary>
    public void Save()
    {
        _settingsService.Save();
    }
    
    [RelayCommand]
    private void ResetAll()
    {
        // "Equalizer enabled" is the user's switch, not a value to reset
        var eef = new AudioEffects
        {
            EqualizerEnabled = IsEqualizerEnabled
        };
        Load(eef);
        Store();
    }
    
    private void UpdateBandChanged()
    {
        if (!_loading)
        {
            _loading = true;
            SelectedPreset = FindPreset();
            _loading = false;
            Store();
        }
    }
    
    private void Load(AudioEffects effects)
    {
        _loading = true;
        
        IsEqualizerEnabled = effects.EqualizerEnabled;
        Preamp = Math.Clamp(effects.Preamp, AudioEffects.MinGain, AudioEffects.MaxGain);
        Balance = Math.Clamp(effects.Balance, -1d, 1d);
        Speed = Math.Clamp(effects.Speed, AudioEffects.MinSpeed, AudioEffects.MaxSpeed);
        SpeedPosition = ToSpeedPosition(Speed);
        for (var i = 0; i < Bands.Count; i++)
        {
            Bands[i].Gain = effects.GetGain(i);
        }
        SelectedPreset = FindPreset();

        _loading = false;
    }
        
    private static double ToSpeed(double position)
    {
        var speed = position < 0d
            ? 1d + position * (1d - AudioEffects.MinSpeed)
            : 1d + position * (AudioEffects.MaxSpeed - 1d);
        
        // round to steps of 0.05x
        return Math.Clamp(Math.Round(Math.Round(speed / 0.05d) * 0.05d, 2), AudioEffects.MinSpeed, AudioEffects.MaxSpeed);
    }
    
    private static double ToSpeedPosition(double speed)
    {
        return speed < 1d
            ? (speed - 1d) / (1d - AudioEffects.MinSpeed)
            : (speed - 1d) / (AudioEffects.MaxSpeed - 1d);
    }
    
    private EqualizerPreset? FindPreset()
    {
        return EqualizerPreset.All.FirstOrDefault(x => x.Gains.SequenceEqual(Bands.Select(b => b.Gain)));
    }
    
    private void Store()
    {
        if (!_loading)
        {
            var effects = _settingsService.Live.Effects;
            effects.EqualizerEnabled = IsEqualizerEnabled;
            effects.Preamp = Preamp;
            effects.Gains = Bands.Select(x => x.Gain).ToArray();
            effects.Balance = Math.Round(Balance, 2); // round: many wheel steps add up small floating-point errors
            effects.Speed = Math.Round(Speed, 2);
            
            _player.RefreshEffects();
        }
    }
}
