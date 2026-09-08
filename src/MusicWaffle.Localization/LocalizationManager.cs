using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using MusicWaffle.Core.Database;
using Newtonsoft.Json;

namespace MusicWaffle.Localization;

public sealed class LocalizationManager : INotifyPropertyChanged
{
    public static LocalizationManager Instance { get; } = new();
    
    public event PropertyChangedEventHandler? PropertyChanged;
    
    public string CurrentCulture { get; private set; }
    public IReadOnlyList<LanguageOption> AvailableLanguages { get; private set; } = [];
    
    /// <summary>
    /// The mechanism for retrieving localizable strings by JSON key (case-sensitive)
    /// </summary>
    public string this[string key] => _localizableStrings.TryGetValue(key, out var val) ? val : $"[{key}]"; 
    
    private Dictionary<string, string> _localizableStrings = [];

    public LocalizationManager()
    {
        GetTranslations();

        // try to use local culture
        var defaultCulture = CultureInfo.CurrentCulture.Name;
        if (AvailableLanguages.FirstOrDefault(x => x.Code == defaultCulture) == null)
        {
            // on failure (lack of translation) -> set to fallback
            defaultCulture = "en-001";
        }
        
        var preferredCulture = PreferencesManager.Instance.Get("Language", defaultCulture); // load/initialize preference
        
        CurrentCulture = preferredCulture;
        
        LoadCulture(preferredCulture); // ensure preferred translation is loaded before AXAML views bind
    }

    private void GetTranslations()
    {
        var baseDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Translations");
        if (Directory.Exists(baseDir))
        {

            var languageOptions =
                from file in Directory.EnumerateFiles(baseDir, "*.json")
                select Path.GetFileNameWithoutExtension(file) into code
                let displayName = CultureInfo.GetCultureInfo(code).NativeName
                select new LanguageOption(code, displayName);

            AvailableLanguages = languageOptions.ToList();

            OnPropertyChanged(nameof(AvailableLanguages));
        }
    }

    public void LoadCulture(string code)
    {
        var baseDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Translations");
        var filePath = Path.Combine(baseDir, $"{code}.json");

        // neutral culture fallback (e.g. "en-GB" -> "en")
        if (!File.Exists(filePath))
        {
            filePath = Path.Combine(baseDir, $"{code.Split('-').First()}.json");
            // when fallback is missing - do nothing
            if (!File.Exists(filePath))
            {
                return;
            }
        }

        _localizableStrings = JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(filePath));
        CurrentCulture = code;

        PreferencesManager.Instance.Set("Language", code); // save preference

        // OnPropertyChanged(string.Empty);
        OnPropertyChanged("Item[]");
        OnPropertyChanged("Item");
        OnPropertyChanged(nameof(CurrentCulture));
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}