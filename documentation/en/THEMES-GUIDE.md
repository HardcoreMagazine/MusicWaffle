# Adding and modifying themes

A theme is a small text file with a list of colors. You can change the existing ones or make your own. No programming is needed, only a text editor.

## Contents

- [Switching themes](#switching-themes)
- [Which themes come with the app](#which-themes-come-with-the-app)
- [Where theme files are](#where-theme-files-are)
- [Make your own theme](#make-your-own-theme)
- [What each line means](#what-each-line-means)
- [Rules](#rules)
- [If something goes wrong](#if-something-goes-wrong)
- [Share your theme](#share-your-theme)

## Switching themes

Open **Settings** and pick a theme in the theme list, then click "Apply" button.

## Which themes come with the app

| Theme | Type | Can it be changed? |
|---|---|---|
| Night (Default) | Dark | No. It is built into the app |
| Day (Default) | Light | No. It is built into the app |
| Espresso | Dark | Yes. It is a theme file |
| Milky Espresso | Light | Yes. It is a theme file |
| Sage Paper | Light | Yes. It is a theme file |
| Slate Blue | Dark | Yes. It is a theme file |

The built-in themes can only be changed by rebuilding the app. 
Theme files are ordinary text files, see below.

## Where theme files are

| System | Folder |
|---|---|
| Windows | `%AppData%\MusicWaffle\Themes` |
| Linux | `~/.config/MusicWaffle/Themes` |

On Windows, type `%AppData%` into the address bar of File Explorer and press Enter, then open `MusicWaffle` and `Themes`.

Edit the files in this Themes folder. 
The app copies them here from its installation folder (for example C:\MusicWaffle\Themes) when it starts. 
Leave the files in the installation folder alone: you may not have permission to change them.

## Make your own theme

1. Open the `Themes` folder from the table above.
2. Copy `Espresso.json` and give the copy a new name, for example `MyTheme.json`. Do not edit the original: see [the note on updates](#a-note-on-updates).
3. Open your copy in a plain text editor (Notepad, Kate, gedit). Do not use Word.
4. Change `DisplayName` to a new name, then change the colors.
5. Save the file and restart the app. Themes are read only when the app starts.
6. Open **Settings** and pick your theme.

### Example

This is a complete theme. Copy it, save it as `CrayonBox.json` in the `Themes` folder, and restart the app to see it:

```json
{
  "Type" : "Dark",
  "DisplayName" : "Crayon Box",
  "TextForeground" : "#FFEB3B",
  "TextHighlightForeground" : "#FFFFFF",
  "WindowBackground" : "#4A148C",
  "NavPanelBackground" : "#00695C",
  "CentralTableBackground" : "#0D47A1",
  "StatusBarBackground" : "#AD1457",
  "ActiveItemBackground" : "#D84315",
  "SelectedItemBackground" : "#2E7D32"
}
```

## What each line means

Colors are shared: the app may use one color in several places, so a line can change more than its name says. Feel free to experiment.

The table lists the main use. 
To see everything a color touches, change it, restart the app and look.

| Line | Main / primary use |
|---|---|
| `Type` | Either `"Dark"` or `"Light"`. Tells the app which basic look to use for everything the theme does not list, such as menus and scroll bars |
| `DisplayName` | The name shown in the theme list |
| `TextForeground` | Normal text |
| `TextHighlightForeground` | Text highlight |
| `WindowBackground` | The window background |
| `NavPanelBackground` | The navigation panel |
| `CentralTableBackground` | The table in the middle of the window |
| `StatusBarBackground` | The status bar, the splitters and the space between the panels |
| `ActiveItemBackground` | The item that is playing now |
| `SelectedItemBackground` | The items you have selected |


## Rules

- `Type` must be `"Dark"` or `"Light"`, with a capital first letter and the quotes.
- `DisplayName` must be unique: different from every other theme, including the built-in ones.
- Keep all ten lines. A theme with a missing or empty `DisplayName` or color is skipped.
- Colors are written as `"#RRGGBB"`: a `#` and six letters or digits (`0`-`9`, `A`-`F`). Use six digits, not eight.
  - To find a color, search the web for "color picker", choose a color and copy its code.
  - A color that cannot be read is replaced by a fully transparent one, and the app keeps working. A transparent background shows what is behind it, and transparent text cannot be seen.
- Keep the file's punctuation: every line ends with a comma except the last one, and every name and value is in quotes.
- The file name does not matter. Every `.json` file in the `Themes` folder is read.
- Pick text colors that stand out from the backgrounds, or you may not be able to read the app.

## A note on updates

The app copies its theme files into your `Themes` folder when it starts: a file is copied when it is missing, or when the app's own copy is newer than yours. So when you update the app, a changed `Espresso.json` or `SlateBlue.json` can be replaced by the new version, and your edits are lost.

A file with your own name, like `MyTheme.json`, is never touched. Always edit a copy.

## If something goes wrong

- **The theme is not in the list.** Restart the app. Then check the [rules](#rules): all ten lines, matching quotes and commas, a unique `DisplayName`.
- **A part of the window looks empty, or some text is missing.** One of the colors in your file is not a valid code. Compare it with the example.
- **The app shows the Night theme.** The theme you picked could not be found or loaded. Pick another one in **Settings**.
- **Nothing helps.** Delete your file from the `Themes` folder and restart. The app works without it.

## Share your theme

Want your theme to be considered for the next release? 
[Open an issue](https://github.com/HardcoreMagazine/MusicWaffle/issues/new) on GitHub, paste the theme file into it and add a screenshot.
