using System.ComponentModel;
using System.Text.Json;

namespace MusicWaffle.Localization;

public class LocalizationManager : INotifyPropertyChanged
{
    public static LocalizationManager Instance { get; } = new();

    private Dictionary<string, string> _translations = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    // indexer used directly by Avalonia bindings
    public string this[string key] => _translations.TryGetValue(key, out var val) ? val : $"[{key}]";

    public void LoadCulture(string languageName) // e.g. "english"
    {
        var filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Translations", $"{languageName}.json");
        if (!File.Exists(filePath)) return;

        var json = File.ReadAllText(filePath);
        _translations = JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new();

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
    }
}