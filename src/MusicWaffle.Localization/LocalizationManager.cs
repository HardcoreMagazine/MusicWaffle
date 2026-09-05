using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using Avalonia.Threading;
using Newtonsoft.Json;

namespace MusicWaffle.Localization;

/// <summary>
/// Consumed by Desktop project.
/// </summary>
public sealed class LocalizationManager : INotifyPropertyChanged
{
    public static LocalizationManager Instance { get; } = new();
    
    public event PropertyChangedEventHandler? PropertyChanged;
    
    public string CurrentCulture { get; private set; } = CultureInfo.CurrentCulture.Name;
    public IReadOnlyList<LanguageOption> AvailableLanguages { get; private set; } = [];
    
    // despite the lack of references this "this" is used everywhere
    public string this[string key] => _translations.TryGetValue(key, out var val) ? val : $"[{key}]"; 
    
    private Dictionary<string, string> _translations = new();

    public LocalizationManager()
    {
        ScanAvailableLanguages();
        LoadCulture(CultureInfo.CurrentCulture.Name); // ensure translations are loaded before XAML views bind
    }

    private void ScanAvailableLanguages()
    {
        var baseDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Translations");
        if (Directory.Exists(baseDir))
        {

            var languageOptions =
                from file in Directory.EnumerateFiles(baseDir, "*.json")
                select Path.GetFileNameWithoutExtension(file)
                into code
                let displayName = CultureInfo.GetCultureInfo(code).NativeName
                select new LanguageOption(code, displayName);

            AvailableLanguages = languageOptions.ToList();

            OnPropertyChanged(nameof(AvailableLanguages));
        }
    }

    public void LoadCulture(string cultureCode = "en-US")
    {
        var baseDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Translations");
        var filePath = Path.Combine(baseDir, $"{cultureCode}.json");

        // neutral culture fallback (e.g. "en-US" -> "en")
        if (!File.Exists(filePath))
        {
            filePath = Path.Combine(baseDir, $"{cultureCode.Split('-').First()}.json");
            // when fallback is missing - do nothing
            if (!File.Exists(filePath))
            {
                return;
            }
        }

        _translations = JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(filePath));
        CurrentCulture = cultureCode;

        // forces GUI update
        Dispatcher.UIThread.Post(() =>
        {
            // string.Empty signals Avalonia to re-evaluate all indexer bindings
            OnPropertyChanged(string.Empty);
            // actual locale
            OnPropertyChanged("Item[]");
            OnPropertyChanged("Item");
            OnPropertyChanged(nameof(CurrentCulture));
        });
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}