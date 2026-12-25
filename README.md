# gen.emu.sharp
A rewrite of the [generate_emu_config](https://gitlab.com/Mr_Goldberg/goldberg_emulator/-/tree/master/scripts) tool by Mr.Goldberg in C#, credits to them for the original tool.  

## Changes
* Outputs follow the `gse_fork_tools/generate_emu_config` layout: `_OUTPUT/<appid>/` containing `steam_settings/` and `steam_misc/`
* Copies layered `_DEFAULT` presets (`_DEFAULT/0`, selected `-def1`…`-def5`, then optional `_DEFAULT/<appid>`) before applying app-specific values; embedded defaults are included in the binary
* Preserves the commented config templates while updating DLC entries, cloud-save directories, and network/cloud-dir switches
* Generates modern GSE stats/achievements schema files: `achievements.json` with `_group`, `_bit` and normalized `progress`, `stats.json` with `_group`, native `achievements.sets.json`, and raw SteamHunters `achievements.sh.json` fallback when native groups are unavailable
* Achievements icons are written to `steam_settings/img/` with GSE default locked/unlocked fallback images
* Generates extra emulator and DLC-unlocker configs under `steam_misc/extra_crk/`: CODEX, RUNE, TENOKE, OnlineFix, ALI213, CreamAPI, SmokeAPI v4 and Smoke v5
* Packages Achievement Watcher schemas into `steam_misc/extra_acw/extra_acw.zip` when `-acw` is given
* Supports the Python generator switch aliases (`-img`, `-scr`, `-vids_low`, `-vids_max`, `-emu_all`, `-def1`…`-def5`, `-rel_out`, `-rel_raw`, `-clr`, `-name`, `-skip_*`, etc.) alongside the existing long options
* Supports `my_login.txt` and `GSE_CFG_USERNAME` / `GSE_CFG_PASSWORD` credentials; encrypted login tokens are still retained in `credentials/`
* Parses and generates all common controller, inventory, UFS, branch, depot, DLC and stats/achievements data
* Automatically finds top reviewer IDs and extends built-in owner IDs from `top_owners_ids.txt` to query stats/achievements schemas

## Generated output
By default the generator writes to `./_OUTPUT/<appid>/` next to the executable. `-name` uses `<safe app name> _ <appid>` as the folder name, `-rel_out` writes `_OUTPUT` relative to the current directory, and `-rel_raw` writes directly into the current directory.

The generated folder contains:

* `steam_settings/` — app id, presets/configs, languages, branches, depots, inventory, controller configs, achievements/stats and their group sidecars
* `steam_misc/app_info/` — raw app product info, DLC product info, app details, launch config, UFS config and supported languages
* `steam_misc/extra_crk/` — optional configs for other emulators/DLC unlockers
* `steam_misc/extra_acw/extra_acw.zip` — optional Achievement Watcher package
* `steam_misc/app_images/`, `steam_misc/app_screens/`, `steam_misc/app_videos/` — optional media assets

## Example
* console.gen.emu.cfg
  ```shell
  console.gen.emu.cfg 420 730 227300 -v --icons --imgs -scr -vids_max -emu_all -acw
  ```
* console.vdf.parser
  ```shell
  console.vdf.parser path/to/file_1.vdf path/to/file_2.vdf 
  ```
* console.stats.schema
  ```shell
  console.stats.schema path/to/UserGameStatsSchema_480.bin path/to/UserGameStatsSchema_730.bin
  ```

## Compatibility switches
Python-style switches are normalized to the equivalent options:

| Switch | Effect |
| --- | --- |
| `-def1` … `-def5` | choose `_DEFAULT/<preset>` folder |
| `-name`, `-clr`, `-rel_out`, `-rel_raw` | output folder naming, cleanup and relative modes |
| `-anon`, `-tok`, `-find` | anonymous login, persist token, appid search |
| `-img`, `-scr`, `-vids_low`, `-vids_max`, `-scx` | media downloads, Screenshots, videos and Steam Card Exchange assets |
| `-cdx`, `-cdx_sc`, `-cdx_all`, `-rne`, `-rne_steak`, `-rne_sc`, `-rne_all` | CODEX/RUNE configs |
| `-tenoke`/`-tnk`, `-onlinefix`/`-onfix`, `-ali213`, `-creamapi`/`-cream`, `-smokeapi`, `-smoke`/`-smoke_v5`, `-smoke_all` | extra emulator configs |
| `-emu_all` | all extra emulator configs |
| `-acw` | Achievement Watcher schemas and zip |
| `-skip_ach`, `-skip_con`, `-skip_inv`, `-skip_cld` | skip achievements, controller, inventory or cloud-save directories |

## Help page
```shell
console.gen.emu.cfg --help
```

## Building
All projects prefixed with `console.` are meant be executed as console apps.

```shell
dotnet clean
dotnet restore
dotnet build
```
Output will be inside: `./console.gen.emu.cfg/bin/Debug/<DOTNET_VERSION>/`

## Publishing and packaging a release binary
`dotnet` allows building a self-contained release binary for any OS, even for ones other than your current OS.
These binaries are independent on dotnet runtime, so users do not need to install dotnet.

`dotnet` calls this process `publishing` but it has nothing to do with uploading the binaries to an online storage/host, or even using any form of credentials. Just a misleading name for a simple "release build".

The project has publishing profiles set-up and ready for use.

### For Linux

```shell
dotnet publish /p:PublishProfile=linux-x64.pubxml
```

### For Windows

```shell
dotnet publish /p:PublishProfile=win-x64.pubxml
```

Output will be inside `./console.gen.emu.cfg/bin/Release/publish/<OS_IDENTIFIER>/`

## Third-party credits
* [SteamKit](https://github.com/SteamRE/SteamKit)
* [ValveKeyValue](https://github.com/ValveResourceFormat/ValveKeyValue)
* [CommandLineParser](https://github.com/commandlineparser/commandline)
