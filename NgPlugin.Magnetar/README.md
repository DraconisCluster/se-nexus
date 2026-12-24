# NgPlugin.Magnetar

The Nexus server plugin for [Magnetar](https://magnetar.se), the counterpart of [NGPlugin](../NGPlugin) for Torch. Both use the same controller, and one controller can serve Torch and Magnetar servers at the same time. The controller needs no changes.

## Build

You need the .NET 10 SDK, a Space Engineers dedicated server, and Magnetar for its `PluginSdk.dll`:

```powershell
dotnet build NgPlugin.Magnetar\NgPlugin.Magnetar.csproj -c Release -p:Magnetar=C:\Magnetar
```

| Property | Value |
| --- | --- |
| `Magnetar` | Magnetar's folder. `PluginSdk.dll` is taken from `Libraries\MagnetarLegacy` or `Libraries\MagnetarInterim` in it |
| `PluginSdkDll` | Path of `PluginSdk.dll`, if it is somewhere else |
| `DS64` | The `DedicatedServer64` folder. Default: the one in `TorchBinaries`, made by the setup script |

You can set these in `NgPlugin.Magnetar.csproj.user` instead of passing them each time.

A Release build writes one folder per Magnetar edition:

| Folder | For |
| --- | --- |
| `NexusRelease\Magnetar\net48\NgPlugin.Magnetar` | MagnetarLegacy (Windows) |
| `NexusRelease\Magnetar\net10.0\NgPlugin.Magnetar` | MagnetarInterim (Windows and Linux) |

The project is in the solution, but **Build Solution** skips it, because it needs a file that the Torch build does not have. Build it on its own, or tick it in the Configuration Manager.

## Install

1. Copy the `NgPlugin.Magnetar` folder for your edition into the `Local` folder in Magnetar's config folder, so that the plugin is at `Local/NgPlugin.Magnetar/NgPlugin.Magnetar.dll`. Keep the other DLLs next to it.
2. Enable the plugin in Magnetar.
3. Start the server once. This creates `NexusSync.cfg` in the server's instance folder. The server then waits for the controller.
4. Set the controller's address, the ports and the server ID in `NexusSync.cfg`, or in Quasar. The file is the same as on Torch, so you can copy an existing one.
5. Add the server in the controller, as you would a Torch server, and restart it.

Running controller commands on the server needs Magnetar 2.4.3.6 or later.

## How it differs from Torch

- **The controller's settings** (name, description, port, session settings, mods) are applied while the server starts. On Torch they are written to the world first. Here, the world's files change with the next save.
- **Game port:** Magnetar has already opened the port when the plugin starts. If the controller has a different one, the plugin saves it and restarts the server once. If the port is still different after that, or was set on the command line, it logs an error instead. Set the same port where the server is started from.
- **Commands from the controller** run Magnetar chat commands: those of Nexus, other plugins and Magnetar itself. Torch commands do not exist here.
- **Not applied:** Torch plugin management, the whitelist, and Torch's own options such as autostart, restart on crash and updates. Set these up in Magnetar or Quasar. The plugin logs a warning if the controller has Torch plugins or a whitelist for the server.

## How it works

The sync code is not copied. The project compiles the files of `NGPlugin` and `NexusAPI` directly, so a change there reaches both plugins. This folder has only what is specific to Magnetar:

| Path | Contents |
| --- | --- |
| `Main.cs` | Entry point, in place of `NGPlugin/Main.cs` |
| `Compat/` | The Torch types that the shared code uses, built on Harmony and Magnetar's PluginSdk |
| `Config/` | Applies the controller's settings, and the settings page for Quasar |
| `Commands/CommandRoots.cs` | Registers the chat commands with Magnetar |
| `SyncComponents/` | Runs commands sent by the controller |

When you change `NGPlugin`:

- **New files** are included automatically. Put code that only works on Torch in a file named `*.Torch.cs`, which this project leaves out, and its counterpart in this folder.
- **New chat commands** also need an entry in `Commands/CommandRoots.cs`.
- **New uses of Torch's API** need a counterpart in `Compat/`. The build fails until there is one.
- The version number comes from `NGPlugin/manifest.xml`.
