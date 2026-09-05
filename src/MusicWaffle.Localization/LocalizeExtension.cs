using Avalonia.Data;
using Avalonia.Markup.Xaml;

namespace MusicWaffle.Localization;

public class LocalizeExtension : MarkupExtension
{
    public string Key { get; set; }
    public string? StringFormat { get; set; }

    public LocalizeExtension(string key) => Key = key;

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        var at = new Binding($"[{Key}]")
        {
            Source = LocalizationManager.Instance,
            Mode = BindingMode.OneWay,
            StringFormat = StringFormat
        };
        return at;
        // adding StringFormat allows use of
        // "<... Title="{loc:Localize About, StringFormat='MusicWaffle - {0}'}">"
    }
}