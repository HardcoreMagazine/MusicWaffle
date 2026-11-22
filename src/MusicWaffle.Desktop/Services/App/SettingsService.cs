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
        Live = PreferencesManager.Instance.Get(DbKey, new AppSettings());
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
}