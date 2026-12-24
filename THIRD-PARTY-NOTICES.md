# Third-party notices

Nexus includes or depends on the third-party components below. Each is under its own license, not the Nexus [LICENSE](LICENSE). The full license texts are linked. When you redistribute Nexus binaries, include this file.

Space Engineers, Torch, Magnetar, and their assemblies are not included in this repository or in Nexus releases.

## NGPlugin (Torch plugin)

| Component | License | Source |
| --- | --- | --- |
| SeamlessClient | MIT | https://github.com/Casimir255/SeamlessClient |
| Harmony (Lib.Harmony) | MIT | https://github.com/pardeike/Harmony |
| NetMQ | LGPL-3.0 | https://github.com/zeromq/netmq |
| AsyncIO | MPL-2.0 | https://github.com/somdoron/AsyncIO |
| NaCl.Net | MPL-2.0 | https://github.com/somdoron/nacl.net |
| protobuf-net | Apache-2.0 | https://github.com/protobuf-net/protobuf-net |
| Microsoft.CodeAnalysis (Roslyn) | MIT | https://github.com/dotnet/roslyn |
| Microsoft.Extensions.DependencyInjection, System.* packages | MIT | https://github.com/dotnet/runtime |

## NgPlugin.Magnetar (Magnetar plugin)

| Component | License | Source |
| --- | --- | --- |
| SeamlessClient (message and utility code) | MIT | https://github.com/Casimir255/SeamlessClient |
| Torch (message format of Torch.Mod) | Apache-2.0 | https://github.com/TorchAPI/Torch |
| NetMQ | LGPL-3.0 | https://github.com/zeromq/netmq |
| AsyncIO | MPL-2.0 | https://github.com/somdoron/AsyncIO |
| NaCl.Net | MPL-2.0 | https://github.com/somdoron/nacl.net |
| Microsoft.Extensions.*, Microsoft.Bcl.*, System.* packages | MIT | https://github.com/dotnet |

## NGController (desktop controller)

| Component | License | Source |
| --- | --- | --- |
| NetMQ | LGPL-3.0 | https://github.com/zeromq/netmq |
| AsyncIO | MPL-2.0 | https://github.com/somdoron/AsyncIO |
| NaCl.Net | MPL-2.0 | https://github.com/somdoron/nacl.net |
| protobuf-net | Apache-2.0 | https://github.com/protobuf-net/protobuf-net |
| Lib.Harmony | MIT | https://github.com/pardeike/Harmony |
| Discord.Net | MIT | https://github.com/discord-net/Discord.Net |
| WPF-UI | MIT | https://github.com/lepoco/wpfui |
| CommunityToolkit.Mvvm | MIT | https://github.com/CommunityToolkit/dotnet |
| AutoUpdater.NET | MIT | https://github.com/ravibpatel/AutoUpdater.NET |
| PixiEditor.ColorPicker | MIT | https://github.com/PixiEditor/ColorPicker |
| HtmlAgilityPack | MIT | https://github.com/zzzprojects/html-agility-pack |
| Spectre.Console | MIT | https://github.com/spectreconsole/spectre.console |
| NLog | BSD-3-Clause | https://github.com/NLog/NLog |
| Npgsql, Npgsql.EntityFrameworkCore.PostgreSQL | PostgreSQL | https://github.com/npgsql/npgsql |
| FluentMigrator | Apache-2.0 | https://github.com/fluentmigrator/fluentmigrator |
| Microsoft.EntityFrameworkCore, Microsoft.Extensions.*, Microsoft.CodeAnalysis, System.Management | MIT | https://github.com/dotnet |

## NGController.Web

| Component | License | Source |
| --- | --- | --- |
| MudBlazor | MIT | https://github.com/MudBlazor/MudBlazor |
| Discord.Net | MIT | https://github.com/discord-net/Discord.Net |
| NLog, NLog.Extensions.Logging | BSD-3-Clause | https://github.com/NLog/NLog |

## LGPL and MPL components

NetMQ is licensed under the GNU Lesser General Public License v3.0. AsyncIO and NaCl.Net are licensed under the Mozilla Public License 2.0. Nexus uses the unmodified binaries of these libraries, loaded as separate DLLs (`NetMQ.dll`, `AsyncIO.dll`, `NaCl.dll`). You may replace them with your own compatible builds. Their source code is available at the links above.

- LGPL-3.0: https://www.gnu.org/licenses/lgpl-3.0.txt (with GPL-3.0: https://www.gnu.org/licenses/gpl-3.0.txt)
- MPL-2.0: https://www.mozilla.org/MPL/2.0/

## License texts

- MIT: https://opensource.org/license/mit
- Apache-2.0: https://www.apache.org/licenses/LICENSE-2.0
- BSD-3-Clause: https://opensource.org/license/bsd-3-clause
- PostgreSQL: https://opensource.org/license/postgresql

Copyright notices for each component are in its source repository and in its NuGet package.
