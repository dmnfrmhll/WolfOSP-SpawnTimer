# Read the code

[Download the Windows EXE](https://raw.githubusercontent.com/dmnfrmhll/WolfOSP-SpawnTimer/main/release/WolfOSP-SpawnTimer.exe) · [Player instructions](../README.md) · [Download the interactive guide](docs/Guide.html?raw=true)

## Where to start

| Feature | Source |
| --- | --- |
| Countdown, input and desktop overlay | [SpawnTimer.cs](src/SpawnTimer.cs) |
| 10-second calculation and automatic sync | [SpawnEstimate.cs](src/SpawnEstimate.cs) |
| Team and map detection | [Demo and log reader](src/meta.cs) · [Map intervals](assets/SpawnMaps.txt) |
| HUD recognition | [Screen capture](src/dx.cs) · [Digit reader](src/reader.cs) |
| Team messages and game bindings | [TeamChat.cs](src/TeamChat.cs) |
| Launcher and settings | [GameLaunch.cs](src/GameLaunch.cs) · [Brand.cs](src/Brand.cs) |
| Vulkan | [Layer code](native/timer.c) · [Bundled resources](src/Portable.cs) |
| OpenGL1 and Rend2 | [RTSS startup](src/RtssLaunch.cs) · [RTSS output](src/Riva.cs) |
| Checks | [Map and timing tests](tests/VerifyMaps.cs) · [Overlay tests](tests/RegressionTest.cs) |
| Legal notices | [Project license](../LICENSE) · [Third-party notices](../NOTICE) |

The interactive guide opens locally in a browser. It includes a calculator and a searchable map table.

## Build from source

In Windows PowerShell with .NET Framework 4.8, run the following from the source folder.

```powershell
.\build.ps1 -Test
```

The output is `build\release\WolfOSP-SpawnTimer.exe`. The default build embeds the included Vulkan DLL. To recompile that DLL with LLVM, use `.\build.ps1 -Native -Test` with clang and lld-link available.

The automated tests cover timing, map values and overlay setup. Fullscreen visibility needs a separate in-game check.

## Third-party files

The project's original code is licensed under the [MIT License](../LICENSE).
Bundled Khronos Vulkan headers are Apache-2.0; see the [included notices](licenses/),
the [project NOTICE](../NOTICE), and the license headers in [native](native/).
No Return to Castle Wolfenstein or WolfOSP game files are included.
