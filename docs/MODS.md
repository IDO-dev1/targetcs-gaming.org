# Mods: publishing guide

Mods are data files (sprites, sounds, models, textures, maps, media) packed as a tar or tar.gz archive. You host the archive on any HTTPS server and list it in the mod catalog. The launcher downloads it, checks its SHA-256, unpacks it into a staging folder, validates every entry, then installs it into the game folder with a backup of anything it replaces.

## Archive layout

Paths must begin with the game folder, then an allowed asset folder:

```
cstrike/sprites/hud-minimal.spr
cstrike/sound/hud/beep.wav
cstrike/gfx/env/sky_custom.tga
```

| Folder | Allowed files |
| --- | --- |
| `sprites` | `.spr` |
| `sound` | `.wav` (subfolders allowed) |
| `models` | `.mdl` |
| `gfx` | `.bmp`, `.tga` |
| `maps` | `.bsp` |
| `media` | `.avi`, `.mpg` |

Game folders: `cstrike` and `czero`.

## Refused, always

- Code: `.dll`, `.exe`, `.gam`, and anything else not on the list above.
- Configs and menus: `.cfg` and `.res`. The game runs commands from these, so they could change settings or run arbitrary commands. Menu changes go through the separate GameMenu update instead.
- Links, devices, and special tar entries.
- Absolute paths, `..`, backslashes, empty segments, trailing dots or spaces, and Windows reserved names such as `CON`.
- Archives with more than 2000 files, a file over 50 MB, or more than 500 MB unpacked.
- Two entries with the same path.

If any entry breaks a rule, the whole mod is refused. Nothing is partly installed.

## Catalog entry

The catalog is a JSON file on your dashboard. Entries that break a rule are dropped and logged.

```json
{
  "schemaVersion": 1,
  "mods": [
    {
      "id": "hud-minimal",
      "name": "Minimal HUD",
      "version": "1.2.0",
      "author": "you",
      "license": "CC-BY-4.0",
      "description": "Cleaner HUD sprites.",
      "archiveUrl": "https://files.example.com/mods/hud-minimal-1.2.0.tar.gz",
      "archiveSha256": "64 hex characters",
      "archiveFormat": "tar.gz",
      "gameFolder": "cstrike",
      "conflicts": ["hud-classic"],
      "serverCompatibility": "check-server-rules"
    }
  ]
}
```

- `id`: 2 to 40 lowercase letters, digits, or hyphens. It must be unique.
- `archiveFormat`: `tar` or `tar.gz`.
- `serverCompatibility`: `compatible`, `check-server-rules`, or `unknown`. Shown to the player before install. Use `check-server-rules` for any mod that changes models or sprites, because some servers block them.
- `conflicts`: ids of mods that can't be enabled at the same time.

## Creating an archive

```bash
tar -czf hud-minimal-1.2.0.tar.gz cstrike/
sha256sum hud-minimal-1.2.0.tar.gz   # put this value in archiveSha256
```

Put only files you made or are licensed to redistribute in the archive.

## What the launcher does

1. Downloads the archive over HTTPS, stops if it exceeds the size limit, and checks the SHA-256.
2. Unpacks into a temporary folder and validates every entry.
3. Checks for conflicts with installed mods.
4. Backs up any file it will replace, then writes the new files. A file that can't be written rolls back everything the install has already written.
5. Records every file it touched in `installed-mods.json`.

Uninstall reverses exactly what the journal recorded. A file the player edited after install is left in place and reported, rather than overwritten. Disable and enable work from the cached archive.
