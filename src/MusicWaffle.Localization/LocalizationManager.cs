using System.ComponentModel;
using Newtonsoft.Json;

namespace MusicWaffle.Localization;

public class LocalizationManager : INotifyPropertyChanged
{
    public static LocalizationManager Instance { get; } = new();

    private Dictionary<string, string> _translations = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    // indexer used directly by Avalonia bindings
    public string this[string key] => _translations.TryGetValue(key, out var val) ? val : $"[{key}]";
    
    
    public void LoadCulture(string cultureCode = "en-US")
    {
        var baseDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Translations");
        var filePath = Path.Combine(baseDir, $"{cultureCode}.json");

        if (!File.Exists(filePath))
        {
            // fallback:"en-US.json" doesnt exist, check for "en.json"
            var neutralCode = cultureCode.Split('-')[0];

            filePath = Path.Combine(baseDir, $"{neutralCode}.json");

            if (!File.Exists(filePath)) return;
        }

        _translations = JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(filePath)) 
                        ?? new(); 
        // in case when translation is not found the GUI will reset to [Key]

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
    }
}