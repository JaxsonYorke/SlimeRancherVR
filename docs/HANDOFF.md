# SlimeRancherVR - Handoff document (for any LLM or human picking this up)

Last updated: 2026-12-15. Keep this file current: add to the Journal and Decisions sections as things happen.
Path placeholders (this file is public): `<workspace>` = the folder holding the repo, the game copy and the research folders; `<projects>` = its parent; `<steam-library>` = your Steam library root.

## 1. The project in one paragraph
Slime Rancher (Monomi Park, Unity 2019.4.29f1, Mono, 64-bit, Steam app 433340) has an official "VR Playground" build that is only a small
sandbox, not the full game. Goal: **play the FULL game in VR**, by any means necessary, primarily via a BepInEx 5 plugin
(Harmony patches) in a *separate modding copy* of the game. Target hardware: Meta Quest 2 used as PC VR (Link / Air Link), nothing runs on the headset.
Nice-to-have: compatibility with the SRMP multiplayer mod (later).

## 2. HOW TO BEHAVE (user's standing instructions to the assistant)
The user wants to **learn how to do this**, not just receive a working result. Act as a tutor.
- Teach first: explain the why, define terms on first use, give small steps the user can run and observe.
- **Never claim something you have not verified.** The user cannot tell right from wrong. If unsure, say so and propose an experiment
  (read the decompiled code, run a test, read a log) before asserting. Separate "verified" from "hypothesis" explicitly.
- Do not make assumptions about the game's code; look it up in the decompiled sources (see section 4).
- **"Let's do it together" means the USER WRITES THE CODE.** The assistant explains each concept, gives small snippets/hints, the user types it, builds, reports.
  Do not hand over finished feature files. (Assistant's finished screenshot version is parked at `docs/reference/Screenshotter.claude-version.cs.txt` as a last-resort reference only.)
- Sometimes the assistant should just do a task (the user will say so); default is guiding.
- Save what is learned and decided in this file (and the assistant's memory) so another LLM can continue.
- Never modify the user's normal Steam install; it has a different mod (SRMP). Warn before anything risky/hard to undo.
- Windows 11, PowerShell, VS Code. Never invent game classes/methods; only patch code that has been read.

## 3. Folder map (all under `<workspace>\`)
| Folder | What it is |
|---|---|
| `SlimeRancherVR\` | The plugin repo (git initialised, **no commits yet**). `src\SlimeRancherVR\` (Plugin.cs, Patches\, Experiments\XrProbe.cs), `scripts\` (run.ps1, log.ps1, setup-game-copy.ps1), `tools\enable_vr.py`, `docs\` |
| `SlimeRancherVR-Game\` | The **modding copy** of the game with BepInEx 5.4.23.6 installed (winhttp.dll + doorstop). Also contains `VRPlayground\` (the official VR build). Plugin deploys to `BepInEx\plugins\SlimeRancherVR\` on every build |
| `SlimeRancherVR-Research\` | Decompiled C#: `main-AssemblyCSharp\` (retail game) and `vrplayground-AssemblyCSharp\` (VR build). `vr-only-files.txt` = classes that exist in the VR build but not retail. `venv\`, `tools\`, `export-backups\` |
| `Slime RancherGame Decompuled\` | Another full decompile (ExportedProject, AuxiliaryFiles incl. `path_id_map.json`, GameAssemblies) - folder name has a typo, left as is |
| `SlimeRancherVRPlaygroundDecompiled\` | Another full decompile of the VR playground |

Other paths: retail Steam install `<steam-library>\steamapps\common\Slime Rancher` (DO NOT TOUCH); SteamVR is installed at `<steam-library>\steamapps\common\SteamVR`.
Game log: `<Game>\BepInEx\LogOutput.log`. Unity log: `%USERPROFILE%\AppData\LocalLow\Monomi Park\Slime Rancher\Player.log`.
Build+launch: `.\scripts\run.ps1` from the repo. `local.props` holds `GameDir`.
Tools present: .NET SDKs 6, 9, 10 (the plugin targets net472); `ilspycmd` was NOT found on PATH on 2026-12-15 (decompiles already exist).

## 4. State of the work (VERIFIED by reading files/logs on 2026-12-15)
- BepInEx loads, plugin loads, Harmony patch on `SceneContext.Start` fires. (LogOutput.log)
- Retail game ships with no VR devices enabled. `tools/enable_vr.py` edits `globalgamemanagers` (BuildSettings.enabledVRDevices = ["OpenVR"])
  and copies `openvr_api.dll` from VRPlayground. **This worked**: log shows `supportedDevices (1): [OpenVR]`.
- But in the logged run: `loadedDeviceName=''`, `XRSettings.enabled=False`, `XRDevice.isPresent=False`, and Player.log (2026-12-06) shows
  `XR: OpenVR Error! OpenVR failed initialization with error code VRInitError_Init_ShuttingDown: "VR system shutting down (119)"` (3x at startup).
- SteamVR was not running at that time (no vrserver/vrmonitor processes seen on 2026-12-15 either). **HYPOTHESIS (untested)**: error 119 happened
  because SteamVR/headset wasn't up. Test = connect Quest via Link, start SteamVR, THEN launch the game, read Player.log again.
- The `Oculus` device was deliberately not enabled: it needs a newer OVRPlugin than VRPlayground's (`Failed to load symbol ovrp_EndEye2`).
- `vr-only-files.txt` shows what the devs added for the Playground: `SR_VRManager`, `SRVRBridge`, `VRHandScript`, `VRMenuSystem`, `VRMoveSteamVR`,
  `VRTouch*`, `SteamVR_*` (the Valve SteamVR Unity plugin v1), `OVR*` (Oculus Utilities), `RebindPlayerVacForVR`, `HapticHelper`, `VRSummonMenu`, ...
  These are **names only so far; nobody has read them yet**. They are the best clue for how the devs wired VR into game systems, but the Playground
  is a separate/small game, so retail needs its own integration.
- Open unknowns: what the retail game's camera/player/vacpack/input classes are; whether the game's main camera setup tolerates XR
  (stereo rendering, image effects, UI canvases are screen-space); how input is read (InControl library is present).

## 4b. FIRST TEST (2026-12-15) - the first time the game rendered in the headset
**Procedure:** fix `local.props` GameDir -> Quest 2 connected via Link -> SteamVR started and showing the headset -> `.\scripts\run.ps1`.
**What the user saw:** main menu 3D world visible in headset with head-look, but NO UI/menu in headset (clicked New Game on the PC window). On the farm: immediately
in the world, vacpack looks huge, intro cutscene played (skipped on PC). Head look works in the world, but head only controls camera/vacpack aim, NOT body facing:
W moves along the body's forward which only the mouse changes. Controllers do nothing. Still no HUD/UI.

**Log evidence (VERIFIED, Player.log + LogOutput.log of 2026-12-15 17:42):**
- `OpenVR initialized!` appears in Player.log BEFORE the line `[BepInEx] Loading [SlimeRancherVR 0.1.0]`. So the Unity engine started OpenVR on its own at startup.
- Plugin config `TryLoadDevice` is empty, so our plugin never called `LoadDeviceByName`. **Our C# plugin did NOT turn VR on. It only observes (XrProbe).**
- XrProbe: `loadedDeviceName='OpenVR' enabled=True isDeviceActive=True`, `XRDevice.isPresent=True model='Oculus Quest2'`.
- `boot.config` still says `vr-enabled=0` and is byte-identical to `boot.config.orig`, so that flag is NOT what gates VR here.
- Unity warning: `A Canvas named "StartScreen" with a render mode of ScreenSpaceOverlay is being used while VR is also enabled ... will not be visible while in VR.` => the missing UI is explained (Screen Space Overlay canvases are not drawn in VR).
- Unity warning x3: `Cannot set field of view on camera with name 'FPSCamera' while VR is enabled.` => the main gameplay camera is named `FPSCamera`; the game tries to set FOV; VR ignores it (headset sets FOV).
- InControl (the game's input library) lists two joysticks: `OpenVR Controller(Oculus Quest2 (Left Controller)) - Left` and `... Right`. So the controllers are already visible to the game's input layer as joystick devices; they just aren't bound to anything useful.

**Why it works (the actual chain):** (1) `enable_vr.py` wrote `OpenVR` into `BuildSettings.enabledVRDevices` in `SlimeRancher_Data/globalgamemanagers` (Unity reads this at startup);
(2) `openvr_api.dll` copied into `SlimeRancher_Data/Plugins/x86_64` (the native bridge to SteamVR); (3) SteamVR was running, so the init that failed with error 119 before now succeeded;
(4) Unity's built-in (legacy) VR system then, by itself, takes over every Camera whose stereo target is enabled: renders both eyes and overwrites the camera's pose with the headset pose.
(4 is documented Unity behaviour; the exact interaction with this game's camera classes is still to be verified in code.)

**Hypotheses NOT yet verified:** why body yaw is decoupled from head yaw (expected: the game's player controller applies mouse yaw to the body transform and pitch to the camera, and XR tracking
overwrites only the camera's local pose); why vacpack looks huge (FOV / near clip / model attached to camera). See `docs/NEXT_STEPS_PLAN.md` (written by a research subagent) for code-level findings once present.
**Open need:** a way to give the AI image context of the headset view (see plan).
**Explained walkthrough:** `docs/first-test-explained.html` (open in a browser; links open files in VS Code).

## 5. Decisions made
- BepInEx 5 + Harmony 2 (not BepInEx 6, not MelonLoader). Legacy Unity XR (`UnityEngine.XR.XRSettings`, OpenVR via SteamVR) since Unity 2019.4 retail has no XR Management.
- Work only in the separate modding copy; never the Steam install.
- Quest 2 via PC VR runtime. OpenVR/SteamVR route first; Oculus route parked.
- 2026-12-15: user wants tutoring mode (section 2) and wants this knowledge persisted.

## 6. Roadmap (from earlier planning; adjust as we learn)
1. [done] Plugin loads; Harmony works.
2. [done] OpenVR enabled in data; [in progress] get OpenVR to actually initialise (test with SteamVR running).
3. See an image in the headset (stereo rendering of the existing camera).
4. Head tracking drives camera; then controllers/vacpack aim; locomotion & turning.
5. World-space UI (menus, HUD, Plort Market).
6. Comfort/perf; SRMP compatibility.

## 7. Journal (append newest at bottom)
- 2026-12-15: Session start with Claude. Surveyed project; wrote this file. Next step proposed: run the SteamVR-first test and read Player.log.
- 2026-12-15: `run.ps1` failed (CS0246 missing BepInEx/Unity types, MSB3245 "could not locate assembly"). VERIFIED cause: `local.props` GameDir still pointed at
  the old location `<projects>\SlimeRancherVR-Game`; the folders had been moved under `<workspace>\`. Fixed GameDir to
  `<workspace>\SlimeRancherVR-Game`; build succeeds (0 errors) and deploys. LESSON: if folders move, update `local.props` (and the usage example
  in scripts/setup-game-copy.ps1). The game never launched during that failure, so the SteamVR test is still pending.
- 2026-12-15: Built `Experiments/Screenshotter.cs` (MonoBehaviour attached in Plugin.Awake): hotkey F9 (config `[Screenshot] Hotkey`) -> `ScreenCapture.CaptureScreenshotAsTexture()` at end of frame
  -> PNG in `<GameDir>\Screenshots\shot_*.png` + a camera report in LogOutput.log (cameras, stereoTargetEye, near clip, parents, XR eye texture size, gameViewRenderMode).
  Added csproj refs: InputLegacyModule, ScreenCaptureModule, ImageConversionModule. Builds clean. UNTESTED in game: what the PNG shows in VR (PC mirror view vs eye) is an open question.
- 2026-12-15: Research subagent wrote `docs/NEXT_STEPS_PLAN.md` (milestones M1-M9, hypotheses H1-H11). Main assistant spot-checked its key claim (vp_FPCamera.LateUpdate sets Parent.rotation from m_Yaw;
  m_Yaw only changed by look input/shake) - confirmed. Other plan claims are as reliable as the subagent; items tagged HYPOTHESIS there are untested. User now writing Screenshotter themselves (step-by-step lesson), then M1 VrProbe.
  Also: the repo path is now `<workspace>\SlimeRancherVR`; the Player.log from Dec 6 shows the old game path (it predates the move).
