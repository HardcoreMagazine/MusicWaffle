# MusicWaffle.Localization

A lightweight localization system for MusicWaffle using JSON files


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
<TextBlock Text="{loc:Localize About, StringFormat='MusicWaffle - {0}'}" />
```


### Code-behind / C#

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
- When the key is missing - locale manager will return `[requested_key]` in its place
- `LocalizationManager.Instance.Initialize(preferredCulture)` must be called on startup to set the initial language


## [AGPL-3 License](LICENSE.md)


