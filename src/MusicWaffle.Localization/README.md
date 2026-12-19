# MusicWaffle.Localization

A lightweight localization system for MusicWaffle using JSON.


## Features

- **JSON-based Translations**: Store and manage localizable strings in simple `.json` files
- **Runtime Loading**: Automatically detects available translations from the user's application data folder
- **Culture Fallback**: Supports neutral culture fallback (e.g., `en-GB` looks for `en` if specific version is missing)
- **Avalonia Integration**: Enables a custom XAML MarkupExtension (`loc:Localize`) for direct binding of localized strings in View files


## Project Structure

- `LocalizationManager.cs`: The core engine (singleton) for managing cultures
- `LocalizeExtension.cs`: An Avalonia `MarkupExtension` that enables use of `{loc:Localize Key}` in AXAML
- `LanguageOption.cs`: A simple data model representing a supported language (Code and Display Name)
- `Translations/`: Directory containing the project's default translation files


## Usage

### AXAML Bindings

```xml
<!-- Simple binding -->
<TextBlock Text="{loc:Localize Common_Library}" />

<!-- Binding with string format -->
<TextBlock Text="{loc:Localize Dialog_AboutApp, StringFormat='MusicWaffle - {0}'}" />

<!-- Binding with string format and escape character -->
<TextBlock Text="{loc:Localize Dialog_AboutApp, StringFormat='{}{0} - MusicWaffle'}" />
```


### Code-behind / C# Bindings

```csharp
string welcomeMessage = LocalizationManager.Instance["Dialog_ConfirmAction"];
```


## Configuration

Translations are loaded from the following directory by default:
- **Windows**: `%AppData%/MusicWaffle/Translations`
- **Linux**: `~/.config/MusicWaffle/Translations` (or local machine's config path)

To add a new language, place a `.json` file in this folder naming it after the full culture code (e.g., `de-DE.json`)


## Developer Notes

- Translation keys are **case-sensitive**
- The language that comes with the app (`Translations/en-001.json` in the installation folder) is the base: a key the chosen language lacks is taken from it. A key that is in neither comes back as `[requested_key]`
- `LocalizationManager.Instance.Initialize(preferredCulture, isFirstRun)` must be called on startup to set the initial language. 
  On the first run it takes the language of the system when there is a translation for it, otherwise `preferredCulture`. 
  On every other run it loads `preferredCulture` - the language the user selected


## Licensing

This project is licensed under the [AGPL-3 License](LICENSE.md)

Note that **dependencies may have their own specific licensing requirements**
