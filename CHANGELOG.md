# Changelog

## v1.0.5-1 (2026-12-31)

- **Distribution**: public source repository, single-file Windows EXE in
  `release/`, SHA-256 checksums, MIT license, and third-party notices. No game
  artwork or fonts are bundled.
- **Timing**: 10-second enemy wave calculation for unlisted maps when only the
  enemy interval is missing. Explicit server values and listed-map intervals
  take priority.
- **Detection**: local demo and log reader for map, team, clock, and wave
  intervals; HUD digit recognition and rollover detection with automatic sync
  on unlisted maps; Mouse 5 manual enemy wave mark.
- **Overlays**: built-in Vulkan layer (`SpawnHUD.dll`, compiled from
  `source/native/timer.c`) and RTSS output for OpenGL1 and Rend2.
- **Team chat**: customizable message template with `~` marking estimated
  intervals, sent on a configurable key.
- **Launcher**: game path detection and selection, renderer guide, timer color
  and position settings, and built-in self-tests (`.\build.ps1 -Test`).
