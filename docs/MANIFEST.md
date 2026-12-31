# Update manifest

The app downloads this JSON file on every start from `https://dashboard.targetcs-gaming.org/app/manifest.json`. Every value is untrusted: the app validates it, drops anything unsafe, and writes a line to the log for each thing it ignores.

## Example

```json
{
  "version": "2026.12.31-1",
  "cs16": { "gameMenuUrl": "https://dashboard.targetcs-gaming.org/files/cs16/GameMenu.res" },
  "czero": { "gameMenuUrl": "https://dashboard.targetcs-gaming.org/files/czero/GameMenu.res" },
  "servers": [
    { "name": "TargetCS #1", "address": "203.0.113.10:27015" },
    { "name": "TargetCS #2", "address": "203.0.113.11" }
  ],
  "theme": {
    "name": "winter",
    "backgroundUrl": "https://dashboard.targetcs-gaming.org/files/theme/bg.png",
    "accentColor": "#4FC3F7"
  },
  "fastDl": { "enabled": true, "baseUrl": "https://fastdl.targetcs-gaming.org/" },
  "startup": { "autoStart": false },
  "selfUpdate": {
    "enabled": true,
    "latestVersion": "1.1.0",
    "downloadUrl": "https://dashboard.targetcs-gaming.org/files/app/TargetCS-Gaming.org.exe",
    "sha256": "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef",
    "releaseNotes": "Safer updates and live server status."
  }
}
```

## Fields

| Field | Rules |
| --- | --- |
| `version` | Required, up to 32 characters. Changing it triggers a community update run. |
| `cs16.gameMenuUrl`, `czero.gameMenuUrl` | Optional. Must be `https://`. Downloaded to a temp folder, validated, then installed. |
| `servers[]` | Up to 500 entries. `address` must be `host` or `host:port` (default port 27015). Duplicates and invalid entries are dropped. `name` is limited to 64 characters with control characters removed. |
| `theme.backgroundUrl` | Optional. Must be `https://`. Images are cached locally. |
| `theme.accentColor` | Optional HTML colour, for example `#4FC3F7`. Invalid values fall back to white. |
| `fastDl.enabled`, `fastDl.baseUrl` | Enabled only when `baseUrl` is `https://`. |
| `startup.autoStart` | Advisory. The user is asked once; the manifest cannot enable auto-start by itself. |
| `selfUpdate.enabled` | Only active when `downloadUrl` is `https://` **and** `sha256` is a 64-character hex SHA-256 of the executable. Otherwise it is turned off. |
| `selfUpdate.latestVersion` | Compared as a version number. Only newer versions are offered; downgrades are ignored. |
| `selfUpdate.releaseNotes` | Shown to the user, truncated to 1000 characters. |

### Removed fields

`startup.silentMode` and `startup.exitAfterUpdate` used to be applied from the manifest. They are now ignored, so a manifest can no longer change how the app runs on a player's computer.

## Publishing a release

The release workflow writes `TargetCS-Gaming.org.exe.sha256` next to the executable. Copy the hash from that file into `selfUpdate.sha256`, and publish the exact same `.exe`. Changing the file after the hash is recorded will cause every client to refuse the update.
