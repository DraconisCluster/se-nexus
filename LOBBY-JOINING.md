# Lobby joining

In the Windows controller, open **Settings > Lobby Joining** and use **Stay in lobby when joining**.

- Checked (`true`): players who join any lobby on this controller remain there and can choose a server through the existing transfer options.
- Unchecked (`false`): the existing automatic transfer to the player's last server is used, including the existing availability, capacity and whitelist checks.

This is a controller-wide setting. It applies to every configured lobby, including controllers that manage both sectored clusters and standalone servers. It does not change clustering, synchronization, manual transfers or direct connections to a game server.

The checkbox automatically saves to `Configs/NexusControlConfig.cfg`:

```xml
<StayInLobbyWhenJoining>true</StayInLobbyWhenJoining>
```

Existing configs without this element default to `false`, preserving their current behavior. The saved value is loaded at controller startup. Change it through the GUI while the controller is running, or edit the config while the controller is stopped.

The controller reads the setting for each lobby redirect request. When enabled, it returns destination ID `0`, which existing lobby plugins already interpret as no automatic transfer. Players' last-server records in PostgreSQL are preserved. Only the Windows controller needs updating for this feature; the existing Torch lobby plugin and network message format are unchanged. A transfer already queued by the plugin before enabling the checkbox can still finish.

## Verification

From the repository root on Windows with a .NET SDK that supports .NET 8:

```powershell
dotnet build NGController/NGController.csproj --configuration Debug
dotnet run --project Tests/LobbyJoiningChecks -- <output-directory>
```

The verification executable uses the real controller configuration, persistence, protocol serialization, redirect handler and Settings page. It checks legacy defaults, automatic save/reload of both values, successful no-redirect replies for multiple lobby IDs without a database, malformed request handling, the existing SQL requirement when unchecked, and two-way checkbox binding. It also writes a Settings preview PNG.

These checks do not start PostgreSQL, Torch or a game client. Before live rollout, confirm a returning player stays in the lobby when checked and returns to the remembered server when unchecked on a staging controller.
