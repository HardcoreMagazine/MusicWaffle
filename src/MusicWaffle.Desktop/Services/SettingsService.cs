using System.Text.Json;
using MusicWaffle.Core.Database.Preferences;
using MusicWaffle.Desktop.Models.Settings;

namespace MusicWaffle.Desktop.Services;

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
    
    public void Apply(AppSettings settings, bool setGeneral, bool setPlayer, bool setGUI)
    {
        if (setGeneral)
        {
            Live.General = settings.General;
        }
        if (setPlayer)
        {
            Live.Player = settings.Player;
        }
        if (setGUI)
        {
            Live.GUI = settings.GUI;
        }
    }
    
    public void Save()
    {
        PreferencesManager.Instance.Set(DbKey, Live);
    }
}