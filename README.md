# WolfOSP SpawnTimer

[![Download EXE](https://img.shields.io/badge/Download-WolfOSP--SpawnTimer.exe-brightgreen?style=for-the-badge)](https://raw.githubusercontent.com/dmnfrmhll/WolfOSP-SpawnTimer/main/release/WolfOSP-SpawnTimer.exe)
[![Source code](https://img.shields.io/badge/Inspect-source%20code-blue?style=for-the-badge)](source/)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue?style=for-the-badge)](LICENSE)

**Windows spawn countdown overlay for `WolfOSP.x86.exe`.** Blue shows your next
spawn; red shows the enemy's next spawn.

> **Looking for the program?** The single file you need is
> **[WolfOSP-SpawnTimer.exe](https://raw.githubusercontent.com/dmnfrmhll/WolfOSP-SpawnTimer/main/release/WolfOSP-SpawnTimer.exe)** in the
> `release/` folder (also attached to the
> [latest GitHub Release](../../releases/latest)). No installer, no extra files
> to download.

![Illustrative preview of the two spawn countdowns](images/timer-preview.png)

*Illustrative preview of the overlay layout and default colors (`#007FFF` blue
for your spawn, `#FF0000` red for the enemy spawn), based on the actual overlay
output produced by the built-in self-test. Not an in-game capture.*

![WolfOSP SpawnTimer launcher window](images/launcher.png)

*The launcher window. Pick your `WolfOSP.x86.exe` with the folder button if it
is not found automatically, then click **RUN GAME**.*

## What it does

- Displays two live countdowns: **blue** = your team's next reinforcement wave,
  **red** = the enemy's next wave. Colors follow your team when you switch sides.
- Reads your team, map, and wave intervals from local WolfOSP demo/log files and
  the visible reinforcement digits. Includes interval tables for listed maps and
  a 10-second wave calculation for unlisted maps.
- Includes a built-in Vulkan overlay, plus RTSS output for OpenGL1 and Rend2.
- Can share enemy spawn times in team chat on a key press, with a customizable
  message template.
- Portable: the EXE embeds its resources and writes only its small Vulkan layer
  helper to `%LOCALAPPDATA%\RTCWSpawnTimer`.

## Start playing

1. **Download [WolfOSP-SpawnTimer.exe](https://raw.githubusercontent.com/dmnfrmhll/WolfOSP-SpawnTimer/main/release/WolfOSP-SpawnTimer.exe)**.
   If GitHub shows a file preview instead of saving it, click **Download raw file**.
   You only need the EXE from this repository.
2. **Vulkan** works with the built-in overlay (no extra tools). For **OpenGL1 or
   Rend2**, [download RTSS](https://www.guru3d.com/download/rtss-rivatuner-statistics-server-download/),
   extract the ZIP, run setup, enable **Show On-Screen Display**, and leave RTSS
   running.
3. Close WolfOSP, open SpawnTimer, and click **RUN GAME**. Use the folder button
   to select `WolfOSP.x86.exe` if prompted. Keep SpawnTimer open while playing.

| Control | Action |
| --- | --- |
| Mouse 5 | Mark an enemy spawn or resync the countdown |
| Mouse 4 | Share enemy spawn times in team chat |
| Timer Settings | Change colors, edit the message, unlock the timers for desktop dragging |

Click either key button to rebind it. Change the team chat key before launching
WolfOSP.

On listed maps, the enemy timer stays at **00** until you mark a wave. On
unlisted maps it starts automatically when the clock and intervals are
available. If the enemy interval is missing, the timer assumes Axis waves are
10 seconds longer than Allies waves. A `~` in team chat marks an estimate.

The launcher enables local demo recording and logging for timing. Recordings
use disk space. Use overlays only where server rules permit.

## Verify your download

```powershell
Get-FileHash .\WolfOSP-SpawnTimer.exe -Algorithm SHA256
```

Compare the result with [release/SHA256SUMS.txt](release/SHA256SUMS.txt).

## Source code and building

All source code is public in **[source/](source/)** so anyone can inspect,
audit, or rebuild the EXE. Start with the [source map](source/README.md), the
[build instructions](source/README.md#build-from-source), and the
[interactive guide](source/docs/Guide.html?raw=true) (includes a 10-second
calculator and a searchable map table).

In Windows PowerShell with .NET Framework 4.8, from the `source` folder:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Test
```

The output is `source\build\release\WolfOSP-SpawnTimer.exe`. Add `-Native` to
recompile the bundled Vulkan layer DLL with clang and lld-link. The build runs
automated timing, map, chat, and overlay self-tests.

## Legal

- Original code is licensed under [MIT](LICENSE).
- Bundled Khronos Vulkan headers are Apache-2.0; see [NOTICE](NOTICE) and
  [source/licenses/Apache-2.0.txt](source/licenses/Apache-2.0.txt).
- No Return to Castle Wolfenstein or WolfOSP game files are included. You must
  supply your own legitimate installation. See [NOTICE](NOTICE) for details.

This tool is provided as-is, without warranty. Use overlays only on servers
where they are allowed.
