using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using MusicWaffle.Core.Diagnostics;

namespace MusicWaffle.Localization;

public sealed class LocalizationManager : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public static LocalizationManager Instance { get; } = new();
    public string CurrentCulture { get; private set; } = string.Empty;
    public IReadOnlyList<LanguageOption> AvailableLanguages { get; private set; } = [];
    public LanguageOption? CurrentLanguageOption => Instance.AvailableLanguages.FirstOrDefault(l => l.Code == Instance.CurrentCulture);
    /// <summary>
    /// The mechanism for retrieving localizable strings by JSON key (case-sensitive)
    /// </summary>
    public string this[string key] => _localizableStrings.TryGetValue(key, out var val) ? val : $"[{key}]";
    
    private readonly string _translationsDir;
    private Dictionary<string, string> _localizableStrings = [];
    
    private LocalizationManager()
    {
        _translationsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MusicWaffle", "Translations");
        GetTranslations();
    }
    
    /// <summary>
    /// Loads the language at startup, before the views bind to it.
    /// First run: the language of the system when the app has a translation for it, otherwise "preferredCulture".
    /// Every other run: "preferredCulture", the language the user has chosen
    /// </summary>
    /// <returns>Language code that was loaded</returns>
    public string Initialize(string preferredCulture, bool isFirstRun)
    {
        var localCulture = CultureInfo.CurrentCulture.Name;
        
        var targetCulture = isFirstRun && AvailableLanguages.Any(x => x.Code == localCulture)
            ? localCulture
            : preferredCulture;
        
        LoadCulture(targetCulture);
        
        return targetCulture;
    }
    
    public void LoadCulture(string localeCode)
    {
        try
        {
            var filePath = Path.Combine(_translationsDir, $"{localeCode}.json");
            
            // neutral culture fallback (e.g. "en-GB" -> "en")
            if (!File.Exists(filePath))
            {
                filePath = Path.Combine(_translationsDir, $"{localeCode.Split('-').First()}.json");
                // when fallback is missing - do nothing
                if (!File.Exists(filePath))
                {
                    throw new Exception("Fallback locale is missing");
                }
            }
            
            var json = File.ReadAllText(filePath);
            _localizableStrings = JsonSerializer.Deserialize<Dictionary<string, string>>(json) 
                                  ?? throw new Exception($"Failed to deserialize localization strings from JSON, path='{filePath}'");
            CurrentCulture = localeCode;
            
            // trigger UI updates
            OnPropertyChanged("Item[]");
            OnPropertyChanged("Item");
            OnPropertyChanged(nameof(CurrentCulture));
        }
        catch (Exception ex)
        {
            Log.Write(LogType.CRIT, $"[LocalizationManager] Failed to load translation, LocaleCode='{localeCode}', msg: '{ex.Message}'");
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
                Log.Write(LogType.ERROR, $"[LocalizationManager] Failed to get translations: '{ex.Message}'");
            }
        }
    }
    
    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}