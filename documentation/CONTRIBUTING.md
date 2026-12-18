# Contributing

These rules apply to every change, whether a person or a tool wrote it.
If a tool (LLM, assistant, agent) was involved, read [AGENTS.md](AGENTS.md) as well.

## Project

| Project | Purpose |
|---|---|
| `MusicWaffle.Core` | Backend: audio playback, database, diagnostics |
| `MusicWaffle.Desktop` | The application and its GUI. Ties the other parts together |
| `MusicWaffle.Localization` | JSON-based localization |
| `MusicWaffle.Plugins` | Infrastructure for user plugins. The plugins themselves live in a separate repository |

.NET 10, C#, Avalonia 12, CommunityToolkit.Mvvm. 
Linux first, Windows second. The macOS is not officially supported (yet).

## Rules

### Files

- One type per file: class, enum, interface, struct, record, delegate. The file is named after the type.
- No nested types. Exceptions: `Messages` and `AppSettings.*.cs`.
- File-scoped namespaces.
- UTF-8 with BOM, CRLF line endings.

### Code

- Braces on every `if`, `for`, `foreach`, `while`.
- `else { if }`, never `else if`.
- Private instance fields: `_camelCase`.
- Methods returning `Task` end name with `Async`. Event handlers and `[RelayCommand]` methods are the exception.
- No commented-out code. No unused members.
- TODO format: `//TODO: low|med|high: what and why`.
- Logging: `Log.Write(LogType.INFO|ERROR|CRIT|FATAL, $"[ClassName] what happened")`.
- Text the user can see should never be hard-coded. Add a key (`Area_Part_Name`) to the localization JSON, then use `{loc:Localize Key}` in XAML or `LocalizationManager.Instance["Key"]` in code.
- New NuGet packages beyond the main set require special approval.
- Nested methods (local functions) go at the bottom of the method, after the final `return`.

```csharp
  private int Count(string text)
  {
      var total = 0;
      foreach (var c in text)
      {
          if (IsCounted(c))
          {
              total++;
          }
      }
      
      return total;
      
      bool IsCounted(char c)
      {
          return !char.IsWhiteSpace(c);
      }
  }
```

### Member order

Inside a type, in this order:

| # | Members |
|---|---|
| 1 | Public properties: events and such |
| 2 | Public readonly properties |
| 3 | Public properties: everything else |
| 4 | Private `[ObservableProperty]` fields |
| 5 | Private readonly fields |
| 6 | Private fields: everything else |
| 7 | Constructors |
| 8 | `partial` methods: `On[x]Changed`, `On[x]Changing`, `[GeneratedRegex]` |
| 9 | Public methods |
| 10 | Private `[RelayCommand]` methods |
| 11 | Private methods |

- access modifiers: use either `public` or `private`, unless hard-required.
- Get-only and expression-bodied properties, `const` and `readonly` match "readonly" rules. `{ get; init; }` and `{ get; private set; }` match rule #3.
- Avalonia `XxxProperty` static fields match rule #2.
- Static constructors match rule #7.

## Changes

- Do only what the change needs. Do not restyle, reorder or rename code that is not part of it.
- A change that only moves code contains no other edits.
- Build before you submit.
- Explicitly state what you could not build / test / verify.
- Changing the plugin API means updating the plugin guides.

## Versioning

The application version is `Major.Minor.Patch`. 
It is set in `MusicWaffle.Desktop.csproj` (`AssemblyVersion` and `FileVersion`: the same number).

| Part | Meaning |
|---|---|
| Major | A capital upgrade: switching from BASS to FOSS libraries, a GUI rework. Only a major version may raise the plugin API version (`PluginAPI.Version`) |
| Minor | New features, minor GUI rework updates |
| Patch | Bug fixes, small improvements, the tiniest GUI updates (recolor a button, move it 2 px left) |

How the number changes:

| Change | New version |
|---|---|
| New bug fix | Patch + 1 |
| New feature | Minor + 1, patch is reset to 1 |
| Major change (e.g. a new audio backend) | Major + 1, minor is reset to 0, patch to 1. If the plugin API was reworked, the API version goes up too |

An update that holds a new feature and also bug fixes is best shipped as separate commits.

An update that contains no fixes/logical changes/visual changes does not increase version (e.g. source dir re-structuration, documentation updates).
