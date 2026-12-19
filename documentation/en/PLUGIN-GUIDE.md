# MusicWaffle plugin guide

The full guide writing plugins for MusicWaffle. 
This guide starts off where the [quick start](PLUGIN-QUICKSTART.md) ends: you have a plugin that loads, and now you want to know what it can do and how to do it.

**This guide covers plugin API version 1**. Every code sample in it was compiled against the real API.

**License**: a plugin is built against `MusicWaffle.Plugins`, which is licensed under AGPL-3, so every plugin must be licensed under AGPL-3 as well, without exceptions.

**How to read it**

- New to plugins: read [Part I. The basics](#part-i-the-basics) once, then keep [Part II. The API](#part-ii-the-api) as a reference.
- Looking for something specific: use the contents below.
- Something is wrong: go to [20. Troubleshooting](#20-troubleshooting).
- Prefer to learn from examples: [19. Recipes](#19-recipes) has three small, complete plugins.

## Contents

**[Part I. The basics](#part-i-the-basics)** — How a plugin is built, described and installed.

- [1. How plugins work](#1-how-plugins-work) — What a plugin is and how the application treats it.
- [2. The plugin.json file](#2-the-pluginjson-file) — Every field, the rules, and what happens when the file is wrong.
- [3. The plugin class](#3-the-plugin-class) — IPlugin, its two methods, timeouts and a clean shutdown.
- [4. Project setup and packaging](#4-project-setup-and-packaging) — The project file, libraries, folder layout, versions and how to share a plugin.

**[Part II. The API](#part-ii-the-api)** — What the context offers: one chapter for each service.

- [5. The context](#5-the-context) — IPluginContext: everything the application gives to a plugin.
- [6. Permissions](#6-permissions) — The eight permissions, what each one allows, and how to check them.
- [7. Menus](#7-menus) — Where items can go, what they can do, and how they behave.
- [8. The track editor](#8-the-track-editor) — Buttons that change what the user is editing, and checkboxes that pass a choice to the plugin.
- [9. The settings page](#9-the-settings-page) — A settings page without any UI code, and stored values.
- [10. Messages and questions](#10-messages-and-questions) — Three small windows for a message, a yes/no question and a text.
- [11. The library](#11-the-library) — Tracks, playlists and radio stations the application knows.
- [12. Track files](#12-track-files) — Reading and writing the tags, lyrics and pictures of audio files.
- [13. Playback and events](#13-playback-and-events) — State and control of the player, and the events it raises.
- [14. The queue](#14-the-queue) — Reading the queue and putting items into it.
- [15. Web requests](#15-web-requests) — Requests through the application: the rules, the limits and two examples.
- [16. Logging and texts](#16-logging-and-texts) — The application log, and how a plugin shows texts in the user's language.

**[Part III. In practice](#part-iii-in-practice)** — Threads and timing, statuses, three complete plugins, troubleshooting and a checklist.

- [17. Threading and timing](#17-threading-and-timing) — Where plugin code runs, what can overlap, and how to keep the application safe.
- [18. Statuses, failures and auto-disable](#18-statuses-failures-and-auto-disable) — What a plugin can be, what the user sees, and when the application switches a plugin off.
- [19. Recipes](#19-recipes) — Three complete plugins: a play log, a sleep timer and a genre filler.
- [20. Troubleshooting](#20-troubleshooting) — Symptoms, their causes and what to do, in tables.
- [21. Checklist](#21-checklist) — A list to go through before you give a plugin to someone.

**[Appendices](#appendices)** — The whole API on one page, and a plugin.json template.

- [A. API at a glance](#a-api-at-a-glance) — Every interface and data type of the API, without the explanations.
- [B. plugin.json template](#b-pluginjson-template) — A plugin.json with every field, and a note on each.

# Part I. The basics

Four short chapters: what a plugin is, how to describe it, what its main class does, and how to build and ship it.

## 1. How plugins work

*In this chapter:* [Where things live](#where-things-live) · [The user is in charge](#the-user-is-in-charge) · [Isolation](#isolation) · [What a plugin can and cannot do](#what-a-plugin-can-and-cannot-do)

A plugin is a folder with two kinds of files: a `plugin.json` that describes it and a .NET library that does the work. The application looks at the plugins folder when it starts, and the user decides which plugins run.

### Where things live

| What | Linux | Windows |
|---|---|---|
| Plugins folder, one subfolder per plugin | `~/.config/MusicWaffle/Plugins` | `%APPDATA%\MusicWaffle\Plugins` |
| Data folder of a plugin | `~/.config/MusicWaffle/PluginData/<id>` | `%APPDATA%\MusicWaffle\PluginData\<id>` |

On Linux the base is `$XDG_CONFIG_HOME` when it is set.

- Every subfolder of the plugins folder that has a `plugin.json` is a plugin. The name of the subfolder does not matter, the `id` inside `plugin.json` does.
- The application scans the plugins folder **once, at startup**. A plugin you add, remove or change is noticed after a restart.
- The data folder is created for you. It stays when the plugin or the application is updated. In code it is `context.DataFolder`.
- Settings > Plugins has a button that opens the plugins folder.

### The user is in charge

- A new plugin is off. The user ticks it in Settings > Plugins, after reading the permissions it asks for. The tick is remembered, and the plugin starts with the application from then on.
- Unticking stops the plugin at once. No restart is needed.
- Plugins start in the background while the application starts, so a slow plugin never delays the main window.

### Isolation

- Every plugin gets its own load context, with its own copies of its libraries. Two plugins can use different versions of the same library without getting in each other's way.
- One exception: what the application itself has is shared. That is the plugin API, and any library the application ships, as long as the application's copy is the same version or newer. This is why the reference to `MusicWaffle.Plugins.dll` must not be copied into the plugin ([The project file](#the-project-file)): a second copy would be a different type, and nothing would match.
- A stopped plugin is unloaded. That only works when nothing of it is still running. A thread, timer or task left behind keeps it alive, and it can do harm. See [The two methods](#the-two-methods).
- A plugin that is switched off and on again starts from scratch: a new instance, with static fields reset.

### What a plugin can and cannot do

A plugin can:

- add items to menus ([7. Menus](#7-menus)) and buttons and checkboxes to the track editor ([8. The track editor](#8-the-track-editor));
- have a settings page ([9. The settings page](#9-the-settings-page));
- show messages and questions ([10. Messages and questions](#10-messages-and-questions));
- read the library ([11. The library](#11-the-library)), and read and write track files ([12. Track files](#12-track-files));
- watch and control playback ([13. Playback and events](#13-playback-and-events)) and the queue ([14. The queue](#14-the-queue));
- take a copy of the part of a radio station that the player holds in memory ([The radio buffer](#the-radio-buffer));
- make web requests ([15. Web requests](#15-web-requests));
- keep files in its data folder.

A plugin cannot have windows, panels or controls of its own, and it cannot change how the application looks. It only reaches what the context offers ([5. The context](#5-the-context)).

A plugin is ordinary .NET code and runs with the rights of the user. Permissions ([6. Permissions](#6-permissions)) are an agreement between the plugin and the user, enforced by the API. They are not a sandbox, so install plugins only from authors you trust.

---

[↑ Contents](#contents) · [2. The plugin.json file >](#2-the-pluginjson-file)

## 2. The plugin.json file

*In this chapter:* [Fields](#fields) · [Rules of the file](#rules-of-the-file)

`plugin.json` sits directly in the plugin's folder and tells the application what the plugin is.

```json
{
  "id": "hello",
  "name": "Hello",
  "version": "1.0.0",
  "author": "Name",
  "description": "My plugin",
  "apiVersion": 1,
  "entry": "HelloPlugin.dll",
  "permissions": []
}
```

### Fields

| Field | Required | What it is |
|---|---|---|
| `id` | yes | The unique name of the plugin. 1 to 64 characters: lowercase letters, digits, `.`, `-` and `_`. A separator cannot be first, last, or follow another one. Never change it after release: the "enabled" tick and the data folder belong to it |
| `name` | yes | Shown in the Plugins tab |
| `version` | yes | Free text, shown to the user and sent in the User-Agent of web requests. `1.2.3` is the usual form |
| `author` | no | Shown to the user |
| `description` | no | One line about what the plugin does |
| `apiVersion` | yes | The plugin API the plugin was built for. Must be `1` |
| `minAppVersion` | no | The oldest application the plugin works with, written like `0.77.1`: two to four numbers separated by dots |
| `entry` | yes | The file name of the main library, ending in `.dll`, such as `MyPlugin.dll`. A name only, no folders |
| `platforms` | no | Where the plugin can run: `linux-x64`, `win-x64`, or just `linux` or `win`. Empty or missing means everywhere |
| `permissions` | no | What the plugin needs ([6. Permissions](#6-permissions)). Empty or missing means nothing |

### Rules of the file

- Names of fields are NOT case-sensitive. Comments (`//`) and trailing commas are allowed.
- Permissions are trimmed and lowercased, and a repeated one counts once.
- `apiVersion`, `minAppVersion` and `platforms` are checked before the plugin starts. A plugin that fails the check is **Incompatible** and is never started ([18. Statuses, failures and auto-disable](#18-statuses-failures-and-auto-disable)).
- A `plugin.json` that cannot be read, or has a missing or wrong field, is not a plugin at all. The folder is skipped, and the reason is written to the application log.
- When two folders have the same `id`, the first one in alphabetical order is used and the other is skipped, with a line in the log.

A template with every field is in [B. plugin.json template](#b-pluginjson-template).

---

[← 1. How plugins work](#1-how-plugins-work) · [↑ Contents](#contents) · [3. The plugin class >](#3-the-plugin-class)

## 3. The plugin class

*In this chapter:* [The two methods](#the-two-methods) · [A full skeleton](#a-full-skeleton) · [Start, stop, start again](#start-stop-start-again)

The entry library (the one named in `entry`) must contain **exactly one** public, non-abstract class that implements `IPlugin` and has a public parameterless constructor. The application finds it by itself. Other classes can be anything. Two public `IPlugin` classes are an error.

### The two methods

| Method | Called | Time allowed |
|---|---|---|
| `InitializeAsync(context, cancellationToken)` | once, when the plugin starts | 10 seconds. The token is cancelled when they run out |
| `ShutdownAsync()` | when the plugin stops | 5 seconds |

**InitializeAsync** is where you set things up: add menu items, editor buttons and checkboxes, declare the settings page, subscribe to events, read settings. Keep it quick. Slow work (a first download, a database scan) goes to a task of its own, so that `InitializeAsync` can return.

If `InitializeAsync` throws, or does not return in time, the plugin is **Faulted** and switched off ([18. Statuses, failures and auto-disable](#18-statuses-failures-and-auto-disable)).

**ShutdownAsync** is where you stop what you started: cancel tasks, close files, stop timers. After it returns, the plugin is unloaded. You do not remove menu items, editor buttons, editor checkboxes or event handlers yourself: the application does that, closes any window the plugin still has open, and saves its settings.

When the application exits, it waits for `ShutdownAsync` on the window's thread. 
A call to the API that has to touch the window (a message, a menu, the queue, a write that updates the tables) cannot run in the meantime. 
It hangs until the 5 seconds are over, and the window stays frozen for that time. So use `ShutdownAsync` only for your own cleanup. 
Unticking a plugin while the application runs is not affected.

`ShutdownAsync` is also called after an `InitializeAsync` that failed or timed out. Fields can still be `null` at that point, so write it with care.

Keep the constructor empty. Nothing of the context exists yet, and a constructor that throws makes the plugin Faulted with "The constructor failed".

### A full skeleton

A plugin that runs a background task and stops it cleanly:

```csharp
public sealed class LifecyclePlugin : IPlugin
{
    private readonly CancellationTokenSource _stop = new();
    private IPluginContext? _context;
    private Task? _worker;

    public Task InitializeAsync(IPluginContext context, CancellationToken cancellationToken)
    {
        _context = context;

        // quick work here (10 seconds at most); long work goes to a task of its own
        _worker = Task.Run(() => WorkAsync(_stop.Token));
        return Task.CompletedTask;
    }

    public async Task ShutdownAsync()
    {
        // 5 seconds at most; it is also called after an Initialize that failed, so every field can still be null
        _stop.Cancel();
        if (_worker != null)
        {
            await _worker.WaitAsync(TimeSpan.FromSeconds(3)).ConfigureAwait(false);
        }
    }

    private async Task WorkAsync(CancellationToken stop)
    {
        try
        {
            while (!stop.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromMinutes(1), stop);
                // ...
            }
        }
        catch (OperationCanceledException)
        {
            // the plugin is stopping
        }
        catch (Exception ex)
        {
            _context?.Log.Error("The worker stopped", ex);
        }
    }
}
```

### Start, stop, start again

1. The library is loaded in its own context. The class is found and created.
2. The context is made and `InitializeAsync` runs. The plugin is now **Running**.
3. When the user unticks the plugin, or the application exits, `ShutdownAsync` runs. Then the context is disposed: handlers, menu items, editor buttons and checkboxes go, open windows close, settings are saved. Then the library is unloaded.

The next start begins at step 1 with a new instance. Whatever must survive goes to settings ([9. The settings page](#9-the-settings-page)) or to the data folder.

---

[← 2. The plugin.json file](#2-the-pluginjson-file) · [↑ Contents](#contents) · [4. Project setup and packaging >](#4-project-setup-and-packaging)

## 4. Project setup and packaging

*In this chapter:* [The project file](#the-project-file) · [Libraries your plugin needs](#libraries-your-plugin-needs) · [Folder layout](#folder-layout) · [Versions](#versions) · [Sharing a plugin](#sharing-a-plugin)

### The project file

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <Reference Include="MusicWaffle.Plugins">
      <HintPath>lib/MusicWaffle.Plugins.dll</HintPath>
      <Private>false</Private>
    </Reference>
    <None Include="plugin.json" CopyToOutputDirectory="PreserveNewest" />
  </ItemGroup>

</Project>
```

- `net10.0` is the version the application runs on.
- The reference to `MusicWaffle.Plugins.dll` is for compiling only. `<Private>false</Private>` keeps it out of your output, because the application brings the real one.
- The `plugin.json` line copies the file next to your library, so the whole build output is the plugin folder.
- The name of the project is the name of the library, and it must match `entry` in `plugin.json`. A project called `HelloPlugin` gives `HelloPlugin.dll`.
- `MusicWaffle.Plugins.dll` comes with the application, or you build the `MusicWaffle.Plugins` project of the solution. Keep a copy in a `lib` folder of your project, and update it when you target a newer application.

### Libraries your plugin needs

- NuGet packages work as usual. The build writes their libraries and a `.deps.json` file to the output folder: ship them all.
- Do not ship a library the application already has. Its copy is the one that is used ([Isolation](#isolation)).
- A native library goes where `dotnet build` and `dotnet publish` put it, in `runtimes/<rid>/native`, or next to the entry library. Name the platforms in `plugin.json`.
- `dotnet publish -c Release -o publish` works as well. The `publish` folder is then the plugin folder.

### Folder layout

```
Plugins/
└── my-plugin/
    ├── plugin.json
    ├── MyPlugin.dll
    ├── MyPlugin.deps.json
    ├── SomeLibrary.dll
    └── Lang/
        ├── en.json
        └── de.json
```

The `Lang` folder is for translated texts ([16. Logging and texts](#16-logging-and-texts)). 
Add `<None Include="Lang/*.json" CopyToOutputDirectory="PreserveNewest" />` to the project file to have it copied.

`MyPlugin.deps.json` is there when the plugin has libraries of its own. 
A plugin without any dependencies/libraries will work without it.

### Versions

Three numbers matter, and they are not the same thing.

| Number | Whose | Meaning |
|---|---|---|
| `version` | yours | The version of your plugin. Free to choose |
| `apiVersion` | the application's | The plugin API your plugin was built for. It is NOT the application version. |
| `minAppVersion` | yours | The oldest application that has everything you use |

Inside one API version the contracts only grow: new services, members, permissions and menu slots appear, and nothing is changed or removed. So a plugin built today keeps working with later applications of the same API version. When you use something that was added later, set `minAppVersion`, and an older application will say so instead of failing in the middle of a call.

When a new API version arrives, rebuild against its `MusicWaffle.Plugins.dll` and change `apiVersion`. Plugins built for the old one are shown as Incompatible.

Never implement the interfaces of the API yourself (`IPluginContext` and the like). Only the application does, and that is how new members can be added without breaking plugins.

### Sharing a plugin

Build in Release mode (`dotnet build -c Release`): the output folder is the plugin folder. 
These lines in the first `PropertyGroup` of the project file keep it clean:

```xml
<!-- Release only: the debug info goes into the library, so there is no .pdb file to ship -->
<DebugType Condition="'$(Configuration)' == 'Release'">embedded</DebugType>
<!-- hides the folder of your project in the file paths of error messages; the line numbers stay -->
<PathMap Condition="'$(Configuration)' == 'Release'">$(MSBuildProjectDirectory)=MyPlugin</PathMap>
<!-- only for a plugin without libraries of its own: there is nothing for a .deps.json to describe -->
<GenerateDependencyFile>false</GenerateDependencyFile>
```

**IMPORTANT**: Use the name of your plugin instead of `MyPlugin` in `PathMap`.

- Zip the plugin folder, with the folder itself at the top of the zip, so that unzipping inside the plugins folder gives `my-plugin/plugin.json`. `dotnet publish -c Release -o out/my-plugin` writes the build into a folder with that name.
- Do not include `MusicWaffle.Plugins.dll` and do not include `.pdb` files you do not need.
- Tell users to close the application before copying. On Windows a running plugin's files are locked, and a change is only noticed at the next start anyway.
- After copying: start the application, open Settings > Plugins, read the permissions, tick the plugin.

---

[← 3. The plugin class](#3-the-plugin-class) · [↑ Contents](#contents) · [5. The context >](#5-the-context)

# Part II. The API

One chapter for each thing a plugin can use. They can be read in any order, so use them as a reference.

## 5. The context

`InitializeAsync` receives an `IPluginContext`. It is the plugin's only door to the application, and every plugin gets its own. Keep it in a field.

| Member | What it gives | Permission |
|---|---|---|
| `Info` | `ID`, `Name`, `Version`, `Author`, `Description`, as written in `plugin.json` | none |
| `PluginFolder` | The plugin's own folder (read-only for the plugin): put definition files and texts here | none |
| `DataFolder` | A folder for settings, caches and databases. It exists and stays between updates | none |
| `Language` | The language of the application: `en-001` (the English that comes with it), `de-DE` and so on | none |
| `LanguageChanged` | Event, raised when the language changes ([16. Logging and texts](#16-logging-and-texts)) | none |
| `Permissions` | The permissions the plugin has, as a set of names ([6. Permissions](#6-permissions)) | none |
| `Log` | The application log ([The log](#the-log)) | none |
| `Settings` | Stored values and the settings page ([9. The settings page](#9-the-settings-page)) | none |
| `Menu` | Menu items ([7. Menus](#7-menus)) | none |
| `Editor` | Buttons and checkboxes of the track editor ([8. The track editor](#8-the-track-editor)) | none |
| `UI` | Messages and questions ([10. Messages and questions](#10-messages-and-questions)) | none |
| `HTTP` | Web requests ([15. Web requests](#15-web-requests)) | `network` |
| `Library` | Tracks, playlists and radio stations ([11. The library](#11-the-library)) | `library.read` |
| `Tracks` | Read and write track files ([12. Track files](#12-track-files)) | `tracks.read`, `tracks.write` |
| `Playback` | State and control of playback ([13. Playback and events](#13-playback-and-events)) | `playback.read`, `playback.control` |
| `Events` | Playback and library events ([Events](#events)) | `playback.read` |
| `Queue` | The queue ([14. The queue](#14-the-queue)) | `playback.read`, `queue.control` |
| `Radio` | The part of the radio station that is held in memory ([The radio buffer](#the-radio-buffer)) | `radio.buffer` |

Every service always exists. When the plugin has no permission for a call, that call throws `PluginPermissionException` ([6. Permissions](#6-permissions)). Reading the property is fine.

---

[← 4. Project setup and packaging](#4-project-setup-and-packaging) · [↑ Contents](#contents) · [6. Permissions >](#6-permissions)

## 6. Permissions

*In this chapter:* [The list](#the-list) · [Rules for permissions](#rules-for-permissions)

A permission is a word in the `permissions` list of `plugin.json`. The user sees the list in Settings > Plugins before ticking the plugin, so ask only for what you really use.

### The list

| Permission | Allows |
|---|---|
| `network` | Web requests: `HTTP.GetAsync` and `HTTP.SendAsync`. Addresses of the local network are included |
| `library.read` | Everything in `Library`: tracks, playlists, radio stations |
| `tracks.read` | `Tracks.ReadAsync`, `ReadPicturesAsync`, and the three lyrics preview calls |
| `tracks.write` | `Tracks.WriteAsync`: tags, lyrics, pictures, rating and favorite flag of track files |
| `playback.read` | The state of playback (`Playback.State`, `Position`, `Volume`, `IsMuted`, `ActiveItem`, `ActiveTrack`), all `Events`, and reading the queue (`Queue.GetItemsAsync`, `GetActiveIndexAsync`) |
| `playback.control` | Play, pause, stop, seek, volume, mute, previous, next |
| `queue.control` | Changing the queue: `PlayNowAsync`, `AddNextAsync`, `AddLastAsync`, `PlayAsync` |
| `radio.buffer` | `Radio.BufferedSeconds` and `Radio.GetClipAsync`: the length of the part of the radio station that is held in memory, and a copy of it as MP3 |

No permission is needed for `Settings`, `Menu`, `Editor`, `UI` and `Log`.

### Rules for permissions

- Names are written in lowercase, as above. `plugin.json` is forgiving ("Network" is read as `network`), but write them right.
- A name the application does not know makes the plugin **Incompatible**, with "Needs a newer application". That is on purpose, so that a plugin made for a newer application is not half-started. It also means a typo in a name stops your plugin.
- A call without its permission throws `PluginPermissionException`. Its `Permission` property names the missing one. In a menu action the exception is written to the log. In `InitializeAsync` it makes the plugin Faulted. Subscribing to an event needs the permission as well, at the moment of `+=`.
- `context.Permissions` lists what was granted. Use it when a feature is optional:

```csharp
if (context.Permissions.Contains(PluginPermission.Network))
{
    await context.HTTP.GetAsync("https://api.example.org/");
}

try
{
    await context.Tracks.WriteAsync("/music/a.mp3", new MusicWaffle.Plugins.Models.TrackChanges { Genre = "Rock" });
}
catch (PluginPermissionException ex)
{
    // "tracks.write" is not listed in plugin.json
    context.Log.Error($"Missing permission: {ex.Permission}");
}
```

---

[← 5. The context](#5-the-context) · [↑ Contents](#contents) · [7. Menus >](#7-menus)

## 7. Menus

*In this chapter:* [Slots](#slots) · [The item](#the-item) · [An item for tracks](#an-item-for-tracks) · [Several rows at once](#several-rows-at-once) · [Submenus](#submenus) · [Items that change](#items-that-change) · [Adding and removing](#adding-and-removing)

Menu items are the main way for a plugin to be used. You describe an item, the application shows it where you said and calls you back on a click. No permission is needed.

### Slots

`MenuSlot` says where an item goes.

| Slot | Where | `menu.Items` holds |
|---|---|---|
| `TrackTable` | Right-click on a track in a table | The row, or all selected rows |
| `TrackAutoTag` | The Auto-Tag submenu of a track. The submenu belongs to the application, you add items to it | The row, or the selected rows that can be edited |
| `StationTable` | Right-click on a radio station | The row, or all selected rows |
| `PlaylistTable` | Right-click on a playlist | The row, or all selected rows |
| `Queue` | Right-click on an entry of the queue | The entry, or all selected entries |
| `PlaybackProgress` | Right-click on the progress bar of the player | The active item |
| `Lyrics` | Right-click on the lyrics of the active item (not while they are edited) | The active item |
| `PluginsMenu` | Tools > Plugins: commands that are not about an item | Nothing |

A place that has no item of a running plugin looks as if there were no plugin menu at all.

### The item

An item is a `MenuItemDescriptor`.

| Property | What it does |
|---|---|
| `ID` | Required. Unique inside the plugin, all slots together |
| `Text` | Required. Shown as it is. You translate it ([16. Logging and texts](#16-logging-and-texts)) |
| `Execute` | Called on a click, on a thread pool thread. Required, unless the item has `Children` |
| `GetText` | Gives the text at the moment the menu opens, in place of `Text`. For items that change ("Start recording", "Stop recording") |
| `IsVisible` | Asked every time the menu opens. `null` means always shown |
| `IsEnabled` | Asked every time the menu opens. `null` means always enabled |
| `Order` | Lowest first. Items with the same order stay in the order they were added |
| `AllowMultiple` | Whether the item works with several rows at once ([Several rows at once](#several-rows-at-once)) |
| `Children` | A submenu, one level deep. Children need no `Order` and have no children of their own |

Every callback gets a `MenuContext`: `Slot` (where the menu was opened), `Items` and `Tracks` (what it was opened on, see [Slots](#slots) and [Several rows at once](#several-rows-at-once)).

`GetText`, `IsVisible` and `IsEnabled` run when the menu opens, so keep them quick. No file access, no web requests, no waiting. Read a field and answer. If one of them throws, the error is logged and the application falls back: `GetText` to `Text`, `IsVisible` to hidden, `IsEnabled` to disabled.

An exception in `Execute` is logged, nothing more. Catch what you can handle yourself, and tell the user ([10. Messages and questions](#10-messages-and-questions)) when it matters.

### An item for tracks

```csharp
context.Menu.Add(MenuSlot.TrackTable, new MenuItemDescriptor
{
    ID = "count-minutes",
    Text = "Total length",
    AllowMultiple = true,
    Execute = menu =>
    {
        var minutes = menu.Tracks.Sum(x => x.Duration) / 60;
        return context.UI.ShowMessageAsync("Total length", $"{minutes:0.#} minutes");
    }
});
```

### Several rows at once

When the user selects several rows of a table or of the queue and right-clicks, an item without `AllowMultiple = true` is **not shown**. It is easy to forget, and then the item "disappears" when more than one row is selected.

With `AllowMultiple = true`, `menu.Items` and `menu.Tracks` hold every selected row, in the order shown on screen. `Items` has every row as a `MediaItemInfo`. `Tracks` has the library data of those rows that are tracks, so it is empty for stations and playlists.

Do one pass over all rows, and show **one** message at the end, not one per row. A failure on one row should not stop the others ([Quick tag](#quick-tag) does it that way).

### Submenus

```csharp
context.Menu.Add(MenuSlot.PluginsMenu, new MenuItemDescriptor
{
    ID = "tools",
    Text = "My tools",
    Children =
    [
        new MenuItemDescriptor { ID = "tools.one", Text = "First", Execute = _ => Task.CompletedTask },
        new MenuItemDescriptor { ID = "tools.two", Text = "Second", Execute = _ => Task.CompletedTask }
    ]
});
```

### Items that change

```csharp
var recording = false;
context.Menu.Add(MenuSlot.PluginsMenu, new MenuItemDescriptor
{
    ID = "record",
    Text = "Record",
    GetText = _ => recording ? "Stop recording" : "Start recording",
    IsEnabled = _ => context.Playback.State == PlaybackState.Playing,
    Execute = _ =>
    {
        recording = !recording;
        return Task.CompletedTask;
    }
});
```

This one reads the state of playback, so its plugin needs `playback.read`. Without it, `IsEnabled` throws and the item stays disabled.

### Adding and removing

`Add` throws `ArgumentException` for an item without an `ID` or text, with neither `Execute` nor `Children`, with children that have children, or with an `ID` that is used already. It throws `ObjectDisposedException` when the plugin is already stopping.

```csharp
context.Menu.Remove("record");
```

`Remove` does nothing when the item does not exist. You never need to remove items on shutdown: they go away when the plugin stops.

---

[← 6. Permissions](#6-permissions) · [↑ Contents](#contents) · [8. The track editor >](#8-the-track-editor)

## 8. The track editor

*In this chapter:* [The button](#the-button) · [The draft](#the-draft) · [The checkbox](#the-checkbox)

The track editor has three tabs a plugin can put buttons and checkboxes on: `Properties` (the tags), `Lyrics` and `CoverArt` (the pictures). No permission is needed.

An editor button is **not** a menu item. A menu item changes the file. An editor button changes the **draft**, which is what the user sees in the editor right now, typed changes included. Nothing is written until the user presses Apply, or moves to another track. It is treated like text the user typed by hand, so the user keeps control.

An editor checkbox is for a choice that is not a tag, for example "leave this track alone". The plugin hears the choice when the user applies the changes ([The checkbox](#the-checkbox)).

### The button

An `EditorActionDescriptor` has these properties.

| Property | What it does |
|---|---|
| `ID` | Required. Unique inside the plugin, among all its editor buttons and checkboxes, on every tab |
| `Text` | Required. Shown as it is. There is no `GetText`: to change it, remove the button and add it again |
| `Execute` | Required. Called on a click. The button stays disabled until the task ends |
| `IsVisible`, `IsEnabled` | Asked every time the editor shows a track. Keep them quick. If one throws, the button is hidden or disabled |
| `Order` | Lowest first |

The action gets an `EditorContext`:

- `Slot`, the tab.
- `Track`, the `TrackInfo` as it was when the editor showed it, before the user's changes. Use `Session` for what the user has now.
- `Session`, the `IEditorSession`.

### The draft

| Member | What it does |
|---|---|
| `GetFieldAsync(field)` | The text of a field as it is in the editor now |
| `SetFieldAsync(field, value)` | Puts a text into the editor |
| `GetPictureAsync(type)` | The picture of a type as it is in the editor now, `null` if there is none |
| `SetPictureAsync(type, bytes)` | Puts a picture (JPEG or PNG) into the editor. `null` removes it |

`EditorField` names the fields: `Title`, `Artist`, `Album`, `AlbumArtist`, `Publisher`, `Composer`, `Conductor`, `Genre`, `Comment`, `Number`, `NumberOfTotal`, `Year`, `UnsyncedLyrics` and `SyncedLyrics`.

Every call on the session throws `InvalidOperationException` once the editor has moved to another track or closed. A button that works for a while (a web request, say) should expect that, and stop quietly.

```csharp
context.Editor.AddAction(EditorSlot.Properties, new EditorActionDescriptor
{
    ID = "title-case",
    Text = "Title Case",
    IsEnabled = editor => editor.Track.Title.Length > 0,
    Execute = async editor =>
    {
        // the draft: what the user sees in the editor now, typed changes included
        var title = await editor.Session.GetFieldAsync(EditorField.Title) ?? string.Empty;
        var words = title.Split(' ').Select(x => x.Length > 0 ? char.ToUpper(x[0]) + x[1..].ToLower() : x);
        await editor.Session.SetFieldAsync(EditorField.Title, string.Join(' ', words));
    }
});
```

Pictures work the same way, with `PictureType`:

```csharp
public static async Task CopyFrontToBackAsync(EditorContext editor)
{
    var front = await editor.Session.GetPictureAsync(PictureType.Front);
    if (front != null)
    {
        await editor.Session.SetPictureAsync(PictureType.Back, front);
    }
}
```

### The checkbox

An `EditorToggleDescriptor` puts a checkbox on a tab. Clicking it changes nothing yet: the plugin hears the choice of the user when the editor applies its changes (the Apply button, Previous or Next), after the track was written. If the user cancels, the choice is dropped and the plugin hears nothing.

| Property | What it does |
|---|---|
| `ID` | Required. Unique inside the plugin, among all its editor buttons and checkboxes, on every tab |
| `Text` | Required. Shown as it is. There is no `GetText`: to change it, remove the checkbox and add it again |
| `GetValue` | Required. The state the checkbox starts with. Asked every time the editor shows a track |
| `Apply` | Required. Called with the state the user chose, and only if it differs from what `GetValue` said |
| `IsVisible`, `IsEnabled` | Asked every time the editor shows a track |
| `Order` | Lowest first, then in the order they were added |

`GetValue`, `IsVisible` and `IsEnabled` must be quick. If `IsVisible` throws, the checkbox is hidden. If `IsEnabled` throws, it is disabled. If `GetValue` throws, it is hidden too, because its state is not known.

`GetValue`, `IsVisible`, `IsEnabled` and `Apply` get the same `EditorContext` as a button. `Apply` gets the state the user chose as well.

```csharp
context.Editor.AddToggle(EditorSlot.Properties, new EditorToggleDescriptor
{
    ID = "leave-alone",
    Text = "Leave this track alone",
    // the state the box starts with: asked every time the editor shows a track
    GetValue = editor => context.Settings.Get(editor.Track.Location, false),
    // the choice of the user: called once the track is applied, and only when it differs from GetValue
    Apply = (editor, value) =>
    {
        if (value)
        {
            context.Settings.Set(editor.Track.Location, true);
        }
        else
        {
            context.Settings.Remove(editor.Track.Location);
        }
        return Task.CompletedTask;
    }
});
```

Here the plugin keeps the choice in its settings, under the location of the file, and `GetValue` reads it from there.

- Only the checkboxes the user changed are called. Checkboxes changed together are applied at the same time.
- `Apply` runs on a thread pool thread, after the track was written. The Apply button closes the editor, and Previous and Next show another track, so do not use `Session` there. `Track` is still the track as the editor showed it: `Track.Location` tells which file it was.
- If only checkboxes changed, the file is not written, and `Apply` is called at once. If writing the file fails, `Apply` is not called.
- A disabled checkbox keeps its state, and `Apply` is never called for it.
- `GetValue` is asked again the next time the editor shows the track, so it must report what `Apply` stored. Otherwise the checkbox shows the old state again.
- An exception in `Apply` is logged, nothing more.
- `AddToggle` throws `ArgumentException` for a missing `ID`, `Text`, `GetValue` or `Apply`, and when the plugin has a button or a checkbox with the same `ID` already. `RemoveToggle(id)` does nothing when there is no such checkbox.
- Like buttons, checkboxes go away when the plugin stops. You never remove them on shutdown.

---

[← 7. Menus](#7-menus) · [↑ Contents](#contents) · [9. The settings page >](#9-the-settings-page)

## 9. The settings page

*In this chapter:* [Describing the page](#describing-the-page) · [Reading and writing values](#reading-and-writing-values)

A plugin gets a place in Settings > Plugins for its own options, and a store for values. You describe the page, the application draws it. No permission is needed.

### Describing the page

Call `Settings.SetPage` with a `SettingsPage`. You can call it again whenever the page should change, for example after a language change. `SetPage(null)` removes the page.

```csharp
context.Settings.SetPage(new SettingsPage
{
    Items =
    [
        new HeadingSetting { Label = "Search" },
        new ToggleSetting { Key = "auto", Label = "Search automatically", Default = true },
        new TextSetting { Key = "name", Label = "Nickname", Placeholder = "optional" },
        new TextSetting { Key = "token", Label = "Access key", IsSecret = true },
        new FolderSetting { Key = "folder", Label = "Folder for the files" },
        new NumberSetting { Key = "limit", Label = "Results", Default = 10, Minimum = 1, Maximum = 50 },
        new ChoiceSetting
        {
            Key = "quality",
            Label = "Quality",
            Default = "high",
            Choices =
            [
                new SettingChoice { Value = "low", Label = "Low" },
                new SettingChoice { Value = "high", Label = "High" }
            ]
        },
        new ButtonSetting
        {
            Label = "Clear the cache",
            Description = "Removes the files the plugin keeps",
            Execute = () => Task.CompletedTask
        }
    ]
});
```

| Item | What it is | Stores |
|---|---|---|
| `HeadingSetting` | A heading to group items. It has no key | nothing |
| `ToggleSetting` | A check box | `bool` |
| `TextSetting` | A text box. `Placeholder` is the hint, `IsSecret` hides the typing | `string` |
| `FolderSetting` | A text box with a **Browse** button that opens the folder dialog of the application. `Placeholder` is the hint | `string` (the path) |
| `NumberSetting` | A number, with `Minimum`, `Maximum`, `Step` and `Decimals` (digits after the point) | `double` |
| `ChoiceSetting` | A drop-down. Each `SettingChoice` has a `Value` and a `Label` | `string` (the value) |
| `ButtonSetting` | A button. `Execute` runs on a thread pool thread, a failure is logged | nothing |

Every item has a `Label` and an optional `Description`, the smaller text under it. A change made on the page is stored at once: there is no Apply button. `SetPage` throws `ArgumentException` for an item without a label, a key that is empty or used twice, a choice list with no choices, and a button with no action.

`Default` is what the control shows until the user changes it. `Settings.Get` does not know it, so pass the same default to `Get`, or the plugin and the user will see different values.

`IsSecret` only hides the typing. The value is stored as plain text in the settings file, so do not treat it as protection.

`FolderSetting` saves the user from typing a path. The path is not checked: the user may type anything, or empty the box. Check it before you use it (`Path.IsPathFullyQualified`), and create the folder when you need it.

The page is shown while the plugin is running. A plugin that is not running has no page.

### Reading and writing values

```csharp
var auto = context.Settings.Get("auto", true);
var limit = (int)context.Settings.Get("limit", 10d);

context.Settings.Changed += key =>
{
    if (key == "auto")
    {
        context.Log.Info($"Search automatically is now {context.Settings.Get("auto", true)}");
    }
};

context.Settings.Set("last-run", DateTime.UtcNow);
context.Settings.Remove("last-run");
```

- `Get<T>(key, default)` gives the default when the key is missing, or holds something that does not fit `T`.
- A number from a `NumberSetting` is a `double`: ask for `Get("limit", 10d)` and convert.
- `Set` accepts anything that can be written as JSON. Setting the same value again changes nothing.
- `Changed` is raised for the changes the user makes on the page and for your own `Set` and `Remove`. It runs on a thread pool thread, in order, one at a time.
- The values live in `settings.json` in the data folder. A change is saved half a second later (changes made within that time are written together), and when the plugin stops. A plugin that stores nothing leaves no file. A file that cannot be read is replaced by defaults.

---

[← 8. The track editor](#8-the-track-editor) · [↑ Contents](#contents) · [10. Messages and questions >](#10-messages-and-questions)

## 10. Messages and questions

A plugin has no windows of its own, but it can ask the application to show three kinds of small window. No permission is needed.

| Call | Shows | Gives back |
|---|---|---|
| `ShowMessageAsync(title, message)` | A message with one button | Nothing. The task ends when the window is closed |
| `ConfirmAsync(title, message, yes, no)` | A question with two buttons | `true` for yes. The texts of the buttons are optional, the application has its own |
| `PromptAsync(title, message, defaultValue)` | A question with a text box | The text, or `null` when the user cancelled |

```csharp
public static async Task AskAsync(IPluginContext context)
{
    await context.UI.ShowMessageAsync("Done", "All files were processed");

    if (await context.UI.ConfirmAsync("Clear the cache", "Delete the files the plugin keeps?", yes: "Delete", no: "Keep"))
    {
        // the user chose "Delete"
    }

    var name = await context.UI.PromptAsync("Profile", "Name of the new profile", "default");
    if (name == null)
    {
        return; // the user cancelled
    }
}
```

- Texts are shown as they are. Translate them ([16. Logging and texts](#16-logging-and-texts)).
- The windows belong to the main window of the application.
- Only one window is open at a time for the whole application, all plugins together. The next one waits for the previous to close.
- When the plugin is stopped, its open windows are closed.
- A window is for something the user must see or answer: a result, a question, a failure that matters. Do not use it for progress, and show one message for a whole job, not one per file.

---

[← 9. The settings page](#9-the-settings-page) · [↑ Contents](#contents) · [11. The library >](#11-the-library)

## 11. The library

The library is what the application has found on disk and stored in its database. Permission: `library.read`.

The answers come from the database. No file is opened, so they are quick. They are as old as the last scan of the file: for what is in the file right now, use `Tracks.ReadAsync` ([Reading](#reading)).

| Call | Gives |
|---|---|
| `GetTracksAsync()` | Every track of the library. On a big library that is a lot, so prefer the ones below |
| `GetFavoriteTracksAsync()` | The favorites |
| `GetRecentlyPlayedAsync(count = 50)` | Last played |
| `GetRecentlyAddedAsync(count = 50)` | Last added |
| `GetRecentlyModifiedAsync(count = 50)` | Last changed |
| `GetMostPlayedAsync(count = 25)` | Most played |
| `FindTracksAsync(locations)` | The tracks with these file paths. A file the library does not know is left out |
| `GetTrackAsync(location)` | One track, or `null` when the library does not know the file |
| `GetPlaylistsAsync()` | The playlists of the playlists folder, with their entries |
| `GetRadioStationsAsync()` | The radio stations |

The four calls with a `count` give at most that many tracks. The count is kept between 1 and 1000: a smaller number is treated as 1, a larger one as 1000.

Every call accepts an optional `CancellationToken`.

```csharp
public static async Task ReadAsync(IPluginContext context)
{
    var favorites = await context.Library.GetFavoriteTracksAsync();
    var recent = await context.Library.GetRecentlyPlayedAsync(20);
    var known = await context.Library.FindTracksAsync(["/music/a.mp3", "/music/b.mp3"]);
    var one = await context.Library.GetTrackAsync("/music/a.mp3"); // null: not in the library

    foreach (var playlist in await context.Library.GetPlaylistsAsync())
    {
        context.Log.Info($"{playlist.Title}: {playlist.Entries.Count} entries");
    }

    _ = (favorites, recent, known, one);
}
```

### What a track looks like

A `TrackInfo` is a snapshot: it does not follow later changes. Its text values are as they are in the tags, and an empty text means there is no tag.

| Group | Properties |
|---|---|
| Identity | `Location` (the full path, and the key for everything), `FileName` |
| Tags | `Title`, `Artist`, `Album`, `AlbumArtist`, `Publisher`, `Composer`, `Conductor`, `Genre`, `Comment`, `Number`, `NumberOfTotal`, `Year` |
| Lyrics | `HasLyrics`: the file has lyrics of any kind |
| Audio | `Duration` (seconds), `Codec`, `SampleRate`, `Bitrate`, `BitrateMode`, `Encoder`, `ChannelMode`, `Size` (bytes) |
| Dates | `DateCreated`, `DateModified`, `AddedAt`, `LastPlayedAt` |
| Use | `TrackRating` and `AlbumRating` (0 to 5), `IsFavorite`, `PlayCount` |

A `PlaylistInfo` has `Location`, `Title` and `Entries`, a list of `MediaItemInfo`. A `RadioStationInfo` has `ID`, `Location` (the address of the stream), `Title` and `Genre`.

`MediaItemInfo` is the common shape of anything that can be listed or played. It has `Kind` (`Track`, `RadioStation` or `Playlist`), `Location` (a file path, or the address of a stream), `Title`, `SubTitle` (the artist of a track, the genre of a station) and `Duration`, where 0 means unknown or a live stream.

---

[← 10. Messages and questions](#10-messages-and-questions) · [↑ Contents](#contents) · [12. Track files >](#12-track-files)

## 12. Track files

*In this chapter:* [Reading](#reading) · [Writing](#writing) · [Pictures](#pictures) · [Synced lyrics](#synced-lyrics) · [Lyrics preview](#lyrics-preview)

`Tracks` works with the files themselves, not with the library. Reading needs `tracks.read`, writing needs `tracks.write`.

### Reading

`ReadAsync(location)` reads the file and gives `TrackDetails`: `Info` (a `TrackInfo` made from the file), `UnsyncedLyrics` (plain lyrics) and `SyncedLyrics` (LRC text). A lyrics value is `null` when the file has none. The whole call gives `null` when the file does not exist or cannot be read.

`ReadPicturesAsync(location)` gives the pictures of the file, one per type. Each `TrackPicture` has the `Type` and the image `Data` as it is stored (JPEG or PNG).

```csharp
public static async Task ReadAsync(IPluginContext context, string location)
{
    var details = await context.Tracks.ReadAsync(location);
    if (details == null)
    {
        return; // the file is gone or can not be read
    }

    context.Log.Info($"{details.Info.Title}: plain lyrics {(details.UnsyncedLyrics != null ? "yes" : "no")}");

    foreach (var picture in await context.Tracks.ReadPicturesAsync(location))
    {
        context.Log.Info($"{picture.Type}: {picture.Data.Length} bytes");
    }
}
```

### Writing

`WriteAsync(location, changes)` takes a `TrackChanges`. The rules are simple:

- A property that is `null` stays as it is.
- A text that is empty **removes** the tag.
- `Number`, `NumberOfTotal` and `Year` must be whole numbers, such as `"7"`. Any other text is not written.
- `TrackRating` is 0 to 5. `IsFavorite` is a flag. The library keeps both, not the file, so they are saved only for a track the library knows.

```csharp
public static Task WriteAsync(IPluginContext context, string location)
{
    // only what is set is changed; an empty text removes the tag
    return context.Tracks.WriteAsync(location, new TrackChanges
    {
        Genre = "Rock",
        Comment = string.Empty,
        TrackRating = 5,
        IsFavorite = true
    });
}
```

What the call does:

- The file is written, and the library too when it knows the file. Then the application is told, so tables, queue and lyrics view show the change.
- A track that is playing is released for the write and carries on afterwards.
- Writes of all plugins run one after another.
- It throws when the file does not exist or cannot be written, and then nothing is changed.
- There is no batch call. To change many files, call it once per file, and catch the errors one by one.

### Pictures

`TrackChanges.Pictures` maps a `PictureType` to a new picture (JPEG or PNG) or to `null`. A picture is added or replaced, `null` removes it, and types that are not listed are not touched.

```csharp
public static Task SetCoverAsync(IPluginContext context, string location, byte[] jpeg)
{
    return context.Tracks.WriteAsync(location, new TrackChanges
    {
        Pictures = new Dictionary<PictureType, byte[]?>
        {
            [PictureType.Front] = jpeg,  // added or replaced
            [PictureType.Back] = null    // removed
        }
    });
}
```

### Synced lyrics

Synced lyrics are LRC text: one line per phrase, written `[mm:ss.fff] text`. The short form `[mm:ss.ff]` is read as well. An empty text removes them.

```csharp
public static Task WriteSyncedAsync(IPluginContext context, string location)
{
    return context.Tracks.WriteAsync(location, new TrackChanges
    {
        SyncedLyrics = "[00:12.500] First line\n[00:17.000] Second line"
    });
}
```

### Lyrics preview

A plugin that finds lyrics can **show** them instead of writing them. The text appears in the lyrics view of the active track, and the user can write it into the file from there. Nothing is changed on disk until they do.

```csharp
public static async Task ShowLyricsAsync(IPluginContext context, TrackInfo track, string text)
{
    // shown in the lyrics view, not written: the user decides. Only for the active track that has no lyrics of its own
    if (!await context.Tracks.SetLyricsPreviewAsync(track.Location, text))
    {
        context.Log.Info("The text was not shown (not the active track, or it has lyrics already)");
    }
}
```

- It works for the active track only, and only when that track has no plain lyrics of its own.
- An empty text is not shown. `false` means "not shown", and the reason is not told.
- `IsLyricsPreviewAsync(location)` asks if the track shows a preview. `ClearLyricsPreviewAsync(location)` takes it back out.
- These three calls need `tracks.read`, not `tracks.write`.

---

[← 11. The library](#11-the-library) · [↑ Contents](#contents) · [13. Playback and events >](#13-playback-and-events)

## 13. Playback and events

*In this chapter:* [State and control](#state-and-control) · [Events](#events) · [The radio buffer](#the-radio-buffer)

### State and control

Reading needs `playback.read`, control needs `playback.control`.

| Member | What it is |
|---|---|
| `ActiveItem` | The item that is selected for playback, as `MediaItemInfo`. `null` when there is none |
| `ActiveTrack` | The library data of the active item when it is a track |
| `State` | `Stopped`, `Playing` or `Paused` (not playing, position not at the start) |
| `Position` | Seconds. For a station: 0 at the live edge, below 0 for the seconds behind it |
| `Volume` | 0 to 100 |
| `IsMuted` | Mute flag |
| `PlayAsync()` | Starts or resumes the active item |
| `PauseAsync()`, `StopAsync()` | Pause, or stop and go back to the start |
| `SeekAsync(seconds)` | Moves inside the item. For a station: inside the part that is held in memory, as seconds from the live edge (0 is the live edge, minus the length that is held is the oldest part) |
| `SetVolumeAsync(volume)`, `SetMutedAsync(muted)` | Volume and mute |
| `PreviousAsync()`, `NextAsync()` | Like the buttons of the player |

```csharp
public static async Task ControlAsync(IPluginContext context)
{
    if (context.Playback.State == PlaybackState.Playing)
    {
        await context.Playback.PauseAsync();
    }

    await context.Playback.SeekAsync(90);        // seconds
    await context.Playback.SetVolumeAsync(40);   // 0-100
    await context.Playback.NextAsync();
}
```

### Events

Subscribing needs `playback.read`, and it throws at the moment of `+=` when the permission is missing.

| Event | Raised when |
|---|---|
| `ActiveItemChanged(item)` | The queue has another active item. `null` means there is none. Only for items that can be played |
| `PlaybackStateChanged(state)` | The player starts, pauses or stops |
| `ItemEnded(item)` | A track **played to its end**. A skip is not an end, and a stream never ends |
| `TrackChanged(track)` | Something changed in a track: tags, lyrics, pictures, rating, favorite flag, play count, last played time |
| `QueueChanged()` | Items were added, removed or moved |

```csharp
context.Events.ActiveItemChanged += item =>
    context.Log.Info(item == null ? "Nothing to play" : $"Now: {item.Title}");

context.Events.PlaybackStateChanged += state =>
    context.Log.Info($"State: {state}");

context.Events.ItemEnded += item =>
    context.Log.Info($"Finished: {item.Title}");

context.Events.TrackChanged += track =>
    context.Log.Info($"Changed in the library: {track.Location}");

context.Events.QueueChanged += () =>
    context.Log.Info("The queue changed");
```

How handlers are called:

- On a thread pool thread, in the order things happened, **one at a time**. A slow handler delays the next events of your plugin, and of no other plugin.
- A handler that throws is logged and skipped. The next event still arrives.
- Handlers are removed when the plugin stops.
- A handler may run at the same time as a menu action or a settings change of the same plugin, so lock shared data ([17. Threading and timing](#17-threading-and-timing)).

### The radio buffer

While a radio station plays, the player keeps its last minutes in memory (the user decides how many: 1 to 120, in Settings). `Radio` tells how much that is, and writes a copy of the end of it to a stream as an MP3 file. Both need `radio.buffer`.

| Member | What it is |
|---|---|
| `BufferedSeconds` | How much of the station is held now, in seconds. 0 when no station plays |
| `GetClipAsync(seconds, destination, progress, cancel)` | Writes the last `seconds` of what is held to `destination` as an MP3 file. Returns the length and the bitrate of what was written (`RadioClipInfo`) |

```csharp
public static async Task SaveLastMinutesAsync(IPluginContext context, string path, CancellationToken cancel)
{
    if (context.Radio.BufferedSeconds >= 1)
    {
        try
        {
            using (var file = new FileStream(path, FileMode.Create, FileAccess.Write))
            {
                var clip = await context.Radio.GetClipAsync(300, file, cancel: cancel);
                context.Log.Info($"Saved {clip.Seconds:0} seconds at {clip.BitRate} kbps");
            }
        }
        catch (OperationCanceledException)
        {
            File.Delete(path); // what was written is not complete
        }
    }
}
```

How the clip is made:

- A station that sends MP3 is copied as it came: nothing is encoded twice. Any other station (AAC, Ogg, FLAC and so on) is decoded and encoded as MP3, at the bitrate it was sent with, rounded to one that MP3 has and then down to 320, 256, 192 or 128 kbps (224 gives 192; a station below 128 keeps the rounded value).
- `seconds` that are more than the station holds give what it holds. A clip starts up to a second before the time asked for, at a place where the stream can be started: `Seconds` of the result is the real length.
- The part that is written is kept in memory until the call ends, even when the buffer moves on meanwhile. A long clip of a station that is also playing therefore needs a little more memory for as long as it takes. The playback goes on, and several clips can be written at the same time.
- `destination` is not closed. A stream that can seek (a `FileStream`) gets the length written into the file, any other gets a file that has no length in it, which players still play.
- `progress` gets numbers from 0 to 1 on any thread, and 1 when everything is written.
- It fails with `InvalidOperationException` when no station plays, or when less than a second is held, and with `ArgumentOutOfRangeException` when `seconds` is 0 or below. A call that was cancelled throws `OperationCanceledException`, and the plugin being stopped cancels it. What was written is not complete in that case.

---

[← 12. Track files](#12-track-files) · [↑ Contents](#contents) · [14. The queue >](#14-the-queue)

## 14. The queue

The queue holds tracks, by file path, and radio stations, by address (a station must be in the library). A playlist is not an item, its entries are.

| Call | What it does | Permission |
|---|---|---|
| `GetItemsAsync()` | The queue as it is, in playback order | `playback.read` |
| `GetActiveIndexAsync()` | The position of the active item, `-1` for none | `playback.read` |
| `PlayNowAsync(item)` | Makes the item active and starts it | `queue.control` |
| `AddNextAsync(item)` | Puts the item after the active one | `queue.control` |
| `AddLastAsync(item)` | Puts the item at the end | `queue.control` |
| `PlayAsync(items, startIndex)` | Replaces the queue and starts the item at `startIndex` | `queue.control` |

Items are `MediaItemInfo`. To queue a track, build one from its `TrackInfo`:

```csharp
public static async Task QueueAsync(IPluginContext context, TrackInfo track)
{
    var item = new MediaItemInfo
    {
        Kind = MediaKind.Track,
        Location = track.Location,
        Title = track.Title,
        SubTitle = track.Artist,
        Duration = track.Duration
    };

    await context.Queue.AddNextAsync(item);

    var items = await context.Queue.GetItemsAsync();
    var active = await context.Queue.GetActiveIndexAsync(); // -1: none
    context.Log.Info($"{items.Count} items, active: {active}");
}
```

---

[← 13. Playback and events](#13-playback-and-events) · [↑ Contents](#contents) · [15. Web requests >](#15-web-requests)

## 15. Web requests

Plugins make web requests through `HTTP`, not with their own `HttpClient`. Permission: `network`.

What the application does for you, and what it demands:

| Rule | Value |
|---|---|
| Addresses | `http` and `https` only |
| User-Agent | `MusicWaffle/<version> ( <project page>; plugin <id>/<version> )`. You may replace it with a header |
| Pause | One second between requests to the same server, **all plugins together** |
| Time | 15 seconds for a request |
| Size | 5 MB for an answer |
| Redirects | Followed |

A status like 404 is an answer, not an error: you get an `HTTPResponse` and `IsSuccess` is `false`. An error is thrown only when there is no answer at all: no network, no reply in time, or an answer that is too big. Handle both.

```csharp
public static async Task<string?> GetNameAsync(IPluginContext context, CancellationToken cancellationToken)
{
    try
    {
        var response = await context.HTTP.GetAsync("https://api.example.org/item/42", cancellationToken: cancellationToken);
        if (!response.IsSuccess)
        {
            return null; // 404 and the like are answers, not exceptions
        }

        using var json = JsonDocument.Parse(response.Body);
        return json.RootElement.GetProperty("name").GetString();
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
        // no network, no answer in 15 seconds, an answer over 5 MB
        context.Log.Error("The request failed", ex);
        return null;
    }
}
```

`HTTPResponse` has `StatusCode`, `IsSuccess`, `Body` (the text, decoded with the charset the server named, UTF-8 otherwise), `Data` (the bytes), `ContentType`, `Charset`, `Headers` and `URL` (where the answer came from, which can differ from the request after a redirect).

For anything but a plain GET, build an `HTTPRequest`. It has `URL`, `Method` (`Get`, `Post`, `Put`, `Delete`, `Head`), `Headers`, `Body` as bytes and `ContentType`.

```csharp
public static Task<HTTPResponse> PostAsync(IPluginContext context, string json, string key)
{
    return context.HTTP.SendAsync(new HTTPRequest
    {
        URL = "https://api.example.org/items",
        Method = HTTPMethod.Post,
        Headers = new Dictionary<string, string> { ["Authorization"] = $"Bearer {key}" },
        Body = Encoding.UTF8.GetBytes(json),
        ContentType = "application/json"
    });
}
```

Good manners:

- The one-second pause means 60 requests take about a minute. Do not plan a job of thousands of requests, and let the user cancel one that is long.
- Pass the `CancellationToken` you get, so a stopping plugin does not wait for the network.
- Keep keys in settings ([9. The settings page](#9-the-settings-page)) and never in the log.
- Name your plugin honestly. The default User-Agent already does it: the application, the plugin and the project page.

---

[← 14. The queue](#14-the-queue) · [↑ Contents](#contents) · [16. Logging and texts >](#16-logging-and-texts)

## 16. Logging and texts

*In this chapter:* [The log](#the-log) · [Translating](#translating) · [Using it](#using-it)

### The log

`Log.Info(message)` and `Log.Error(message, exception)` write to the application log. Every line starts with `[Plugin <id>]`, so a line can be traced to its plugin. An exception is written in full.

Log what helps to find a problem: a failure with its exception, a start of a long job. Do not log in a loop, and do not log keys, passwords or personal data.

### Translating

The application does not translate anything of a plugin. Every `Text`, `Label` and window title is shown exactly as you give it, so translating is your job.

- `context.Language` is the language of the application, as a code such as `en-001` (the English that comes with it) or `de-DE`.
- `context.LanguageChanged` is raised when it changes, on a thread pool thread.

There is no required format. This one is simple and works well: a flat file of keys and texts for each language, next to `plugin.json`.

```
Lang/en.json      { "Menu_Hello": "Say hello", "Title_Hello": "Hello" }
Lang/de.json      { "Menu_Hello": "Hallo sagen", "Title_Hello": "Hallo" }
Lang/de-DE.json   only the texts that differ in this region
```

English is read first, then the language (`de`), then the region (`de-DE`), and each one overrides the one before. A text that a language lacks shows in English, and a key that nobody has shows as `[key]`, so a missing text is easy to see.

```csharp
/// <summary>
/// Texts of a plugin: flat files "Lang/en.json", "Lang/de.json", "Lang/de-DE.json" next to plugin.json.
/// English is read first, so a text a language lacks shows in English; a key nobody has shows as "[key]"
/// </summary>
internal sealed class PluginTexts
{
    private readonly string _folder;
    private readonly IPluginLog _log;
    private volatile Dictionary<string, string> _texts = [];

    public PluginTexts(string pluginFolder, IPluginLog log)
    {
        _folder = pluginFolder;
        _log = log;
    }

    public string this[string key] => _texts.TryGetValue(key, out var text) ? text : $"[{key}]";

    public void Load(string language)
    {
        var texts = Read("en");
        foreach (var code in new[] { language.Split('-')[0], language }.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            foreach (var pair in Read(code))
            {
                texts[pair.Key] = pair.Value;
            }
        }
        _texts = texts;
    }

    private Dictionary<string, string> Read(string code)
    {
        var result = new Dictionary<string, string>();
        var path = Path.Combine(_folder, "Lang", $"{code}.json");
        if (File.Exists(path))
        {
            try
            {
                var values = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path));
                foreach (var pair in values ?? [])
                {
                    result[pair.Key] = pair.Value;
                }
            }
            catch (Exception ex)
            {
                _log.Error($"Texts of '{code}' were not read", ex);
            }
        }
        return result;
    }
}
```

### Using it

```csharp
var texts = new PluginTexts(context.PluginFolder, context.Log);
texts.Load(context.Language);

context.Menu.Add(MenuSlot.PluginsMenu, new MenuItemDescriptor
{
    ID = "hello",
    Text = texts["Menu_Hello"],
    GetText = _ => texts["Menu_Hello"],   // asked at every opening: follows the language at once
    Execute = _ => context.UI.ShowMessageAsync(texts["Title_Hello"], texts["Message_Hello"])
});

// fixed texts (a settings page, an editor button or checkbox) are built again when the language changes
context.LanguageChanged += language => texts.Load(language);
```

What follows the language by itself, and what does not:

| Where | Follows the language | What to do |
|---|---|---|
| Menu item with `GetText` | At once, it is asked on every opening | Nothing |
| Menu item with plain `Text` | No | Use `GetText` as well, as above |
| Message and question windows | Yes, you read the text when you show it | Nothing |
| Settings page | No, it is built when you call `SetPage` | Call `SetPage` again in `LanguageChanged` |
| Editor button | No, it has no `GetText` | `RemoveAction`, then `AddAction` again in `LanguageChanged` |
| Editor checkbox | No, it has no `GetText` | `RemoveToggle`, then `AddToggle` again in `LanguageChanged` |

---

[← 15. Web requests](#15-web-requests) · [↑ Contents](#contents) · [17. Threading and timing >](#17-threading-and-timing)

# Part III. In practice

How a plugin behaves while it runs, three plugins to learn from, and what to do when something goes wrong.

## 17. Threading and timing

*In this chapter:* [Where your code runs](#where-your-code-runs) · [What can overlap](#what-can-overlap) · [Exceptions](#exceptions) · [Time limits](#time-limits)

### Where your code runs

Almost everything the application calls in your plugin runs on a **thread pool thread**, not on the window's thread: `InitializeAsync` and `ShutdownAsync`, menu actions, editor actions, `Apply` of editor checkboxes, event handlers, `Changed` handlers and setting buttons. 
The exceptions are the questions the application asks while it draws the window: `GetText`, `IsVisible`, `IsEnabled` and `GetValue` run on the window's thread, which is why they must be quick. 
The constructor of your class can run there as well, so keep it empty. 
You do not need to move anywhere to call the API. When a call has to touch the window (a message, a menu, a write that updates the tables), the application moves to the right thread by itself. 
The exit of the application is the one case where this does not work: see [The two methods](#the-two-methods).

Do not block. Use `await`, not `.Result` or `.Wait()`.

### What can overlap

| Code | How it runs |
|---|---|
| Event handlers ([Events](#events)) | One at a time, in order |
| `Changed` handlers ([Reading and writing values](#reading-and-writing-values)) | One at a time, in order |
| A menu action | Every click starts its own call. Two clicks can overlap |
| An editor action, a setting button | The button is disabled until its task ends, so it never overlaps itself |
| `Apply` of an editor checkbox | Checkboxes changed together are applied at the same time, so two calls can overlap |

And any of them can run at the same time as the others: a click while an event handler works, a handler while a `Changed` handler works.

So data that is touched from more than one of these needs a `lock` ([Play log](#play-log) and [Sleep timer](#sleep-timer) show it). A menu action that must not run twice at once needs a flag of its own: the user can click again while the first run is still going.

### Exceptions

An exception that leaves your menu action, event handler, `Changed` handler, button or checkbox is caught and logged by the application, and nothing else happens. Your own background work is different. A task that nobody awaits loses its exception silently, and an exception on a thread you started yourself, in a timer callback, or in `async void` code can **crash the whole application**.

So the top of every background loop, thread, timer callback and fire-and-forget task gets a `try` / `catch` that logs ([A full skeleton](#a-full-skeleton) and [Sleep timer](#sleep-timer) do it).

### Time limits

| What | Limit |
|---|---|
| `InitializeAsync` | 10 seconds, then the plugin is Faulted |
| `ShutdownAsync` | 5 seconds, then the plugin is unloaded anyway |
| A web request | 15 seconds, 5 MB, and a one-second pause per server ([15. Web requests](#15-web-requests)) |
| Message and question windows | One at a time for all plugins ([10. Messages and questions](#10-messages-and-questions)) |
| Track writes | One at a time for all plugins ([Writing](#writing)) |
| Settings | Saved half a second after a change (changes in that time are written together), and at stop ([Reading and writing values](#reading-and-writing-values)) |

---

[← 16. Logging and texts](#16-logging-and-texts) · [↑ Contents](#contents) · [18. Statuses, failures and auto-disable >](#18-statuses-failures-and-auto-disable)

## 18. Statuses, failures and auto-disable

*In this chapter:* [The statuses](#the-statuses) · [Auto-disable](#auto-disable)

### The statuses

| Status | What it means | What the user sees |
|---|---|---|
| **Disabled** | Found, but not started: not ticked, or stopped | Unticked |
| **Starting** | Ticked, and `InitializeAsync` has not finished | "Starting" |
| **Running** | `InitializeAsync` finished | "Running", the settings page, the permissions |
| **Faulted** | Failed to load or to initialize, or did not answer in 10 seconds | "Failed: the reason" ('Faulted' is the name of the status in this guide). The plugin is switched off. Ticking it again tries again |
| **Incompatible** | Another API version, an application that is too old, a permission this application does not know, or another platform | "Incompatible: the reason". The tick is locked, the plugin never starts |

The exact words follow the language of the application.

### Auto-disable

A plugin that cannot work must not be tried again at every start, and must not look as if it were running. So the application removes the tick, and saves it, in these cases:

- The plugin is **Incompatible**. This is decided when the plugins are scanned at startup.
- The plugin **failed to start**. This happens at the first failure: it throws, does not answer in 10 seconds, or cannot be loaded.
- The plugin's folder is **gone**, or its `plugin.json` can no longer be read. The leftover tick is removed at startup. It is not removed when the scan itself fails, because a plugin that was not seen is not a plugin that is gone.

Every case writes a line to the log that names the plugin, says it was switched off, and gives the reason.

To bring a plugin back, fix the reason and tick it again. After a change of `plugin.json`, or of a file the application already read, restart first. The reason of a Faulted plugin is shown until the application restarts.

Only a failed **start** switches a plugin off. When a plugin starts well and fails later (a menu action throws, a handler throws), the error is logged and the plugin keeps running.

---

[← 17. Threading and timing](#17-threading-and-timing) · [↑ Contents](#contents) · [19. Recipes >](#19-recipes)

## 19. Recipes

*In this chapter:* [Play log](#play-log) · [Sleep timer](#sleep-timer) · [Quick tag](#quick-tag)

Three small plugins, complete and compiled against the API. Make a project for each as in [The project file](#the-project-file), named like the `entry` in its `plugin.json`, add the two files, build, and copy the output folder into the plugins folder.

### Play log

Writes a line to a file for every track that played to its end, and has a menu item that shows the last five.

It shows: an event handler, a settings page, the data folder, a lock around a file that two kinds of code touch, and a menu item.

```json
{
  "id": "play-log",
  "name": "Play log",
  "version": "1.0.0",
  "author": "Name",
  "description": "Writes a line for every track that played to its end",
  "apiVersion": 1,
  "entry": "PlayLogPlugin.dll",
  "permissions": ["playback.read"]
}
```

```csharp
using MusicWaffle.Plugins;
using MusicWaffle.Plugins.Models;

namespace PlayLogPlugin;

/// <summary>
/// Writes a line to a file in the data folder for every track that played to its end
/// </summary>
public sealed class PlayLogPlugin : IPlugin
{
    private const string EnabledKey = "enabled";

    private readonly object _fileLock = new();
    private IPluginContext? _context;
    private string _logPath = string.Empty;

    public Task InitializeAsync(IPluginContext context, CancellationToken cancellationToken)
    {
        _context = context;
        _logPath = Path.Combine(context.DataFolder, "played.log");

        context.Settings.SetPage(new SettingsPage
        {
            Items =
            [
                new ToggleSetting
                {
                    Key = EnabledKey,
                    Label = "Write the play log",
                    Description = "One line for every track that played to its end",
                    Default = true
                }
            ]
        });

        context.Events.ItemEnded += OnItemEnded;

        context.Menu.Add(MenuSlot.PluginsMenu, new MenuItemDescriptor
        {
            ID = "playlog.show",
            Text = "Show the last played tracks",
            Execute = _ => ShowLastAsync()
        });

        return Task.CompletedTask;
    }

    public Task ShutdownAsync()
    {
        // the host removes the handler and the menu item by itself: nothing to undo here
        return Task.CompletedTask;
    }

    private void OnItemEnded(MediaItemInfo item)
    {
        if (_context!.Settings.Get(EnabledKey, true))
        {
            var line = $"{DateTime.Now:yyyy-MM-dd HH:mm} | {item.SubTitle} - {item.Title}";
            lock (_fileLock)
            {
                File.AppendAllLines(_logPath, [line]);
            }
        }
    }

    private Task ShowLastAsync()
    {
        string[] lines;
        lock (_fileLock)
        {
            lines = File.Exists(_logPath) ? File.ReadAllLines(_logPath) : [];
        }

        var text = lines.Length > 0 ? string.Join(Environment.NewLine, lines.TakeLast(5)) : "Nothing played to its end yet";
        return _context!.UI.ShowMessageAsync("Last played", text);
    }
}
```

Things to notice:

- The only permission is `playback.read`, because that is all it uses.
- `ShutdownAsync` is empty. The handler and the menu item go away by themselves.
- The handler and the menu action can run at the same time, so the file is guarded by a lock.
- The page says `Default = true`, and `Get` says `true`. They must agree.

### Sleep timer

A menu item starts a timer. When it ends, the playback pauses. The item shows the time left, and a second click cancels.

It shows: `GetText`, a number setting, a cancellable background task, a clean shutdown, and a catch-all in code that nobody awaits.

```json
{
  "id": "sleep-timer",
  "name": "Sleep timer",
  "version": "1.0.0",
  "author": "Name",
  "description": "Pauses the playback after a set time",
  "apiVersion": 1,
  "entry": "SleepTimerPlugin.dll",
  "permissions": ["playback.control"]
}
```

```csharp
using MusicWaffle.Plugins;
using MusicWaffle.Plugins.Models;

namespace SleepTimerPlugin;

/// <summary>
/// A menu item starts a timer; when it ends, the playback is paused
/// </summary>
public sealed class SleepTimerPlugin : IPlugin
{
    private readonly object _gate = new();
    private IPluginContext? _context;
    private CancellationTokenSource? _timer;
    private DateTime _endsAt;

    public Task InitializeAsync(IPluginContext context, CancellationToken cancellationToken)
    {
        _context = context;

        context.Settings.SetPage(new SettingsPage
        {
            Items =
            [
                new NumberSetting
                {
                    Key = "minutes",
                    Label = "Minutes until the pause",
                    Default = 30,
                    Minimum = 1,
                    Maximum = 240,
                    Step = 5
                }
            ]
        });

        context.Menu.Add(MenuSlot.PluginsMenu, new MenuItemDescriptor
        {
            ID = "sleep.toggle",
            Text = "Sleep timer",
            // asked every time the menu opens: it only reads a field
            GetText = _ => GetMenuText(),
            Execute = _ => Toggle()
        });

        return Task.CompletedTask;
    }

    public Task ShutdownAsync()
    {
        lock (_gate)
        {
            _timer?.Cancel();
        }
        return Task.CompletedTask;
    }

    private string GetMenuText()
    {
        lock (_gate)
        {
            if (_timer == null)
            {
                return $"Start the sleep timer ({_context!.Settings.Get("minutes", 30d):0} min)";
            }
            var left = _endsAt - DateTime.Now;
            return $"Cancel the sleep timer ({Math.Max(0, (int)left.TotalMinutes + 1)} min left)";
        }
    }

    private Task Toggle()
    {
        lock (_gate)
        {
            if (_timer != null)
            {
                _timer.Cancel();
            }
            else
            {
                var delay = TimeSpan.FromMinutes(_context!.Settings.Get("minutes", 30d));
                var timer = new CancellationTokenSource();
                _timer = timer;
                _endsAt = DateTime.Now + delay;
                _ = RunAsync(delay, timer);
            }
        }
        return Task.CompletedTask;
    }

    private async Task RunAsync(TimeSpan delay, CancellationTokenSource timer)
    {
        try
        {
            await Task.Delay(delay, timer.Token);
            await _context!.Playback.PauseAsync();
        }
        catch (OperationCanceledException)
        {
            // cancelled by the user or by the shutdown
        }
        catch (Exception ex)
        {
            // nobody awaits this task: an exception that is not caught here is lost
            _context!.Log.Error("The sleep timer failed", ex);
        }
        finally
        {
            lock (_gate)
            {
                if (ReferenceEquals(_timer, timer))
                {
                    _timer = null;
                }
            }
            timer.Dispose();
        }
    }
}
```

Things to notice:

- The permission is `playback.control`. It never reads the state of playback, so it does not ask for `playback.read`.
- `GetText` only reads a field, so it is quick enough to run every time the menu opens.
- `ShutdownAsync` cancels the timer, so a stopping plugin leaves nothing behind.
- `RunAsync` catches everything: nobody awaits it, so an escaped exception would be lost.
- The state is guarded by a lock, because the menu text, the click and the timer all touch it.

### Quick tag

Fills the genre of the selected tracks from a web service, from the Auto-Tag submenu. In the track editor, a button fills the genre field of the track being edited. The address of the service is a placeholder: put in one you really use.

It shows: the `TrackAutoTag` slot, `AllowMultiple`, `IsVisible`, web requests, writing tags, and an editor button that changes the draft.

```json
{
  "id": "quick-tag",
  "name": "Quick tag",
  "version": "1.0.0",
  "author": "Name",
  "description": "Fills the genre of tracks from a web service",
  "apiVersion": 1,
  "entry": "QuickTagPlugin.dll",
  "permissions": ["network", "tracks.write"]
}
```

```csharp
using System.Text.Json;
using MusicWaffle.Plugins;
using MusicWaffle.Plugins.Models;

namespace QuickTagPlugin;

/// <summary>
/// Fills the genre of tracks from a web service. The address is a placeholder: use a service you really have
/// </summary>
public sealed class QuickTagPlugin : IPlugin
{
    private const string Endpoint = "https://api.example.org/genre";

    private IPluginContext? _context;

    public Task InitializeAsync(IPluginContext context, CancellationToken cancellationToken)
    {
        _context = context;

        // the "Auto-Tag" submenu of a track: works with a selection of tracks
        context.Menu.Add(MenuSlot.TrackAutoTag, new MenuItemDescriptor
        {
            ID = "quicktag.genre",
            Text = "Genre (from the web)",
            AllowMultiple = true,
            IsVisible = menu => menu.Tracks.Any(x => x.Genre.Length == 0),
            Execute = FillGenresAsync
        });

        // the button of the track editor: only the draft is changed, the user applies it
        context.Editor.AddAction(EditorSlot.Properties, new EditorActionDescriptor
        {
            ID = "quicktag.genre",
            Text = "Genre (from the web)",
            IsEnabled = editor => editor.Track.Artist.Length > 0 && editor.Track.Title.Length > 0,
            Execute = FillDraftAsync
        });

        return Task.CompletedTask;
    }

    public Task ShutdownAsync()
    {
        return Task.CompletedTask;
    }

    private async Task<string?> FindGenreAsync(TrackInfo track)
    {
        var url = $"{Endpoint}?artist={Uri.EscapeDataString(track.Artist)}&title={Uri.EscapeDataString(track.Title)}";
        var response = await _context!.HTTP.GetAsync(url);
        if (!response.IsSuccess)
        {
            return null;
        }

        using var document = JsonDocument.Parse(response.Body);
        return document.RootElement.TryGetProperty("genre", out var genre) ? genre.GetString() : null;
    }

    private async Task FillGenresAsync(MenuContext menu)
    {
        var updated = 0;
        foreach (var track in menu.Tracks.Where(x => x.Genre.Length == 0))
        {
            try
            {
                if (await FindGenreAsync(track) is { Length: > 0 } genre)
                {
                    await _context!.Tracks.WriteAsync(track.Location, new TrackChanges { Genre = genre });
                    updated++;
                }
            }
            catch (Exception ex)
            {
                // one track failing must not stop the others
                _context!.Log.Error($"Genre of '{track.Location}' was not set", ex);
            }
        }

        await _context!.UI.ShowMessageAsync("Genre", $"Updated {updated} of {menu.Tracks.Count} tracks");
    }

    private async Task FillDraftAsync(EditorContext editor)
    {
        if (await FindGenreAsync(editor.Track) is { Length: > 0 } genre)
        {
            await editor.Session.SetFieldAsync(EditorField.Genre, genre);
        }
    }
}
```

Things to notice:

- Permissions: `network` for the request, `tracks.write` for the tags. Nothing else.
- The menu item changes the **files**. The editor button changes the **draft** and leaves the writing to the user.
- `IsVisible` hides the item when every selected track has a genre already.
- One track failing does not stop the others, and the user gets **one** message at the end.
- `FindGenreAsync` is shared, so both entry points answer the same way.

---

[← 18. Statuses, failures and auto-disable](#18-statuses-failures-and-auto-disable) · [↑ Contents](#contents) · [20. Troubleshooting >](#20-troubleshooting)

## 20. Troubleshooting

*In this chapter:* [The plugin is not in the list, or will not start](#the-plugin-is-not-in-the-list-or-will-not-start) · [Menus, buttons and settings](#menus-buttons-and-settings) · [While the plugin runs](#while-the-plugin-runs)

The application log is the first place to look. Every line of a plugin starts with `[Plugin <id>]`, and failures are logged with the exception.

### The plugin is not in the list, or will not start

| What you see | Cause | What to do |
|---|---|---|
| The plugin is not in Settings > Plugins | `plugin.json` is not directly in the plugin's folder, for example because the zip was unpacked one folder too deep | Move it so that `plugins folder/<name>/plugin.json` exists |
| Not in the list, and the log says "Plugin skipped, bad ..." | `plugin.json` is not valid. The log gives the reason, for example `"id" must be 1-64 characters` | Fix the file |
| Not in the list, and the log says the ID "is already taken" | Two folders have the same `id` | Remove one |
| You added or changed it, and nothing happened | Plugins are scanned only at startup | Restart the application |
| **Incompatible: Plugin API X, but the application supports 1** | `apiVersion` is not 1 | Build against the right `MusicWaffle.Plugins.dll` and set `apiVersion` |
| **Incompatible: Needs application X or newer** | `minAppVersion` is higher than the application | Update the application, or lower `minAppVersion` if you do not use newer members |
| **Incompatible: Needs a newer application (permission 'x')** | The permission is misspelled, or comes from a newer application | Check the spelling against [The list](#the-list) |
| **Incompatible: Not built for linux-x64** (or `win-x64`) | `platforms` does not list this system | Add it, or build for it |
| **Failed: Entry assembly 'X.dll' is not in the plugin folder** | `entry` is misspelled, or the library was not copied | Fix `entry`, copy the file |
| **Failed: The entry assembly has no public class that implements IPlugin** | The class is not `public`, does not implement `IPlugin`, or `entry` names another library | Fix the class, or `entry` |
| **Failed: The entry assembly has N classes that implement IPlugin** | More than one public class implements it | Keep one |
| **Failed: The constructor failed: ...** | The constructor throws | Empty it, do the work in `InitializeAsync` |
| **Failed: No answer in 10 seconds** | `InitializeAsync` is slow or blocks | Return quickly, do the slow part in a task ([The two methods](#the-two-methods)) |
| **Failed: Could not load file or assembly 'X'** | A library is missing in the plugin folder, or the application has an older version of it | Copy all of the build output, including `.deps.json` ([Libraries your plugin needs](#libraries-your-plugin-needs)) |
| **Failed: The plugin has no permission 'x' ...** | A call in `InitializeAsync` needs a permission that is not listed | Add it to `permissions` |
| **Failed: Menu item 'x' is added already** | Two items with the same `ID` | Make the IDs unique |
| **Failed: Editor action 'x' is added already** (or *Editor checkbox 'x'*) | Two buttons or checkboxes of the plugin have the same `ID`, on any tab | Make the IDs unique |

### Menus, buttons and settings

| What you see | Cause | What to do |
|---|---|---|
| The menu item is nowhere | The plugin is not Running, the slot is not the one you think, or `IsVisible` says no or throws (the log tells) | Check the status, the slot ([Slots](#slots)) and `IsVisible` |
| The item is gone when several rows are selected | `AllowMultiple` is not set | Set it ([Several rows at once](#several-rows-at-once)) |
| The item is grey | `IsEnabled` says no or throws | Check it |
| Clicking does nothing | `Execute` threw. The log says "Menu item 'x' failed" | Fix the cause, and catch what you can handle |
| The text does not follow the language | A plain `Text` is fixed when the item is added | Add `GetText` ([Using it](#using-it)) |
| The editor button is missing or grey | Wrong tab, `IsVisible` or `IsEnabled`, or its own task is still running | Check the slot ([8. The track editor](#8-the-track-editor)) |
| The editor checkbox is missing or grey | Wrong tab, `IsVisible` or `IsEnabled`, or `GetValue` threw (the log tells) | Check the slot, and the three functions ([The checkbox](#the-checkbox)) |
| `Apply` of the checkbox is not called | The user cancelled, or did not change the state, or the checkbox is disabled, or the file could not be written | Expected. `Apply` is called only for a choice that was applied and changed ([The checkbox](#the-checkbox)) |
| The checkbox shows the old state again | `GetValue` still reports the old state | Make `GetValue` report what `Apply` stored |
| `InvalidOperationException`: "The editor shows another track now" | The user moved to another track while your button worked, or `Apply` of a checkbox used `Session` | Expected for a button: stop quietly. Do not use `Session` in `Apply` |
| The settings page is missing | The plugin is not Running, or `SetPage` threw (the log tells) | Check the status and the page ([Describing the page](#describing-the-page)) |
| The code sees another value than the page shows | The `Default` of the page and the default given to `Get` differ | Make them equal |
| A setting is lost | Settings are saved half a second after the change. A crash in between loses it. An unreadable `settings.json` is replaced by defaults | Nothing to fix, but do not rely on the last half second |

### While the plugin runs

| What you see | Cause | What to do |
|---|---|---|
| `PluginPermissionException` in the log | A call without its permission | Add it to `permissions` ([The list](#the-list)) |
| A web request throws | No network, no reply in 15 seconds, or an answer over 5 MB. A 404 does not throw | Catch it ([15. Web requests](#15-web-requests)) |
| Web requests are slow | One second of pause per server, for all plugins together | Fewer requests |
| `WriteAsync` throws "The file does not exist or can not be read" | The file moved, is locked, or is not writable | Check the file. Nothing was changed |
| The whole application crashed | An exception escaped from your own thread, timer, or `async void` | Catch everything there ([Exceptions](#exceptions)) |
| Things still happen after the plugin was unticked | A thread, timer or task was not stopped | Stop it in `ShutdownAsync` ([The two methods](#the-two-methods)) |
| A new build is not picked up | The scan happens at startup, and on Windows a running plugin's files are locked | Close the application, copy, start |

---

[← 19. Recipes](#19-recipes) · [↑ Contents](#contents) · [21. Checklist >](#21-checklist)

## 21. Checklist

**Package**

- [ ] `id` is final, `version` is set.
- [ ] `apiVersion` is 1, and `minAppVersion` is set if you use newer members.
- [ ] `entry` is the name of your library, and it has one public `IPlugin` class.
- [ ] `permissions` lists only what the plugin uses.
- [ ] `MusicWaffle.Plugins.dll` is not in the package. The libraries and `plugin.json` are, and `.deps.json` too when the plugin has libraries of its own.
- [ ] `platforms` is set when the plugin is not for every system.

**Behavior**

- [ ] `InitializeAsync` returns quickly, and slow work runs in a task.
- [ ] `ShutdownAsync` stops everything, in under 5 seconds, also after a half-done start.
- [ ] Every background task, thread and timer catches its exceptions.
- [ ] Data touched from several places is behind a lock.
- [ ] `IsVisible`, `IsEnabled`, `GetValue` and `GetText` are quick and never touch files or the network.
- [ ] Menu items that can work with several rows have `AllowMultiple`, and show one message at the end.
- [ ] No keys, passwords or personal data in the log.

**Texts**

- [ ] Every shown text comes from your own files: menu items, settings page, editor buttons and checkboxes, windows.
- [ ] The settings page, the editor buttons and the editor checkboxes are rebuilt when the language changes.
- [ ] The defaults on the settings page are the defaults given to `Get`.

**Tried**

- [ ] Tick, untick, tick again, without a restart.
- [ ] Restart with the plugin ticked.
- [ ] A track that is gone, a missing network, a selection of many rows.
- [ ] On the systems named in `platforms`.

---

[← 20. Troubleshooting](#20-troubleshooting) · [↑ Contents](#contents) · [A. API at a glance >](#a-api-at-a-glance)

# Appendices

## A. API at a glance

*In this chapter:* [Core](#core) · [IPluginMenu](#ipluginmenu) · [IPluginEditor](#iplugineditor) · [IEditorSession](#ieditorsession) · [IPluginSettings](#ipluginsettings) · [IPluginUI](#ipluginui) · [IPluginLibrary](#ipluginlibrary) · [IPluginTracks](#iplugintracks) · [IPluginPlayback](#ipluginplayback) · [IPluginEvents](#ipluginevents) · [IPluginQueue](#ipluginqueue) · [IPluginRadio](#ipluginradio) · [IPluginHTTP](#ipluginhttp) · [IPluginLog](#ipluginlog) · [Data types: menus](#data-types-menus) · [Data types: track editor](#data-types-track-editor) · [Data types: settings](#data-types-settings) · [Data types: tracks and library](#data-types-tracks-and-library) · [Data types: playback](#data-types-playback) · [Data types: web requests](#data-types-web-requests)

The contracts as they are in `MusicWaffle.Plugins.dll`, with the comments taken out. The explanations are in the chapters of [Part II. The API](#part-ii-the-api). One more type is not listed: `PluginPermissionException`, thrown for a missing permission, with the missing name in its `Permission` property ([Rules for permissions](#rules-for-permissions)).

### Core

```csharp
public interface IPlugin
{
    public Task InitializeAsync(IPluginContext context, CancellationToken cancellationToken);
    public Task ShutdownAsync();
}

public interface IPluginContext
{
    public event Action<string>? LanguageChanged;
    public PluginInfo Info { get; }
    public string PluginFolder { get; }
    public string DataFolder { get; }
    public string Language { get; }
    public IReadOnlySet<string> Permissions { get; }
    public IPluginLog Log { get; }
    public IPluginHTTP HTTP { get; }
    public IPluginEvents Events { get; }
    public IPluginLibrary Library { get; }
    public IPluginTracks Tracks { get; }
    public IPluginPlayback Playback { get; }
    public IPluginQueue Queue { get; }
    public IPluginRadio Radio { get; }
    public IPluginSettings Settings { get; }
    public IPluginMenu Menu { get; }
    public IPluginEditor Editor { get; }
    public IPluginUI UI { get; }
}

public sealed class PluginInfo
{
    public string ID { get; init; }
    public string Name { get; init; }
    public string Version { get; init; }
    public string Author { get; init; }
    public string Description { get; init; }
}

public static class PluginAPI
{
    public const int Version = 1;
}

public static class PluginPermission
{
    public const string Network = "network";
    public const string LibraryRead = "library.read";
    public const string TracksRead = "tracks.read";
    public const string TracksWrite = "tracks.write";
    public const string PlaybackRead = "playback.read";
    public const string PlaybackControl = "playback.control";
    public const string QueueControl = "queue.control";
    public const string RadioBuffer = "radio.buffer";
    public static IReadOnlyList<string> All { get; } =
    [
        Network,
        LibraryRead,
        TracksRead,
        TracksWrite,
        PlaybackRead,
        PlaybackControl,
        QueueControl,
        RadioBuffer
    ];
}
```

### IPluginMenu

```csharp
public interface IPluginMenu
{
    public void Add(MenuSlot slot, MenuItemDescriptor item);
    public void Remove(string id);
}
```

### IPluginEditor

```csharp
public interface IPluginEditor
{
    public void AddAction(EditorSlot slot, EditorActionDescriptor action);
    public void RemoveAction(string id);
    public void AddToggle(EditorSlot slot, EditorToggleDescriptor toggle);
    public void RemoveToggle(string id);
}
```

### IEditorSession

```csharp
public interface IEditorSession
{
    public Task<string?> GetFieldAsync(EditorField field);
    public Task SetFieldAsync(EditorField field, string? value);
    public Task<byte[]?> GetPictureAsync(PictureType type);
    public Task SetPictureAsync(PictureType type, byte[]? picture);
}
```

### IPluginSettings

```csharp
public interface IPluginSettings
{
    public event Action<string>? Changed;
    public T Get<T>(string key, T defaultValue);
    public void Set<T>(string key, T value);
    public void Remove(string key);
    public void SetPage(SettingsPage? page);
}
```

### IPluginUI

```csharp
public interface IPluginUI
{
    public Task ShowMessageAsync(string title, string message);
    public Task<bool> ConfirmAsync(string title, string message, string? yes = null, string? no = null);
    public Task<string?> PromptAsync(string title, string message, string? defaultValue = null);
}
```

### IPluginLibrary

```csharp
public interface IPluginLibrary
{
    public Task<IReadOnlyList<TrackInfo>> GetTracksAsync(CancellationToken cancellationToken = default);
    public Task<IReadOnlyList<TrackInfo>> GetFavoriteTracksAsync(CancellationToken cancellationToken = default);
    public Task<IReadOnlyList<TrackInfo>> GetRecentlyPlayedAsync(int count = 50, CancellationToken cancellationToken = default);
    public Task<IReadOnlyList<TrackInfo>> GetRecentlyAddedAsync(int count = 50, CancellationToken cancellationToken = default);
    public Task<IReadOnlyList<TrackInfo>> GetRecentlyModifiedAsync(int count = 50, CancellationToken cancellationToken = default);
    public Task<IReadOnlyList<TrackInfo>> GetMostPlayedAsync(int count = 25, CancellationToken cancellationToken = default);
    public Task<IReadOnlyList<TrackInfo>> FindTracksAsync(IReadOnlyCollection<string> locations, CancellationToken cancellationToken = default);
    public Task<TrackInfo?> GetTrackAsync(string location, CancellationToken cancellationToken = default);
    public Task<IReadOnlyList<PlaylistInfo>> GetPlaylistsAsync(CancellationToken cancellationToken = default);
    public Task<IReadOnlyList<RadioStationInfo>> GetRadioStationsAsync(CancellationToken cancellationToken = default);
}
```

### IPluginTracks

```csharp
public interface IPluginTracks
{
    public Task<TrackDetails?> ReadAsync(string location, CancellationToken cancellationToken = default);
    public Task<IReadOnlyList<TrackPicture>> ReadPicturesAsync(string location, CancellationToken cancellationToken = default);
    public Task WriteAsync(string location, TrackChanges changes, CancellationToken cancellationToken = default);
    public Task<bool> SetLyricsPreviewAsync(string location, string lyrics);
    public Task<bool> IsLyricsPreviewAsync(string location);
    public Task<bool> ClearLyricsPreviewAsync(string location);
}
```

### IPluginPlayback

```csharp
public interface IPluginPlayback
{
    public MediaItemInfo? ActiveItem { get; }
    public TrackInfo? ActiveTrack { get; }
    public PlaybackState State { get; }
    public double Position { get; }
    public double Volume { get; }
    public bool IsMuted { get; }
    public Task PlayAsync();
    public Task PauseAsync();
    public Task StopAsync();
    public Task SeekAsync(double seconds);
    public Task SetVolumeAsync(double volume);
    public Task SetMutedAsync(bool muted);
    public Task PreviousAsync();
    public Task NextAsync();
}
```

### IPluginEvents

```csharp
public interface IPluginEvents
{
    public event Action<MediaItemInfo?>? ActiveItemChanged;
    public event Action<PlaybackState>? PlaybackStateChanged;
    public event Action<MediaItemInfo>? ItemEnded;
    public event Action<TrackInfo>? TrackChanged;
    public event Action? QueueChanged;
}
```

### IPluginQueue

```csharp
public interface IPluginQueue
{
    public Task<IReadOnlyList<MediaItemInfo>> GetItemsAsync();
    public Task<int> GetActiveIndexAsync();
    public Task PlayNowAsync(MediaItemInfo item);
    public Task AddNextAsync(MediaItemInfo item);
    public Task AddLastAsync(MediaItemInfo item);
    public Task PlayAsync(IReadOnlyList<MediaItemInfo> items, int startIndex = 0);
}
```

### IPluginRadio

```csharp
public interface IPluginRadio
{
    public double BufferedSeconds { get; }
    public Task<RadioClipInfo> GetClipAsync(double seconds, Stream destination, IProgress<double>? progress = null, CancellationToken cancel = default);
}
```

### IPluginHTTP

```csharp
public interface IPluginHTTP
{
    public Task<HTTPResponse> GetAsync(string url, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default);
    public Task<HTTPResponse> SendAsync(HTTPRequest request, CancellationToken cancellationToken = default);
}
```

### IPluginLog

```csharp
public interface IPluginLog
{
    public void Info(string message);
    public void Error(string message, Exception? exception = null);
}
```

### Data types: menus

```csharp
public enum MenuSlot
{
    TrackTable,
    TrackAutoTag,
    StationTable,
    PlaylistTable,
    Queue,
    PlaybackProgress,
    Lyrics,
    PluginsMenu
}

public sealed class MenuContext
{
    public required MenuSlot Slot { get; init; }
    public IReadOnlyList<MediaItemInfo> Items { get; init; } = [];
    public IReadOnlyList<TrackInfo> Tracks { get; init; } = [];
}

public sealed class MenuItemDescriptor
{
    public required string ID { get; init; }
    public required string Text { get; init; }
    public Func<MenuContext, Task>? Execute { get; init; }
    public Func<MenuContext, string>? GetText { get; init; }
    public Func<MenuContext, bool>? IsVisible { get; init; }
    public Func<MenuContext, bool>? IsEnabled { get; init; }
    public int Order { get; init; }
    public bool AllowMultiple { get; init; }
    public IReadOnlyList<MenuItemDescriptor>? Children { get; init; }
}
```

### Data types: track editor

```csharp
public enum EditorSlot
{
    Properties,
    Lyrics,
    CoverArt
}

public sealed class EditorContext
{
    public required EditorSlot Slot { get; init; }
    public required TrackInfo Track { get; init; }
    public required IEditorSession Session { get; init; }
}

public enum EditorField
{
    Title,
    Artist,
    Album,
    AlbumArtist,
    Publisher,
    Composer,
    Conductor,
    Genre,
    Comment,
    Number,
    NumberOfTotal,
    Year,
    UnsyncedLyrics,
    SyncedLyrics
}

public sealed class EditorActionDescriptor
{
    public required string ID { get; init; }
    public required string Text { get; init; }
    public required Func<EditorContext, Task> Execute { get; init; }
    public Func<EditorContext, bool>? IsVisible { get; init; }
    public Func<EditorContext, bool>? IsEnabled { get; init; }
    public int Order { get; init; }
}

public sealed class EditorToggleDescriptor
{
    public required string ID { get; init; }
    public required string Text { get; init; }
    public required Func<EditorContext, bool> GetValue { get; init; }
    public required Func<EditorContext, bool, Task> Apply { get; init; }
    public Func<EditorContext, bool>? IsVisible { get; init; }
    public Func<EditorContext, bool>? IsEnabled { get; init; }
    public int Order { get; init; }
}

public enum PictureType
{
    Generic,
    Front,
    Back,
    CD,
    Icon,
    Leaflet,
    LeadArtist,
    Artist,
    Conductor,
    Band,
    Composer,
    Lyricist,
    RecordingLocation,
    DuringRecording,
    DuringPerformance,
    MovieCapture,
    Fishie,
    Illustration,
    BandLogo,
    PublisherLogo
}
```

### Data types: settings

```csharp
public sealed class SettingsPage
{
    public required IReadOnlyList<SettingItem> Items { get; init; }
}

public abstract class SettingItem
{
    public required string Label { get; init; }
    public string? Description { get; init; }
}

public sealed class HeadingSetting : SettingItem {}

public abstract class ValueSetting : SettingItem
{
    public required string Key { get; init; }
}

public sealed class ToggleSetting : ValueSetting
{
    public bool Default { get; init; }
}

public sealed class TextSetting : ValueSetting
{
    public string Default { get; init; } = string.Empty;
    public string? Placeholder { get; init; }
    public bool IsSecret { get; init; }
}

public sealed class FolderSetting : ValueSetting
{
    public string Default { get; init; } = string.Empty;
    public string? Placeholder { get; init; }
}

public sealed class NumberSetting : ValueSetting
{
    public double Default { get; init; }
    public double Minimum { get; init; } = double.MinValue;
    public double Maximum { get; init; } = double.MaxValue;
    public double Step { get; init; } = 1d;
    public int Decimals { get; init; }
}

public sealed class ChoiceSetting : ValueSetting
{
    public required IReadOnlyList<SettingChoice> Choices { get; init; }
    public string Default { get; init; } = string.Empty;
}

public sealed class SettingChoice
{
    public required string Value { get; init; }
    public required string Label { get; init; }
}

public sealed class ButtonSetting : SettingItem
{
    public required Func<Task> Execute { get; init; }
}
```

### Data types: tracks and library

```csharp
public enum MediaKind
{
    Track,
    RadioStation,
    Playlist
}

public sealed class MediaItemInfo
{
    public required MediaKind Kind { get; init; }
    public required string Location { get; init; }
    public string Title { get; init; } = string.Empty;
    public string SubTitle { get; init; } = string.Empty;
    public double Duration { get; init; }
}

public sealed class TrackInfo
{
    public required string Location { get; init; }
    public string FileName { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Artist { get; init; } = string.Empty;
    public string Album { get; init; } = string.Empty;
    public string AlbumArtist { get; init; } = string.Empty;
    public string Publisher { get; init; } = string.Empty;
    public string Composer { get; init; } = string.Empty;
    public string Conductor { get; init; } = string.Empty;
    public string Genre { get; init; } = string.Empty;
    public string Comment { get; init; } = string.Empty;
    public string Number { get; init; } = string.Empty;
    public string NumberOfTotal { get; init; } = string.Empty;
    public string Year { get; init; } = string.Empty;
    public double Duration { get; init; }
    public bool HasLyrics { get; init; }
    public string Codec { get; init; } = string.Empty;
    public string SampleRate { get; init; } = string.Empty;
    public string Bitrate { get; init; } = string.Empty;
    public string BitrateMode { get; init; } = string.Empty;
    public string Encoder { get; init; } = string.Empty;
    public string ChannelMode { get; init; } = string.Empty;
    public long Size { get; init; }
    public DateTime DateCreated { get; init; }
    public DateTime DateModified { get; init; }
    public int TrackRating { get; init; }
    public int AlbumRating { get; init; }
    public bool IsFavorite { get; init; }
    public int PlayCount { get; init; }
    public DateTime? LastPlayedAt { get; init; }
    public DateTime AddedAt { get; init; }
}

public sealed class TrackDetails
{
    public required TrackInfo Info { get; init; }
    public string? UnsyncedLyrics { get; init; }
    public string? SyncedLyrics { get; init; }
}

public sealed class TrackChanges
{
    public string? Title { get; init; }
    public string? Artist { get; init; }
    public string? Album { get; init; }
    public string? AlbumArtist { get; init; }
    public string? Publisher { get; init; }
    public string? Composer { get; init; }
    public string? Conductor { get; init; }
    public string? Genre { get; init; }
    public string? Comment { get; init; }
    public string? Number { get; init; }
    public string? NumberOfTotal { get; init; }
    public string? Year { get; init; }
    public string? UnsyncedLyrics { get; init; }
    public string? SyncedLyrics { get; init; }
    public IReadOnlyDictionary<PictureType, byte[]?>? Pictures { get; init; }
    public int? TrackRating { get; init; }
    public bool? IsFavorite { get; init; }
}

public sealed class TrackPicture
{
    public required PictureType Type { get; init; }
    public required byte[] Data { get; init; }
}

public sealed class PlaylistInfo
{
    public required string Location { get; init; }
    public string Title { get; init; } = string.Empty;
    public IReadOnlyList<MediaItemInfo> Entries { get; init; } = [];
}

public sealed class RadioStationInfo
{
    public required int ID { get; init; }
    public required string Location { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Genre { get; init; } = string.Empty;
}
```

### Data types: playback

```csharp
public enum PlaybackState
{
    Stopped,
    Playing,
    Paused
}

public sealed class RadioClipInfo
{
    public required double Seconds { get; init; }
    public required int BitRate { get; init; }
}
```

### Data types: web requests

```csharp
public enum HTTPMethod
{
    Get,
    Post,
    Put,
    Delete,
    Head
}

public sealed class HTTPRequest
{
    public required string URL { get; init; }
    public HTTPMethod Method { get; init; } = HTTPMethod.Get;
    public IReadOnlyDictionary<string, string>? Headers { get; init; }
    public byte[]? Body { get; init; }
    public string? ContentType { get; init; }
}

public sealed class HTTPResponse
{
    public required int StatusCode { get; init; }
    public required string URL { get; init; }
    public required byte[] Data { get; init; }
    public string ContentType { get; init; } = string.Empty;
    public string Charset { get; init; } = string.Empty;
    public IReadOnlyDictionary<string, string> Headers { get; init; } = new Dictionary<string, string>();
    public bool IsSuccess => StatusCode is >= 200 and < 300;
    public string Body { get; }
}
```

---

[← 21. Checklist](#21-checklist) · [↑ Contents](#contents) · [B. plugin.json template >](#b-pluginjson-template)

## B. plugin.json template

Copy it, and delete what you do not need. The comments are allowed in the file.

```jsonc
{
  // unique, never changes: 1-64 characters, a-z 0-9 and . - _ (not first, not last, not two in a row)
  "id": "my-plugin",

  // shown in Settings -> Plugins
  "name": "My plugin",

  // free text, shown to the user and sent in the User-Agent of web requests
  "version": "1.0.0",

  "author": "Your name",
  "description": "One line about what it does",

  // the version of the plugin API the plugin is built for; must be 1 for this guide
  "apiVersion": 1,

  // optional: the oldest application that has everything the plugin uses
  "minAppVersion": "0.77.1",

  // the main dll, a file name without folders
  "entry": "MyPlugin.dll",

  // optional: empty or missing = every platform
  "platforms": ["linux-x64", "win-x64"],

  // what the plugin needs; the user sees this list before enabling it
  "permissions": ["network", "tracks.write"]
}
```

---

[← A. API at a glance](#a-api-at-a-glance) · [↑ Contents](#contents)
