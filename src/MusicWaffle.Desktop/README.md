# MusicWaffle.Desktop

The GUI layer of the MusicWaffle, built on Avalonia UI framework (MVVM)


## Project Structure

- `Models/`: Data models used inside the desktop project
- `ViewModels/`: ViewModels for various views, including playback controls and settings
- `Views/`: Avalonia XAML windows and user controls (e.g., Main Window, Settings Window)
- `Services/`: Dependency injection services and business logic helpers
- `Behaviors/`: Custom interactions / behaviors for UI elements
- `Converters/`: XAML value converters for data binding
- `Controls/`: Custom controls (star rating, trim slider)
- `Styles/`: View styles and theme definitions 
- `Themes/`: Application themes (JSON)
- `Assets/`: Images, icons, and other static resources


## Themes

### Overview

There are three kinds of themes in the project:

1. Static baked-in: 
- persist across application versions
- stored inside `Services/ThemeService/Default/`
- non-removable
- used as a "fallback" option
- can only be modified by recompiling the project

2. Dynamic baked-in: 
- persist across application versions
- originally stored inside `Themes/`
- local, user-accessible copy made on startup, into the `<Application Data>` folder: 
- **Linux** `~/.config/MusicWaffle/Themes/` (or local machine's config path)
- **Windows**: `%AppData%/MusicWaffle/Themes`
- original files can be modified (with some effort) without recompiling the project

3. Dynamic / floating: 
- local file, stored inside `Application Data` folder
- not tied to the project / user-managed


### Theme detection

- On every launch, the program scans contents of the `<Application Data>/MusicWaffle/Themes` folder
- All valid themes are added into the theme list inside Settings


### Adding a custom theme

1. Create a new JSON file inside `<Application Data>/MusicWaffle/Themes` folder and fill it with colors of your choosing
2. File must follow a strict structure (otherwise it will be ignored):

```json
{
  "Type" : "<Theme type>",
  "DisplayName" : "<Theme name>",
  "TextForeground" : "#HEXCODE",
  "TextHighlightForeground" : "#HEXCODE",
  "WindowBackground" : "#HEXCODE",
  "NavPanelBackground" : "#HEXCODE",
  "CentralTableBackground" : "#HEXCODE",
  "StatusBarBackground" : "#HEXCODE",
  "ActiveItemBackground" : "#HEXCODE",
  "SelectedItemBackground" : "#HEXCODE"
}
```

Where:
- "**Type**": either "**Dark**" or "**Light**" - theme base color (case-sensitive).
- "**DisplayName**": a name for the theme; what will be displayed inside Settings.


---
Developer note: **in the future** I want to add a theme generator inside the app, 
so anyone may customize the looks & create themes with a few clicks of a button - but currently it's not the priority.


### Sharing themes

In order to make your theme permanent (integrated into the project, available to all users):
- Submit your merge / PR request on the official Git page
- If your merge / PR request is accepted - theme will be included in the next release


## Licensing

This project is licensed under the [AGPL-3 License](LICENSE.md)

Note that **dependencies may have their own specific licensing requirements**
