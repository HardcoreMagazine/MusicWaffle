# MusicWaffle plugins: quick start

A plugin is a small .NET library that adds menu items, editor buttons, editor checkboxes or background work to MusicWaffle. 

This page takes you from nothing to a working plugin in about 15 minutes.

A more detailed version is available [here](PLUGIN-GUIDE.md).

You will need the .NET 10 SDK and `MusicWaffle.Plugins.dll`, the plugin API (it comes with the solution).


## 1. Create the project

Create a new project using template "class library":

```
dotnet new classlib -n HelloPlugin
cd HelloPlugin
```

Delete `Class1.cs`. Copy `MusicWaffle.Plugins.dll` into a `lib` folder inside the project. Update the `HelloPlugin.csproj` with:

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

`<Private>false</Private>` is optional, but makes the job easier by NOT copying MusicWaffle.Plugins.dll into output folder on build, as the main app already has this API, and it must not be duplicated.


## 2. Write the plugin

Add `Plugin.cs`:

```csharp
using MusicWaffle.Plugins;
using MusicWaffle.Plugins.Models;

namespace HelloPlugin;

public sealed class Plugin : IPlugin
{
    public Task InitializeAsync(IPluginContext context, CancellationToken cancellationToken)
    {
        context.Menu.Add(MenuSlot.PluginsMenu, new MenuItemDescriptor
        {
            ID = "hello",
            Text = "Say hello",
            Execute = _ => context.UI.ShowMessageAsync("Say Hello", "My plugin works")
        });
        return Task.CompletedTask;
    }

    public Task ShutdownAsync()
    {
        return Task.CompletedTask;
    }
}
```

That is the whole contract: one public class that implements `IPlugin`. This one adds an item to **Tools → Plugins**.

`ShutdownAsync` is for cleaning up your own things (stop timers and tasks, close files). 
The application removes your menu items itself. 
Do not call the application's API from it: when the application exits, such a call freezes the window for up to 5 seconds.

## 3. Describe it

Add `plugin.json` next to the code:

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

`id` must be unique & never change, requirements: 1-64 characters, a-z, 0-9 and . - _ (but not first, not last and not two of them in a row)
`apiVersion` is the version of the plugin API, which is 1. 
`entry` is the name of your library. 
A plugin that uses nothing special asks for no `permissions`.


## 4. Build and install

```
dotnet build -c Release
```

Copy everything from `bin/Release/net10.0` into a new folder called `HelloPlugin` inside the plugins folder.

| System | Plugins folder |
|---|---|
| Linux | `~/.config/MusicWaffle/Plugins` |
| Windows | `%appdata%\MusicWaffle\Plugins` |

Settings -> Plugins has a button that opens this folder.

## 5. Run it

1. Restart the application. Plugins are found when it starts.
2. Open **Settings → Plugins** and tick *Hello*. A plugin does nothing until you do.
3. Open **Tools → Plugins → Say hello**. The message appears.

## What the status says

| Status | Meaning | What to do |
|---|---|---|
| Disabled | Found, not ticked | Tick it |
| Running | It works | Nothing |
| Failed: *reason* | It failed to start and was switched off | Fix the reason, tick it again |
| Incompatible: *reason* | Built for another API version, or needs a newer application, or is not for this system. It cannot be ticked | Rebuild it, check `apiVersion` |

Not in the list at all? Then `plugin.json` is missing, is not directly in the plugin's folder, is not valid, or you did not restart. The application log says which.

## Where to go next

- What a plugin can use: [5. The context](PLUGIN-GUIDE.md#5-the-context), [7. Menus](PLUGIN-GUIDE.md#7-menus), [8. The track editor](PLUGIN-GUIDE.md#8-the-track-editor), [9. The settings page](PLUGIN-GUIDE.md#9-the-settings-page)
- The permissions to put into `plugin.json`: [6. Permissions](PLUGIN-GUIDE.md#6-permissions)
- Complete small plugins to learn from: [19. Recipes](PLUGIN-GUIDE.md#19-recipes)
- Something is wrong: [20. Troubleshooting](PLUGIN-GUIDE.md#20-troubleshooting)
