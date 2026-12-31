# TargetCS-Gaming.org

A Windows launcher that keeps Half-Life CS 1.6 and Condition Zero installs in sync with the community: it adds the community server list, updates the game menu, and keeps itself up to date.

## Requirements

- Windows 10 (version 1809) or later, x64
- Steam install of Half-Life (CS 1.6 and/or Condition Zero)
- Nothing else: the installer includes everything the app needs, including the .NET 10 runtime
- For building from source: .NET 10 SDK on Windows

## Using the app

Install with `TargetCS-Gaming-Setup-<version>.exe`. That is the only file players need. It installs per user, so no administrator rights are required, and upgrades replace the previous version in place.

- **Add servers**: shows a preview of every change, then applies it after you confirm. Nothing is written until you do.
- **Restore CS 1.6 / Restore CZ**: returns the game menu to the original version the app first saw.
- **Undo ... update**: goes back one step, to the version before the most recent update.
- **Server list**: each server shows live player count and map when it responds.
- **Auto-start**: if the community suggests it, you are asked once. Your answer is kept on this computer.

Logs are kept in `%APPDATA%\TargetCS-Gaming.org\logs\app.log`.

### Command-line flags

| Flag | Meaning |
| --- | --- |
| `--silent` | Run hidden. Applies community updates and the app self-update without prompts. |
| `--startup` | Used by the auto-start entry. Behaves like `--silent` and exits if nothing changed. |
| `--exit-after-update` | Close the app after the run completes. |

Only one copy runs at a time.

## Security model

The app treats the remote manifest as untrusted input.

- **HTTPS only.** The manifest, game menus, FastDL, theme images and app updates must all be `https://` links. Anything else is dropped and logged.
- **Checked updates.** App updates must include a SHA-256 checksum in the manifest. The download is rejected unless it matches, and it must be a Windows executable.
- **Validated inputs.** Server addresses must be a hostname or IP with an optional port. Names are stripped of control characters and length-limited before they touch the server list file.
- **No remote control of settings.** The manifest can suggest auto-start, but only you can enable it. It cannot turn on silent mode or change other local behavior.
- **Safe update script.** The updater batch file only accepts plain paths, waits for the old process to exit, retries the copy, and restores the old version if the copy fails.
- **Checked menu files.** A downloaded game menu must look like a valid `.res` file, so an error page can't replace it.
- **Atomic writes.** Game menus and the server list are written to a temp file and renamed into place.

The manifest format is described in [docs/MANIFEST.md](docs/MANIFEST.md). The mod format is described in [docs/MODS.md](docs/MODS.md).

## Building and testing

```powershell
dotnet test "tests/TargetCS-Gaming.org.Tests/TargetCS-Gaming.org.Tests.csproj" -c Release
dotnet publish "TargetCS-Gaming.org.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

The test project compiles the app's non-UI code directly, so it runs without the Windows Forms targeting pack. It covers validation, backups and restore, the server list file, the update script, the A2S server query parser, manifest sanitizing and update planning.

Continuous integration (`.github/workflows/build.yml`) runs the tests, publishes a self-contained single-file build, optionally signs it, writes a SHA-256 file, builds the installer, and attaches everything to a GitHub release when a `v*` tag is pushed.

### Releasing

1. Update the `<Version>` in `TargetCS-Gaming.org.csproj` if needed (CI also sets it from the tag).
2. Tag and push: `git tag v1.2.0 && git push origin v1.2.0`.
3. The workflow publishes `TargetCS-Gaming-Setup-<version>.exe` for players, plus `TargetCS-Gaming.org.exe.sha256` for the manifest.
4. Put the new `latestVersion`, `downloadUrl` and `sha256` (from the `.sha256` file) into the manifest.

Optional code signing: add the repository secrets `SIGNING_CERT_BASE64` (a base64 `.pfx`) and `SIGNING_CERT_PASSWORD`. Without them the build is unsigned and Windows SmartScreen may warn.

## Project layout

```
Program.cs                 Entry point, single-instance check, global error handling
MainForm.cs                UI and user flows (thin; logic lives in Services)
Services/
  UpdateCoordinator.cs     Builds the change preview and applies it safely
  ManifestService.cs       Downloads and sanitizes the manifest
  ManifestValidator.cs     Treats the manifest as untrusted input
  FileUpdater.cs           Menu download, stock/undo backups, atomic replace
  BackupStore.cs           Stock copy and capped snapshot history
  FavoriteManager.cs       Reads and writes ServerBrowser.vdf
  SelfUpdateService.cs     Verified app download and update launch
  UpdateScriptBuilder.cs   Builds the safe update batch file
  A2SInfoParser.cs         Parses Source/GoldSrc server info replies
  ServerStatusService.cs   Live server status over UDP
  ThemeManager.cs          Theme background with a safe cache
  GameDetector.cs          Steam and game folder detection
Helpers/                   Validation, URL and hash checks, small utilities
Models/                    Manifest and settings types
tests/                     Unit tests (xUnit)
installer/                 Inno Setup script (per-user install, no admin needed)
```

## Known limitations

- The Windows Forms UI is compiled against a stand-in in the development environment, but has not been run on Windows yet. Please smoke-test a build on Windows before release.
- The server-list writer keeps the original insertion point in `ServerBrowser.vdf`. Confirm on a real file that new entries land in the expected block.
- Game menus must be served over HTTPS. Existing menu links that use plain HTTP will be ignored until they are moved to HTTPS.
- Without a code-signing certificate, Windows will show an "unknown publisher" warning. The SHA-256 check still protects the self-update.
