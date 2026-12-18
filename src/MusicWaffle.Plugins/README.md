# MusicWaffle.Plugins

The plugin API: the contracts a plugin is built against. 
A plugin references `MusicWaffle.Plugins.dll` for compiling only, the application brings the real one.

Current major API version is `1`.

Contracts may only grow within same major API version.

## Project Structure

- `IPlugin.cs`, `IPluginContext.cs`: The entry point of a plugin and the context it receives
- `PluginAPI.cs`: The version of the API
- `PluginInfo.cs`: The description of a plugin, taken from its `plugin.json`
- `PluginPermission.cs`, `PluginPermissionException.cs`: The permissions and the error for a missing one
- `Services/`: Interfaces of what a plugin can use: menus, track editor, tracks, library, playback, queue, radio buffer, web requests, settings, messages, log, events
- `Models/`: The data types of the API


## Where the rest is

- The plugin system itself (loading, permissions, the services behind the interfaces) is in `MusicWaffle.Desktop`, folder `Services/Plugins/`
- Guides: [quick start](../../documentation/en/PLUGIN-QUICKSTART.md), [full reference](../../documentation/en/PLUGIN-GUIDE.md)
- Changing this project often means updating the guides

## Licensing

This project is licensed under the [AGPL-3 License](LICENSE.md)

Every plugin that references this API must be licensed under AGPL-3 as well, without exceptions.

Note that **dependencies may have their own specific licensing requirements**
