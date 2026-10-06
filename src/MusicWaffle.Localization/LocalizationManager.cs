using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using MusicWaffle.Core.Diagnostics;
using Newtonsoft.Json;

namespace MusicWaffle.Localization;

public sealed class LocalizationManager : INotifyPropertyChanged
{
    public static LocalizationManager Instance { get; } = new();
    
    public event PropertyChangedEventHandler? PropertyChanged;
    
    public string CurrentCulture { get; private set; } = string.Empty;
    
    public IReadOnlyList<LanguageOption> AvailableLanguages { get; private set; } = [];
    
    /// <summary>
    /// The mechanism for retrieving localizable strings by JSON key (case-sensitive)
    /// </summary>
    public string this[string key] => _localizableStrings.TryGetValue(key, out var val) ? val : $"[{key}]";

    private Dictionary<string, string> _localizableStrings = [];

    private readonly string _translationsDir;

    private bool _initialized = false;
    
    private LocalizationManager()
    {
        _translationsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MusicWaffle", "Translations");
        GetTranslations();
    }

    public string Initialize(string preferredCulture)
    {
        if (!_initialized)
        {
            var localCulture = CultureInfo.CurrentCulture.Name;
            
            var targetCulture = AvailableLanguages.FirstOrDefault(x => x.Code == localCulture) != null
                ? localCulture
                : preferredCulture;

            LoadCulture(targetCulture); // ensure preferred translation is loaded before AXAML views bind

            return targetCulture;
        }
        else
        {
            return preferredCulture;
        }
    }

    private void GetTranslations()
    {
        if (Directory.Exists(_translationsDir))
        {
            try
            {
                var languageOptions =
                    from file in Directory.EnumerateFiles(_translationsDir, "*.json")
                    select Path.GetFileNameWithoutExtension(file)
                    into code
                    let displayName = CultureInfo.GetCultureInfo(code).NativeName
                    select new LanguageOption(code, displayName);

                AvailableLanguages = languageOptions.ToList();
                
                OnPropertyChanged(nameof(AvailableLanguages));
            }
            catch (Exception ex)
            {
                Log.Write(LogType.WARNING, $"[LocalizationManager] Failed to get translations: '{ex.Message}'");
            }
        }
    }

    public void LoadCulture(string code)
    {
        try
        {
            var filePath = Path.Combine(_translationsDir, $"{code}.json");

            // neutral culture fallback (e.g. "en-GB" -> "en")
            if (!File.Exists(filePath))
            {
                filePath = Path.Combine(_translationsDir, $"{code.Split('-').First()}.json");
                // when fallback is missing - do nothing
                if (!File.Exists(filePath))
                {
                    return;
                }
            }
            
            var json = File.ReadAllText(filePath);
            _localizableStrings = JsonConvert.DeserializeObject<Dictionary<string, string>>(json) 
                                  ?? throw new Exception($"Failed to deserialize localization strings from JSON, path='{filePath}'");
            CurrentCulture = code;

            // OnPropertyChanged(string.Empty);
            OnPropertyChanged("Item[]");
            OnPropertyChanged("Item");
            OnPropertyChanged(nameof(CurrentCulture));
        }
        catch (Exception ex)
        {
            Log.Write(LogType.WARNING, $"[LocalizationManager] Failed to load translation: '{ex.Message}'");
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}