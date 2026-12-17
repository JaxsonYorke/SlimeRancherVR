# SlimeRancherVR

An experimental [BepInEx 5](https://github.com/BepInEx/BepInEx) + [Harmony](https://github.com/pardeike/Harmony) plugin that aims to make the **full** retail game of *Slime Rancher* playable in VR.

The official "VR Playground" build is only a small sandbox. This project takes the real game (Unity 2019.4, Mono) and adapts its camera, input and UI for VR. It targets **Meta Quest 2 used as a PC VR headset** (Link / Air Link) through OpenVR / SteamVR. Nothing runs on the headset itself.

> **Status: early and experimental. It is not playable yet.**
> The game renders in the headset with head tracking, in the menu world and on the ranch. Everything else is still to do.

## Progress

- [x] Plugin loads through BepInEx and Harmony patches fire
- [x] OpenVR enabled in the game copy; the game renders in the headset
- [x] Head tracking drives the camera
- [ ] Body yaw follows the head (currently only the mouse turns the body)
- [ ] Controller input and vacpack aiming
- [ ] World-space menus and HUD (the game's overlay canvases are invisible in VR)
- [ ] VR locomotion and turning
- [ ] Correct vacpack scale
- [ ] Comfort and performance options
- [ ] Compatibility with the SRMP multiplayer mod

## Requirements

- A legitimately owned copy of *Slime Rancher* (Steam, app 433340)
- [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (5.4.x, 64-bit Mono) installed in a **separate copy** of the game
- SteamVR
- A PC VR headset. Only the Quest 2 via Link / Air Link has been tried.
- .NET SDK (the plugin targets `net472`)
- Python 3 with [UnityPy](https://github.com/K0lb3/UnityPy), for the one-time VR data patch

## Setup

> **Never run this against your normal Steam install.** Work in a copy of the game folder. Some of the steps below modify game data files.

1. **Copy the game.** Duplicate your *Slime Rancher* folder somewhere else. `scripts/setup-game-copy.ps1` can help with this.
2. **Install BepInEx 5** into the copy by extracting it next to `SlimeRancher.exe`. Launch the game once to generate the `BepInEx` folders.
3. **Point the build at your copy.** Copy `local.props.example` to `local.props` (gitignored) and set `GameDir`:
   ```xml
   <Project>
     <PropertyGroup>
       <GameDir>C:\Path\To\Your\SlimeRancher-Copy</GameDir>
     </PropertyGroup>
   </Project>
   ```
4. **Enable OpenVR in the copy (one time).** The retail game ships with no VR devices configured. Unity reads that list from `globalgamemanagers` before any mod code runs, so a plugin alone can't change it:
   ```powershell
   python -m venv .venv
   .\.venv\Scripts\pip install UnityPy
   .\.venv\Scripts\python.exe -I tools\enable_vr.py "C:\Path\To\Your\SlimeRancher-Copy"
   ```
   This adds `OpenVR` to `enabledVRDevices` (the original is kept as `globalgamemanagers.orig`) and copies `openvr_api.dll` from the game's own `VRPlayground` build.
   The `Oculus` device is deliberately not enabled. It needs a newer `OVRPlugin.dll` than the Playground ships with.
5. **Start your VR runtime first.** Connect the Quest with Link / Air Link, start SteamVR, and wait until it shows the headset. If SteamVR isn't running when the game starts, OpenVR fails with `VRInitError_Init_ShuttingDown (119)`.

## Build and run

```powershell
.\scripts\run.ps1            # build, deploy, launch, follow the log
.\scripts\run.ps1 -NoLaunch  # build and deploy only
```

In VS Code, `Ctrl+Shift+B` runs the same build task.

Every build copies `SlimeRancherVR.dll` into `<GameDir>\BepInEx\plugins\SlimeRancherVR\`. Plugins load at game start, so restart the game after each build. A successful load logs `SlimeRancherVR 0.1.0 loaded` in `<GameDir>\BepInEx\LogOutput.log`.

## Repository layout

| Path | Contents |
|---|---|
| `src/SlimeRancherVR/` | The plugin. `Plugin.cs` is the entry point, `Patches/` holds Harmony patches, and `Experiments/` holds probes such as `XrProbe`. |
| `scripts/` | `run.ps1` (build, launch, log), `log.ps1`, `setup-game-copy.ps1` |
| `tools/enable_vr.py` | One-time data patch that enables OpenVR in a game copy |
| `docs/` | Design notes, research findings and a development log. See `HANDOFF.md`. |

## Finding what to patch

Decompile `<GameDir>\SlimeRancher_Data\Managed\Assembly-CSharp.dll` with [ILSpy](https://github.com/icsharpcode/ILSpy) (`dotnet tool install -g ilspycmd`). The Playground build in `<GameDir>\VRPlayground\` is also worth decompiling to see how the developers wired in VR. Only patch code you have actually read.

## Documentation

- [`docs/HANDOFF.md`](docs/HANDOFF.md): project state, verified findings, decisions and a dated journal
- [`docs/NEXT_STEPS_PLAN.md`](docs/NEXT_STEPS_PLAN.md): milestones and open hypotheses

## Contributing

Issues and PRs are welcome, but the project is at an early, exploratory stage. Findings are tagged as *verified* or *hypothesis* in the docs. Please keep to that convention, and open an issue before starting anything large.

## Disclaimer

This is an unofficial fan project and is **not affiliated with or endorsed by Monomi Park**. *Slime Rancher* is a trademark of its owners. This repository contains only original plugin source and tooling. It does not include game files, decompiled game code or other game assets. You must own the game to use it.

## License

No license has been chosen yet, so all rights are reserved by default. Add a `LICENSE` file (MIT is a common choice for mods) before inviting contributions.
