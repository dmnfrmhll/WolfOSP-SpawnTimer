# Contributing

Thanks for inspecting or improving WolfOSP SpawnTimer.

- **Report a bug**: open an issue with your Windows version, WolfOSP renderer
  (Vulkan / OpenGL1 / Rend2), steps to reproduce, and the relevant log snippet.
  Do not upload private demo files or server credentials.
- **Suggest a map interval**: include the map name and both team wave intervals,
  with a source or demo log if available. Edit `source/assets/SpawnMaps.txt` and
  run the map tests.
- **Code changes**: keep changes in `source/`, run
  `powershell -ExecutionPolicy Bypass -File .\build.ps1 -Test` from `source/`,
  and make sure the self-tests and map checks pass before opening a pull
  request.
- **Legal**: do not add Return to Castle Wolfenstein or WolfOSP game assets
  (fonts, textures, maps, sounds, or executables) to this repository.

By contributing, you agree that your contribution is licensed under the
project's [MIT License](LICENSE).
