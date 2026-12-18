using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using MusicWaffle.Core.Database.Preferences;
using MusicWaffle.Desktop.Models.Settings;
using MusicWaffle.Desktop.Services.ThemeService.Engine;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Services.App;

internal sealed class SettingsService
{
    public AppSettings Live { get; private set; }
    public bool IsRestartRequired { get; private set; } = false;
    
    private const string DbKey = "Settings";
    
    public SettingsService()
    {
        var defaults = new AppSettings();
        Live = PreferencesManager.Instance.Get(DbKey, defaults);
        AddMissingHotkeys(defaults.General.Hotkeys);
    }
    
    public AppSettings GetLiveSnapshot()
    {
        var json = JsonSerializer.Serialize(Live);
        return JsonSerializer.Deserialize<AppSettings>(json)!;
    }
    
    public void Apply(AppSettings newSettings, bool setGeneral, bool setPlayer, bool setGUI)
    {
        if (setGeneral)
        {
            if (Live.General.LocaleCode != newSettings.General.LocaleCode)
            {
                LocalizationManager.Instance.LoadCulture(newSettings.General.LocaleCode);
                IsRestartRequired = true;
            }
            if (Live.General.ThemeName != newSettings.General.ThemeName)
            {
                ThemeEngine.ApplyTheme(ThemeEngine.AvailableThemes.FirstOrDefault(x => x.DisplayName == newSettings.General.ThemeName));
                IsRestartRequired = true;
            }
            Live.General = newSettings.General;
        }
        if (setPlayer)
        {
            Live.Player = newSettings.Player;
        }
        if (setGUI)
        {
            Live.GUI = newSettings.GUI;
        }
    }
    
    public void Save()
    {
        PreferencesManager.Instance.Set(DbKey, Live);
    }
    
    /// <summary>
    /// A hotkey that came with a newer version is not in the settings that were saved before: it is added with its default keys,
    /// or with none when another action has them
    /// </summary>
    private void AddMissingHotkeys(HotkeyBinding[] defaults)
    {
        var added = new List<HotkeyBinding>();
        foreach (var binding in defaults)
        {
            if (Live.General.Hotkeys.All(x => x.Action != binding.Action))
            {
                var taken = binding.Sequence.Count > 0 
                            && Live.General.Hotkeys.Any(x => x.Sequence.SequenceEqual(binding.Sequence));
                added.Add(taken ? new HotkeyBinding(binding.Action, []) : binding);
            }
        }
        
        if (added.Count > 0)
        {
            Live.General.Hotkeys = [.. Live.General.Hotkeys, .. added];
        }
    }
}