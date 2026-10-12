using Avalonia.Threading;
using MusicWaffle.Core.Database;
using MusicWaffle.Desktop.Models;
using Newtonsoft.Json;
using AppSettings = MusicWaffle.Desktop.Models.Settings.AppSettings;

namespace MusicWaffle.Desktop.Services;

internal class AppSettingsService
{
    public AppSettings Current { get; private set; }
    public bool IsRestartRequired { get; private set; }
    
    public AppSettingsService()
    {
        Current = PreferencesManager.Instance.Get("AppSettings", new AppSettings());
    }
    
    public AppSettings GetSnapshot()
    {
        var json = JsonConvert.SerializeObject(Current);
        return JsonConvert.DeserializeObject<AppSettings>(json)!;
    }
    
    public void Apply(AppSettings value)
    {
        // list of settings that require restart to fully take effect
        if (Current.General.ThemeName != value.General.ThemeName 
            || Current.General.LocaleCode != value.General.LocaleCode
            || Current.General.PlaybackDeviceIndex != value.General.PlaybackDeviceIndex)
        {
            IsRestartRequired = true;
        }
        
        // apply all non-GUI settings
        Current.General = value.General;
        Current.Player = value.Player;
    }
    
    public void ApplyInterface(AppSettings value)
    {
        Dispatcher.UIThread.Post(() =>
        {
            Current.GUI.UpdateAll(value.GUI);
        });
    }
    
    public void Save()
    {
        PreferencesManager.Instance.Set("AppSettings", Current);
    }
}