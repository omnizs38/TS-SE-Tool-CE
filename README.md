# TS-SE Tool CE — Truck Simulator Save Editor

**English** | [Русский](README.ru.md)

Small tool for editing save files of **Euro Truck Simulator 2** and **American Truck Simulator**.

![Main window](docs/screenshots/main-window.png)

## Features

* Custom paths for save files, local and Steam Cloud profiles.
* Edit player level, XP and skills.
* Edit the money on the account.
* Edit Coaches DLC progress: coach experience and skills, statistics, bus stops and job log.
* Edit and share saved user colors for trucks and trailers.
* Visit cities and unlock cargo from discovered cities.
* Buy and/or upgrade garages.
* Repair and/or refuel trucks, repair trailers.
* Create custom jobs for the Freight market and basic edits for the Cargo market.
* Share truck paint jobs, truck positions, GPS paths and Convoy Control packs.

## Supported game versions

| Game | Save version | Game version |
|------|--------------|--------------|
| Euro Truck Simulator 2 | 61 – 105 | 1.43.x – 1.62.x |
| American Truck Simulator | 61 – 105 | 1.43.x – 1.62.x |

Older saves are still readable. Blocks and fields added by newer game versions are preserved as-is
when saving, so unknown data is not lost.

## Requirements

* Windows x64.
* [.NET 11 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/11.0).
* Runtime assets (`img`, `lang`, `gameref`) that ship with the release archive.

## Build

```powershell
dotnet build "TS SE Tool.sln" -c Release
```

The application is a self-contained folder: copy the build output next to `img`, `lang`, `gameref`
and `updater`.

## Updates

The app checks for updates on startup (once per 24 hours) and can download and install a new version
with one click.

* Update feed: `https://github.com/omnizs38/TS-SE-Tool-CE/releases/latest/download/fileData.txt`
* The archive is downloaded from the GitHub release CDN with parallel range requests (up to 6
  connections, single-stream fallback) and verified with SHA-512 before installation.
* `updater.exe` replaces the files after the app exits.

![About window](docs/screenshots/about-box.png)

### Publishing a release

1. Bump `AssemblyVersion` in `TS SE Tool/Properties/AssemblyInfo.cs` so it matches the new tag.
2. Build `Release` and prepare the distribution folder (`TS SE Tool.exe`, DLLs, `updater\`, `img\`,
   `lang\`, `gameref\`). Unpack `runtime/gameref-cache.zip` over `gameref\` so
   `gameref\cache\<game>\*.db` exists; the old `.sdf` files are not read.
3. Pack it as `TS.SE.Tool.<version>.zip`.
4. Generate the feed file next to the archive: `updater.exe path\to\TS.SE.Tool.<version>.zip`
   — this creates `fileData.txt` with the file name and its SHA-512.
5. Create a GitHub release whose tag matches the version and attach **both** `fileData.txt` and the
   `.zip` as assets. The app resolves `releases/latest/download/fileData.txt` automatically.

The repository contains source code only; `img`, `lang` and `gameref` are distributed with releases.

## Releases

Each GitHub release contains:

* `TS.SE.Tool.<version>.zip` — portable build (requires the .NET 11 Desktop Runtime); unpack and run.
* `TS-SE-Tool-CE-<version>-win-x64.exe` — self-contained single file, no .NET installation needed. On
  first run it unpacks `img`, `lang` and `gameref` next to itself.
* `SHA256SUMS.txt` — SHA-256 of the archive and the executable.
* `fileData.txt` — update feed with the SHA-512 of the archive.

Releases are built by GitHub Actions (`.github/workflows/release.yml`) on every `v*` tag. The workflow
also scans the binaries on VirusTotal and puts the report links into the release notes.

## Authors

* Original author: **LIPtoH** — <liptoh.codebase@gmail.com> — https://github.com/LIPtoH/TS-SE-Tool
* Maintainer: **omnizs38** — https://github.com/omnizs38/TS-SE-Tool-CE

## Disclaimer

Back up your save files before editing. This tool modifies game saves directly; the author is
not responsible for corrupted, lost or otherwise damaged saves, profiles or game progress.

## License

Apache License 2.0 — see [LICENSE](LICENSE). Original copyright notices are kept, see [NOTICE](NOTICE).

## Third-party

* [SII Decrypt (C++)](https://github.com/liam-dong/SII-Decrypt-cpp) — MIT, see
  [LICENSES/SII_Decrypt.txt](LICENSES/SII_Decrypt.txt).
