# ValheimMods

A monorepo of three [BepInEx](https://github.com/BepInEx/BepInEx) plugin mods for the game **Valheim**, written in C# as legacy (non-SDK) .NET Framework class libraries. Each project compiles to a `.dll` that is loaded into the running game by BepInEx and uses HarmonyLib for runtime patching.

| Mod | Project dir | Target framework | Status |
|---|---|---|---|
| Configurable Fire (`goonlou.ConfigurableFire`) | `ConfigurableFuel/` | .NET Framework 4.5.2 | Released |
| LockPortalTag | `LockPortalTag/` | .NET Framework 4.7.2 | WIP |
| MultiFarmDrops | `MultiFarmDrops/` | .NET Framework 4.7.2 | WIP |

All three projects are tied together by `ValheimMods.sln`. Dependencies are **vendored DLLs** committed under each project's `libs/` folder (BepInEx, 0Harmony, Unity assemblies, Valheim game assemblies) and referenced via `<HintPath>` — there is no NuGet/package-manager restore step.

## Cursor Cloud specific instructions

- **Build toolchain:** This is a .NET Framework project, not .NET (Core) / SDK-style. It is built on Linux with **Mono's `xbuild`** (the `dotnet` SDK cannot build these legacy non-SDK `.csproj` targeting full .NET Framework with vendored `HintPath` references). `mono-complete` (provides `xbuild` + .NET Framework reference assemblies) is installed by the update script.
- **Build the whole solution:** `xbuild ValheimMods.sln /p:Configuration=Release` (or `Debug`). Output DLLs land in each project's `bin/Release/` (or `bin/Debug/`). `bin/` and `obj/` are gitignored.
- **Build a single mod:** e.g. `xbuild ConfigurableFuel/ConfigurableFire.csproj /p:Configuration=Release`.
- **Expected build warnings (safe to ignore):** `TargetFrameworkVersion 'v4.7.2' not supported by this toolset` (xbuild reports ToolsVersion 14.0 but still compiles fine) and `Reference 'PresentationFramework' not resolved` for `LockPortalTag` (WPF assembly isn't actually used by the compiled code). The build still reports `0 Error(s)` and produces valid assemblies.
- **No `msbuild` command:** Ubuntu's `mono-complete` ships `xbuild`, not `msbuild`. Use `xbuild`.
- **There are no automated tests, no lint config, and no runnable server/app.** The "application" is the game mods themselves; true end-to-end testing requires a licensed Valheim install + BepInEx (not available in this environment). The meaningful dev/CI signal is a clean compile producing the plugin DLLs.
- **Verifying a built plugin:** `monodis --customattr <path-to>.dll | grep BepIn` shows the `[BepInPlugin]`/`[BepInProcess]` attributes, confirming the DLL is a valid loadable BepInEx plugin.
- **Manual install/run (only on a real Valheim machine):** install BepInEx into the Valheim game folder, copy the built `<Mod>.dll` into `Valheim/BepInEx/plugins`, then launch the game. See `ConfigurableFuel/README.md` for details.
