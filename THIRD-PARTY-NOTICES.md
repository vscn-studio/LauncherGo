# Third-Party Notices

This file is an audit snapshot for LauncherGo release packages. Complete
license texts are shipped in `THIRD-PARTY-LICENSES/`; this file provides the
package mapping and release checks. When making a release, keep this file,
`NOTICE`, `LICENSE`, and `THIRD-PARTY-LICENSES/` in the distributed package.

Runtime dependency notice audit: 2026-12-04.

`THIRD-PARTY-LICENSES/nuget-packages.json` inventories the runtime NuGet
packages (including transitive dependencies) with their published
copyright, license metadata and repository references. Package-supplied
licenses/notices are retained byte-for-byte in `packages/`, deduplicated by
SHA-256. `upstream-sources.json` maps additional full upstream licenses to the
packages they cover, preferring the repository commits recorded in NuGet.
The generic MIT template is not a replacement for these component notices.

## LauncherGo License

LauncherGo source, first-party embedded mod code and the original code of the official extensions are licensed under MIT.
See `LICENSE`.

## Runtime NuGet Dependencies

The following runtime package inventory was checked from `dotnet list
LauncherGo.slnx package --include-transitive` and local `.nuspec` metadata.

| Component | Version | License metadata found | Source / license |
| --- | --- | --- | --- |
| Avalonia | 12.2.0 | MIT | https://github.com/AvaloniaUI/Avalonia |
| Avalonia.Controls.DataGrid | 12.0.0 | MIT | https://github.com/AvaloniaUI/Avalonia.Controls.DataGrid |
| Avalonia.Desktop | 12.2.0 | MIT | https://github.com/AvaloniaUI/Avalonia |
| Avalonia.FreeDesktop | 12.2.0 | MIT | https://github.com/AvaloniaUI/Avalonia |
| Avalonia.FreeDesktop.AtSpi | 12.2.0 | MIT | https://github.com/AvaloniaUI/Avalonia |
| Avalonia.HarfBuzz | 12.2.0 | MIT | https://github.com/AvaloniaUI/Avalonia |
| Avalonia.Native | 12.2.0 | MIT | https://github.com/AvaloniaUI/Avalonia |
| Avalonia.Remote.Protocol | 12.2.0 | MIT | https://github.com/AvaloniaUI/Avalonia |
| Avalonia.Skia | 12.2.0 | MIT | https://github.com/AvaloniaUI/Avalonia |
| Avalonia.Win32 | 12.2.0 | MIT | https://github.com/AvaloniaUI/Avalonia |
| Avalonia.X11 | 12.2.0 | MIT | https://github.com/AvaloniaUI/Avalonia |
| Avalonia.AvaloniaEdit | 12.0.0 | MIT | https://github.com/AvaloniaUI/AvaloniaEdit |
| Avalonia.Angle.Windows.Natives | 2.1.27548.20260419 | LICENSE file in NuGet package | https://github.com/AvaloniaUI/angle |
| HarfBuzzSharp and native asset packages | 8.3.1.3 | MIT | https://github.com/mono/SkiaSharp |
| MicroCom.Runtime | 0.11.7 | MIT | https://github.com/AvaloniaUI/MicroCom |
| Microsoft.Data.Sqlite.Core | 11.0.0 | MIT | https://github.com/dotnet/efcore |
| ModelContextProtocol.AspNetCore, ModelContextProtocol and ModelContextProtocol.Core | 1.4.2 | Apache-2.0 with upstream MIT transition notice | https://github.com/modelcontextprotocol/csharp-sdk |
| Microsoft.Extensions.AI.Abstractions | 10.5.2 | MIT | https://github.com/dotnet/extensions |
| Microsoft.VisualStudio.Validation | 17.13.22 | MIT | https://github.com/microsoft/vs-validation |
| System.CodeDom and System.Management | 11.0.0 | MIT | https://github.com/dotnet/runtime |
| System.ServiceModel.Primitives | 10.0.652802 | MIT | https://github.com/dotnet/wcf |
| Tmds.DBus.Protocol | 0.94.1 | MIT | https://github.com/tmds/Tmds.DBus |
| Tomlyn | 2.11.1 | BSD-2-Clause | https://github.com/xoofx/Tomlyn |
| Semi.Avalonia | 12.1.0.2 | MIT | https://github.com/irihitech/Semi.Avalonia |
| Semi.Avalonia.DataGrid | 12.0.0 | MIT | https://github.com/irihitech/Semi.Avalonia |
| Lucide.Avalonia | 0.2.32 | MIT; embedded Lucide icon paths are ISC with Feather-derived MIT icons | https://github.com/dme-compunet/Lucide.Avalonia |
| Serilog, Serilog.Enrichers.Thread, Serilog.Extensions.Logging, Serilog.Sinks.File | 4.0.0-10.0.0 | Apache-2.0 | https://github.com/serilog |
| protobuf-net and protobuf-net.Core | 3.2.56 | Apache-2.0 | https://github.com/protobuf-net/protobuf-net |
| SQLitePCLRaw.config.e_sqlite3, SQLitePCLRaw.core, SQLitePCLRaw.provider.e_sqlite3 | 3.0.5 | Apache-2.0 | https://github.com/ericsink/SQLitePCL.raw |
| SQLite native library | 3.53.4 | Public domain | https://sqlite.org/copyright.html |
| Nerdbank.MessagePack | 1.3.29-beta | MIT | https://github.com/AArnott/Nerdbank.MessagePack |
| PolyType | 1.4.1 | MIT | https://github.com/eiriktsarpalis/PolyType |
| SkiaSharp and native asset packages | 3.119.4 | MIT | https://github.com/mono/SkiaSharp |
| ZstdSharp.Port | 0.8.6 | MIT | https://github.com/oleg-st/ZstdSharp |
| NaCl.Net | 0.1.13 | MPL-2.0 | https://github.com/somdoron/NaCl.net |
| AsyncIO | 0.1.69 | Upstream LICENSE.md is MPL-2.0; NuGet metadata does not declare a license field | https://github.com/somdoron/AsyncIO |
| NetMQ | 4.0.4.2 | NuGet license URL points to COPYING.LESSER | https://github.com/zeromq/netmq/blob/master/COPYING.LESSER |
| PDFsharp and PDFsharp-MigraDoc | 6.2.4 | MIT | https://github.com/empira/PDFsharp |

Complete license texts for the table above are in `THIRD-PARTY-LICENSES/`.
Package-specific copyright notices remain the responsibility of the upstream
projects and are preserved by retaining the published package notice files.

The desktop title-bar controls use Lucide.Avalonia. The complete library and
icon-set license texts are in `THIRD-PARTY-LICENSES/upstream/Lucide.Avalonia-0.2.32.txt`
and `THIRD-PARTY-LICENSES/upstream/Lucide-ISC.txt`.

## Inter, Source Han Sans and JetBrains Mono

The interface uses Inter 3.019 and Source Han Sans CN 1.004. The log viewer uses JetBrains Mono 2.304 for Latin text.
Their copyright notices and SIL Open Font License 1.1 are included in `THIRD-PARTY-LICENSES/upstream/LauncherGo-Fonts-OFL.txt`.

## Official extensions

| Extension | First-party license | Additional notices |
| --- | --- | --- |
| ServerAuth | [MIT](plugins/lanchergo-serverauth/LICENSE) | Uses the ServerAuth mod shipped with the launcher. |
| QQ Bot | [MIT](plugins/lanchergo-qqbot/LICENSE) | [OneBot protocol, SQLite dependencies and Server Bridge](plugins/lanchergo-qqbot/NOTICE.md) |
| Server Map | [MIT](plugins/lanchergo-servermap/LICENSE) | [Adapted renderer, routing, icons and web libraries](plugins/lanchergo-servermap/THIRD-PARTY-NOTICES.md) |
| TCP Gateway | [MIT](plugins/lanchergo-gataway/LICENSE) | [Gateway Redirect mod license](plugins/lanchergo-gataway/src/Resources/launchergoredirect/LICENSE.txt) |
| MVL Modpack | [MIT](plugins/lanchergo-mvlmodpack/LICENSE) | Uses the LauncherGo SDK and ASP.NET Core. |

The map extension distributes the web assets with their original licenses under `src/Resources/WebRoot/`. The accompanying `servermap.zip` contains the mod's license and third-party notices.

## Vintage Story API references

The CI build downloads the official Vintage Story server archive only as a
temporary build reference for the embedded mods. LauncherGo does not sell or
redistribute the Vintage Story API itself or the official API assemblies.
Release verification rejects those official assemblies if they appear in a
LauncherGo publish directory. The embedded mods are the project code built
against the API and are distributed under the project's MIT license.

## Development-Only Dependencies

`AvaloniaUI.DiagnosticsSupport` 2.2.1 is referenced with release assets
disabled. Do not publish Debug builds externally without separately auditing
this package, because its NuGet metadata did not expose a license expression or
license file in the local package cache.

Test packages such as `Microsoft.NET.Test.Sdk`, `xunit`,
`xunit.runner.visualstudio`, and their transitive dependencies are not part of
normal runtime release packages.

## Embedded Mods

The embedded mod packages built from this repository are first-party
LauncherGo components:

| Mod id | Package file | License |
| --- | --- | --- |
| launchergoauth | serverauth.dll | MIT |
| serverbridge | serverbridge.dll | MIT |

Each standalone embedded mod ZIP should include `LICENSE.txt` copied from the
repository `LICENSE` file.

The LauncherGo portions are copyright HansJack of VSCN-Studio and distributed
under MIT. Server Bridge incorporates the MIT-licensed LithosProbe by
imtsubaki (tsu). Its copyright and license ship in `LithosProbe-LICENSE.txt`.
`Diagnostics-NOTICES.txt` in the same package covers the Microsoft Diagnostics,
TraceEvent and Microsoft.Extensions assemblies bundled for sampling.

## Release Audit Notes

`scripts/verify-dependency-licenses.ps1` checks source license coverage and
package notice hashes. Release verification also checks published copies.
Refresh the NuGet snapshot with `scripts/update-dependency-license-snapshot.ps1`
after dependency changes and review upstream mappings before release.
Release inventory matching inspects runtime, native, resource and content
assets across restored targets. Compile-only/build-only SDK packages such as
Microsoft.NET.ILLink.Tasks are not distributed application dependencies and
do not require entries for each SDK patch. Any package supplying runtime
assets still requires coverage; package names alone do not exempt SDK tools.

PDF export reads DengXian or SimHei from the Windows fonts directory at runtime;
these font files are not copied into LauncherGo release packages. Their OpenType
`fsType` value was checked as `0x0008`, which permits editable document
embedding. Generated PDF documents may contain embedded font data, subject to
the font license supplied with the user's Windows installation.

`NetMQ` should be treated as an LGPL dependency based on its package license
URL. For single-file releases, verify that the packaging model does not remove
rights normally expected for LGPL-covered libraries, such as notice retention
and a practical way to relink or replace the library where required.
`THIRD-PARTY-LICENSES/GPL-3.0.txt` accompanies LGPL-3.0, which incorporates
GPLv3. License-file checks alone do not establish compliance with source or
relinking obligations; retain source references and review actual packaging
when distributing LGPL/MPL dependencies.

LauncherGo 3.0.0 and ServerHost use the system .NET and ASP.NET Core runtimes.
The release scripts also copy the SDK-provided
`LICENSE.txt` and `ThirdPartyNotices.txt` into every publish root and verify
their presence. They must not be overwritten with project notices.

Debian packages install the project and component notices, licenses and source
references in `/usr/share/doc/launchergo/copyright`.

`guidance_interface.gif` is first-party LauncherGo project content, not a
third-party component. Copyright belongs to HansJack, the LauncherGo project
owner. Keep this notice with repository and release packages that include the
image.

The application icons (`app-icon.svg` and `app-icon.ico`) are also first-party
LauncherGo project content owned by HansJack, the project owner.

## Vintage Story save editor

The Protobuf, TreeAttribute, chunk and inventory readers under `LauncherGo.SaveEditor/Format/VSCore` include code from VS Save Editor, copyright 2026 VS Save Editor contributors (MIT-0, revision `bd16c57`). The material and layer scanning design draws on Vintage Story Material Scanner, copyright 2026 Ateş Ay Aksu (MIT, revision `425bcfa`). The original notices are in [VSSaveEditor.txt](THIRD-PARTY-LICENSES/VSSaveEditor.txt) and [Vintage-Story-Material-Scanner.txt](THIRD-PARTY-LICENSES/Vintage-Story-Material-Scanner.txt).
