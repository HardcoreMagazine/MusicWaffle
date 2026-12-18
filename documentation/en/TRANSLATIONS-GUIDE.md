# Adding your language

A language is a text file with a list of texts. Each line holds one piece of text the app shows, for example a button name or a menu entry. You can change the existing languages or add your own. No programming is needed, only a text editor and some patience.

## Contents

- [Switching languages](#switching-languages)
- [Where language files are](#where-language-files-are)
- [Make your own language](#make-your-own-language)
- [How a line is built](#how-a-line-is-built)
- [Rules](#rules)
- [Menu shortcut letters](#menu-shortcut-letters)
- [A note on updates](#a-note-on-updates)
- [If something goes wrong](#if-something-goes-wrong)
- [Share your language](#share-your-language)

## Switching languages

Open **Settings** and pick a language in the language list, then click "Apply" button.

## Where language files are

| System | Folder |
|---|---|
| Windows | `%AppData%\MusicWaffle\Translations` |
| Linux | `~/.config/MusicWaffle/Translations` |

On Windows, type `%AppData%` into the address bar of File Explorer and press Enter, then open `MusicWaffle` and `Translations`.

Edit the files in this `Translations` folder. The app copies them here from its installation folder (for example `C:\MusicWaffle\Translations`) when it starts. Leave the files in the installation folder alone: you may not have permission to change them.

## Make your own language

1. Open the `Translations` folder from the table above.
2. Copy an existing language file, for example the English one, and rename the copy to the code of your language: `de.json` for German, `fr.json` for French, `pt-BR.json` for Brazilian Portuguese. The name is the language code, a dash and a country code if you need one, then `.json`. Use nothing else.
3. Open your copy in a plain text editor (Notepad, Nano, Kate, gedit). Do not use Word.
4. Translate the text on the right side of each line. Do not touch anything else: see [How a line is built](#how-a-line-is-built).
5. Save the file as **UTF-8** and restart the app. Languages are read only when the app starts.
6. Open **Settings** and pick your language. Its name in the list is made by the app from the file name, written in that language, for example "Deutsch (Deutschland)" for `de-DE.json`.

## How a line is built

Every line has two parts:
+ The **key** on the left is the name the app looks for (e.g. "Navigation_PlaylistExplorer").
+ The **value** on the right is the text the app shows (e.g. "Playlist Explorer").

```json
  "Navigation_PlaylistExplorer": "Playlist Explorer",
```

**The keys never change.** 
Not in any language.
The app finds each text by its key, so a changed key means the app cannot find the text. 
**Only the values are translated.**

Here is a part of an English file, and the same part in German. Only the text after the colon is different:

```json
  "DockMenu_Plugins": "_Plugins",
  "DockMenu_ManagePlugins": "_Manage plugins",

  "Navigation_All": "All",
  "Navigation_PlaylistExplorer": "Playlist Explorer",
```

```json
  "DockMenu_Plugins": "_Plugins",
  "DockMenu_ManagePlugins": "Plugins _verwalten",

  "Navigation_All": "Alle",
  "Navigation_PlaylistExplorer": "Playlist-Explorer",
```

The empty lines only separate the groups of texts, to make the file easier to read. Keep them.

## Rules

- Change only the text inside the quotes on the **right** side. Keep the key, the colon, the quotes and the comma.
- Keep every line, in the same order, and keep the empty lines between the groups. Do not add lines, do not remove lines and do not add comments.
- Every line ends with a comma, except the last line before the closing `}`.
- If a text should stay the same in your language, leave it as it is. Do not delete the line.
- The values are plain text. Nothing in them has a special meaning, except the `_` in the menu lines (see [Menu shortcut letters](#menu-shortcut-letters)).
- If you need a quote `"` inside a text, write it as `\"`.
- Keys are case-sensitive: `Navigation_All` and `navigation_all` are different.
- The file name must be the language code and nothing else. A file with a wrong name can stop all languages from showing up.
- Save with UTF-8 encoding, so that letters like `ä`, `ж` or `日` are shown correctly.


## Menu shortcut letters

The menu bar at the top of the window can be used with the keyboard. When the main window is in focus, press **Alt**, then the underlined letter. For example, Alt, then **F**, opens the **File** menu.

In the language file, the shortcut letter is marked by an underscore `_` in front of it. This is only used in the lines that start with `DockMenu_`. All the other lines have no underscores that you need to care about.

```json
  "DockMenu_File": "_File",
  "DockMenu_OpenLogsDirectory": "Open _Logs Folder",
  "DockMenu_OnlineHelp": "_Online Help",
```

**Shortcut letters are not required**, but it's a good practice. 

Follow these rules:

- One underscore per text, in front of the letter you want to use.
- Two entries of the same menu must not use the same letter. 
  That is why the underscore is in different places above: "Open Logs Folder" and "Online Help" both start with an O, so one of them uses another letter.
- The three menus at the top (**File**, **Tools**, **Help**) must also differ from each other.
- Choose letters that exist in your language's text, and prefer the first letter when it is free.

The menu has these entries. The keys are the left part of the lines:

| Menu | Key | Entry |
|---|---|---|
| File | `DockMenu_File` | The menu itself |
| | `DockMenu_AddFilesToLibrary` | Add Files to Library... |
| | `DockMenu_Refresh` | Refresh |
| | `DockMenu_Settings` | Settings |
| | `DockMenu_Exit` | Exit |
| Tools | `DockMenu_Tools` | The menu itself |
| | `DockMenu_ScanFoldersForNewFiles` | Scan Folders for New Files... |
| | `DockMenu_Plugins` | Plugins (a submenu) |
| | `DockMenu_ManagePlugins` | Manage plugins, inside the Plugins submenu |
| Help | `DockMenu_Help` | The menu itself |
| | `DockMenu_OpenLogsDirectory` | Open Logs Folder |
| | `DockMenu_OnlineHelp` | Online Help |
| | `DockMenu_About` | About |

Some entries may be greyed out (disabled) in the current version. 
Translate them anyway, so they are ready before the next app version is published.

Plugins may add their own entries to the **Plugins** submenu. 
Those texts come from the plugins, not from your language file.

## A note on updates

The app copies its language files into your `Translations` folder when it starts: 
a file is copied when it is missing, or when the app's own copy is newer than yours. 
So when you update the app, a changed language file that comes with the app can be replaced by the new version, and your edits will be lost.

A file for a language the app does not come with, like your own `de.json`, is never touched. 
If you want to improve a language that comes with the app, [send your changes to us](#share-your-language) instead of keeping them only on your computer.

When an update adds a new text, and your file does not yet have it - the app shows the text in English. 
To translate them, copy the new lines from the English file into yours.

## If something goes wrong

- **The language is not in the list.** Restart the app. Then check the file name: only the language code and `.json`.
- **A text is shown in square brackets, like `[Navigation_All]`.** The key of that line was changed in your file. Compare it with the original.
- **You pick your language and nothing changes.** The file has a typing mistake that the app could not read: usually a missing or extra comma, a missing quote, or a `"` inside a text that is not written as `\"`. The app writes the problem to the log. Compare your file with the original.
- **A shortcut letter does not work.** Check that the underscore is in front of the letter, and that no other entry of the same menu uses the same letter.
- **Nothing helps.** Delete your file from the `Translations` folder and restart. The app works without it.

## Share your language

Want your language to be included in the next release?
[Open an issue](https://github.com/HardcoreMagazine/MusicWaffle/issues/new) on GitHub and attach your language file in a zip.
 
