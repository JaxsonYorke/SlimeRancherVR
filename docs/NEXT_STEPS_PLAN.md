# NEXT STEPS PLAN - Slime Rancher in VR (Quest 2 via SteamVR)

Written 2026-12-15 after the first in-headset run. Research only; no code was changed or run to produce this file.
Reading guide: **VERIFIED** = I read it in decompiled code / scene data / your logs and give the file + class/method.
**HYPOTHESIS** = a reasoned guess, with a cheap experiment to settle it. Please keep the two apart when you learn from this.

Paths used below:
- `RETAIL` = `<workspace>\SlimeRancherVR-Research\main-AssemblyCSharp\`
- `PLAY`   = `<workspace>\SlimeRancherVR-Research\vrplayground-AssemblyCSharp\`
- `SCENE`  = `<workspace>\Slime RancherGame Decompuled\ExportedProject\Assets\Scene\` (Unity YAML scenes: `worldGenerated.unity` is the farm, `MainMenu.unity` the menu)
- `MANAGED`= `<workspace>\SlimeRancherVR-Game\SlimeRancher_Data\Managed\`

---------------------------------------------------------------------------------------------------

## (a) What we know (VERIFIED, with citations)

### A1. Your first run, from the logs
- `BepInEx\LogOutput.log` and `Player.log`: `OpenVR initialized!`, "Created eye textures with a 'separate' layout. The 'multi-pass' stereo mode will be used."
  `XrProbe` reports `loadedDeviceName='OpenVR' enabled=True isDeviceActive=True`, `XRDevice.model='Oculus Quest2'`.
  The retail project itself is set to multi-pass stereo: `ProjectSettings.asset` -> `m_StereoRenderingPath: 0` (ExportedProject\ProjectSettings).
- Unity itself warns: `A Canvas named "StartScreen" with a render mode of ScreenSpaceOverlay is being used while VR is also enabled. This Canvas ... will not be visible while in VR.`
  That is the direct, official explanation for "no menus / HUD in the headset" (see A5).
- `Cannot set field of view on camera with name 'FPSCamera' while VR is enabled.` (3x on farm load). Harmless: the game tries to apply the FOV option
  (`OptionsDirector.SetFOV` -> `CameraFOVAdjuster.SetFOV`, which does `ownCamera.fieldOfView = fov`) and Unity refuses because in VR the headset decides the FOV.
- `[InControl] Joystick 1: "OpenVR Controller(Oculus Quest2 (Left Controller)) - Left"` and `Joystick 2: ... Right`. So Unity/InControl already *see* both Touch controllers as generic joysticks,
  but the game's bindings (A4) do not understand them, so they "do nothing".
- `Player.log`: `runInBackground: 1` in ProjectSettings.asset, so the game keeps running when the PC window is not focused (but keyboard/mouse still need window focus - see open questions).

### A2. Player / camera rig (retail) - this explains the "head yaw vs body yaw" problem
Scene hierarchy, read from `SCENE\worldGenerated.unity` (GameObject "SimplePlayer" id 47163):
```
SimplePlayer            (root, pos ~(89,15,-144), layer 8, tag Player)  <- vp_FPController, vp_FPInput, vp_FPPlayerEventHandler, PlayerInitializer, ...
  FPSCamera             (localPos (0,1.75,0), tag MainCamera)           <- Camera + SRFPCamera (vp_FPCamera)
      Vacuum            (WeaponVacuum + vp_FPWeapon + AudioSource)      <- the vacpack
      WeaponCamera      (2nd Camera, child of FPSCamera)
      vac shape         (local (0.18,-0.13,0.8), rotated 90 deg X)
      Flashlight        (local (0.2,-0.25,1))
      CameraInsideTrigger
```
Cameras (same file, Camera components 213085 / 213086, both `m_TargetEye: 3` = both eyes):
| camera | near | far | FOV | clear | depth | culling mask |
|---|---|---|---|---|---|---|
| FPSCamera | 0.15 | 2000 | 75 | skybox (1) | 0 | 2692603703 |
| WeaponCamera | 0.3 | 100 | 65 | depth-only (3) | 2 | 2147483648 = layer 31 only |
- `RETAIL\vp_FPCamera.cs`, `Awake`: `GetComponent<Camera>().cullingMask &= 2147483391` (removes layers 8 and 31 from the main camera);
  `RETAIL\SRFPCamera.cs`, `Awake`: `cullingMask &= -8193` (removes layer 13). So the vacpack (moved to layer 31 by `vp_FPWeapon.Start`, `vp_Layer.Set(m_WeaponGroup, 31)`) is drawn ONLY by WeaponCamera, on top of the world.
- **Who owns what:**
  - Mouse input -> `vp_FPInput.GetMouseLook()` (`RETAIL\vp_FPInput.cs`, line ~287) -> `SRInput.Instance.GetMouseLook()` -> published as `Player.InputSmoothLook` (`OnValue_InputSmoothLook`).
  - `vp_FPCamera.Update()` -> `UpdateInput()` (`RETAIL\vp_FPCamera.cs` ~411): `m_Yaw += InputSmoothLook.x; m_Pitch += InputSmoothLook.y` (clamped). Public properties `Yaw`, `Pitch`, `Angle` expose them; `SetRotation(Vector2)` and the player event value `Rotation` set them too.
  - `vp_FPCamera.LateUpdate()` (~300) every frame: `m_Transform.position = FPController.SmoothPosition`, then
    `Parent.rotation = AngleAxis(m_Yaw, up)` (Parent = `transform.parent` = **SimplePlayer, the body root**; see `vp_Component.Parent`), then
    `Transform.rotation = yaw * pitch` (the camera itself).
  - Body movement: `vp_FPController.UpdateThrottleWalk()` (`RETAIL\vp_FPController.cs` ~289) uses `Transform.TransformDirection(...)` where `Transform` is the player root, and the input comes from `vp_FPInput.InputMove()` -> `FPPlayer.InputMoveVector`.
- **WHY head yaw and body yaw are decoupled (VERIFIED chain of causes):** the ONLY thing that writes the body's yaw is `vp_FPCamera.LateUpdate` through `m_Yaw`, and `m_Yaw` only changes from mouse/gamepad look (`UpdateInput`),
  `SetRotation/Rotation.Set` (teleport `TeleportablePlayer.TeleportTo`, wake-up `PlayerDeathHandler`, respawn `vp_PlayerRespawner`, ladders `vp_Climb`, moving platforms `vp_Controller.UpdatePlatformRotation`) and camera shake (`UpdateShakes`).
  The headset pose is applied by Unity to the camera on top of that, and nothing feeds it back into `m_Yaw`. W moves along the root's forward = `m_Yaw` = mouse.
- Everything that "takes over the camera" (teleporters, waking up, ladders, platforms) goes through `Rotation.Set` -> `m_Yaw`. Good: if we make `m_Yaw` the single "body yaw" we control, cutscene-like moments stay consistent.
- Interaction ray (press E): `vp_FPInteractManager` (~169) raycasts from `m_Camera.Transform.position` along `m_Camera.Transform.forward` - i.e. the camera (= head gaze in VR). That already works in VR as "look at it and press interact".
- Camera bob/shake modify yaw/pitch/position: `SRFPCamera.UpdateBob`, `vp_FPCamera.UpdateShakes` (`m_Yaw += m_Shake.y` -> rotates the whole body!), `UpdateEarthQuake`. Comfort risk (see M8).

### A3. Vacpack / aim
- `RETAIL\WeaponVacuum.cs`: all aiming uses `vacOrigin.transform.position` and **`vacOrigin.transform.up`** (not forward) - e.g. `Ray ray = new Ray(vacOrigin.transform.position, vacOrigin.transform.up)` (lines ~702, 763, 789, 1185). `vacOrigin` is a public GameObject on the vacpack model. Whatever transform we attach the model to determines where it shoots. Held plorts/slimes attach to `vacOrigin`.
- `vp_FPWeapon.Start` (`RETAIL\vp_FPWeapon.cs` ~278): creates a new GameObject `<name>Transform` (`m_WeaponGroup`) as a child of the camera, re-parents the vacpack under it, sets layer 31 recursively, and `LateUpdate` keeps pushing local position/rotation (springs, "look down" offsets such as `LookDownPositionOffsetMiddle = (0.32,-0.37,0.78)`). So the vacpack is deliberately placed ~0.7-0.9 m in front of the eyes, ~0.35 m below, for a flat-screen first-person view.
- The vacpack **model** (`model_vac_v3_prefab`, `Assets\GameObject\model_vac_v3_prefab.prefab`, contains a child named `Scaler`) is NOT in the scene file (grep of worldGenerated.unity finds no "model_vac_v3"), so it is created at runtime; `vp_FPWeapon.Start` calls `InstantiateWeaponModel()` first, which is the likely creator (HYPOTHESIS, method body not read).
- Input for the vacpack: `WeaponVacuum` reads `SRInput.Actions.attack / vac / burst / slot1-5 / prevSlot / nextSlot / toggleGadgetMode` directly (no mouse API). `vp_FPInput.InputAttack` only fires `Attack` when `vp_Utility.LockCursor` is true (cursor captured).

### A4. How the retail game reads input (InControl) - and a precedent for adding a device
- Library: **InControl** (`MANAGED\InControl.dll`; Unity-input backend; XInput/native off in `InControlManager` in MainMenu.unity). Wrapper: `RETAIL\SRInput.cs`:
  `SRInput.Actions` (`PlayerActions`: attack, vac, jump, run, interact, menu, openMap, pedia, slot1-5, prevSlot, nextSlot, light, burst, toggleGadgetMode, horizontal/vertical one-axis, lookX/lookY),
  `SRInput.PauseActions` (submit, cancel, menuUp/Down/Left/Right, menuTabLeft/Right, menuScrollUp/Down, unmenu, closeMap), `SRInput.LookActions`, `SRInput.EngageActions`.
  Modes: `SRInput.InputMode` (DEFAULT / PAUSE / ENGAGEMENT / LOOK_ONLY) enable/disable action sets (`SetInputMode`).
- Default bindings: `RETAIL\InputDirector.cs`, `InitializeDefaultBindings` (the `DEFAULTS` table): keyboard W/A/S/D, mouse look + attack=LMB, vac=RMB, and **gamepad defaults**: LeftStick = move, RightStick = look, RightTrigger = attack, LeftTrigger = vac,
  Action1 = jump, LeftStickButton = run, Action3 = interact, Action2 = burst, Action4 = light, Start/Menu = menu, bumpers = prev/next slot, DPad = map/pedia/gadget; pause-menu: DPad/LeftStick = navigate, Action1 = submit, Action2 = cancel.
- **Precedent inside the retail game for "a custom input device":** `RETAIL\SteamInputDevice.cs` (class `SteamInputDevice : InputDevice`) is created in `SteamDirector.cs` (~line 51) and attached with `InputManager.AttachDevice(currentSteamInputDevice)` (~52).
  In its `Update(ulong updateTick, float deltaTime)` it calls, per action, `control.UpdateWithState(bool, tick, dt)` (digital) or `UpdateWithRawValue(float, tick, dt)` (analog), sets `LastInputTypeChangedTick`, `LastInputType = BindingSourceType.DeviceBindingSource`, and calls `RequestActivation()`.
  The VR Playground devs did the same: `PLAY\OculusInputDevice.cs`, `PLAY\SteamVRInputDevice.cs`, attached in `PLAY\SR_VRManager.cs` `Start()` with `InputManager.AttachDevice(...)` and `AddSteamVRBinding(SRInput.Actions.attack, ...)`, `vac`, `nextSlot`.
  This is the **best insertion point**: our own `InputDevice` subclass feeding `SRInput.Actions.*` / `SRInput.PauseActions.*`. No game logic needs patching for buttons.

### A5. UI (retail)
- All 2D UI are scene-authored Unity UI (uGUI) canvases; no script sets `Canvas.renderMode` (grep for `renderMode` in RETAIL finds nothing outside the OVR/SteamVR plugin code).
- Canvases found with `m_RenderMode: 0` (**ScreenSpaceOverlay**), by reading Canvas components in the scene YAML:
  - `MainMenu.unity`: GameObjects **TitleUI** and **MainMenuUI** (class `MainMenuUI`, `RETAIL\MainMenuUI.cs`). (plus the `StartScreen` canvas in CompanyLogoScene, named in the Unity warning)
  - `worldGenerated.unity`: **HudUI** (class `HudUI`, `RETAIL\HudUI.cs`), **PauseUI** (class `PauseMenu`), **MapUI**, **Popups** (popup UIs are instantiated under it; `PopupDirector`, `PauseMenu.InstantiateAndWait`). A GameObject called "HUD Root" also exists in this scene (line ~576120; children not inspected).
  - Many other canvases in the farm are already **World Space** (`m_RenderMode: 2`; ~200 of them - plort market screens, refineries, etc.). Those should already show correctly in VR. This is also why the 3D scene reads fine.
- Menu canvases use `CanvasScaler` mode 1 (ScaleWithScreenSize, reference 1920x1080) - this scaler is ignored in World Space, so the RectTransform size must be set by hand when converting.
- Event system: `RETAIL\SRStandaloneInputModule.cs` (extends `PointerInputModule`). It reads `Input.mousePosition` directly in `UpdateModule`/`ActivateModule`, processes mouse events only if `Cursor.visible`, and drives menu navigation from `SRInput.PauseActions.*` (menuUp/Down/Left/Right, submit, cancel).
  => **keyboard/gamepad-style navigation of menus already works without a mouse**, which gives us a pointer-free path to get through menus in VR first.
- `UnityEngine.UI.dll` in MANAGED exposes `BaseInputModule.inputOverride` (`get_inputOverride`), `GraphicRaycaster`, `PhysicsRaycaster`, `BaseInput` - the usual hooks for a laser-pointer module.
- `CameraDisabler` (`RETAIL\CameraDisabler.cs`): when blockers are added it sets the camera culling mask to the UI layer only (used e.g. to hide the world behind full-screen UI). In VR this would show an empty world + UI; keep in mind.
- Full-screen effects: `Overlay` class (teleport/damage/rad/firestorm FX) - not inspected in detail; likely screen-space too.
- Playground UI (`PLAY\VRMenuSystem.cs`, `VRUIElement.cs`, `VRSummonMenu.cs`): **not** a conversion of the game's uGUI. They hide the normal HUD (`SR_VRManager.Start`: `GameObject.Find("HUD Root").SetActive(false)`), and use custom holographic quads with colliders (`VRUIElement.Click()` + `holoGram` renderer);
  a "summon" button repositions the panel in front of the player (`VRSummonMenu.RepositionUI`), a controller ray does `Physics.Raycast` against `VRUIElement` colliders and draws a `LineArcSystem`. `VRMenuSystem` fades a `CanvasGroup` with DOTween and places it at `yourEyes.forward * distance`. Reusable as an *idea* (summon panel, laser), not as code.

### A6. Controller tracking: what is available
- `MANAGED` has `UnityEngine.VRModule.dll` (legacy `InputTracking`, `XRNode`, `XRDevice`, `XRSettings`) and `UnityEngine.XRModule.dll`
  (`InputDevices`, `InputDevice` + `TryGetFeatureValue`, `CommonUsages`, `InputFeatureUsage`, `XRNodeState`, `SendHapticImpulse`, `GetDeviceAtXRNode`, `GetDevicesWithCharacteristics`; checked via string table of the DLL).
  There is no `UnityEngine.SpatialTracking` (TrackedPoseDriver) and no `Unity.XR.*` package DLL. Also present: `UnityEngine.InputLegacyModule.dll`.
- The Playground's own pose code: `PLAY\UltraUniRig.cs`, `UpdatePoses()`: for OpenVR it sets `head/leftHand/rightHand.localPosition/localRotation` from `InputTracking.GetLocalPosition/Rotation(XRNode.Head|LeftHand|RightHand)`. So the legacy API is proven to work for them on OpenVR, with no SteamVR plugin involved for poses.
- The Playground's SteamVR plugin v1 (`SteamVR`, `SteamVR_Render`, `SteamVR_Camera`, `SteamVR_Controller`, `SteamVRInput`, ...; `PLAY\SteamVRInput.cs`) needs scene setup (`SteamVR_TrackedObject` on controller GameObjects, `SteamVR_Render` etc.) and lives in the Playground's `Assembly-CSharp`, which also redefines the game's own classes (WeaponVacuum, vp_FPCamera...). Not loadable into retail. **Verdict: do NOT copy that approach; use UnityEngine.XR directly.**
- Playground's controller-to-vacpack attachment: `PLAY\SR_VRManager.SetHand()`: `vacSystem.parent = <controller transform>`, then local position/euler offsets (for OpenVR `localEulerAngles = (15,10,0)`, `x = -0.16`, `Start()`), plus `RebindPlayerVacForVR` (re-binds `VacColorAnimator`/`WeaponVacuum.BindToVacAnimators`, hides model child `Scaler`). Evidence that `WeaponVacuum` works when parented to a hand.
- The Playground also lowered quality (`SR_VRManager.SetupQualitySettings`: AA none, lighting/particles/shadows/water MEDIUM) and disabled tutorials/mail/achievements - good hints for performance.
- Playground changes to `vp_FPCamera.Awake` (diff vs retail): it re-parents-resets the child camera's local pose to zero and sets its `nearClipPlane = 0.01`, `fieldOfView = 60`, `cullingMask = int.MinValue` (layer 31), `depth = 1`, and in `SRFPCamera` adds a `heldCam`. So the devs also had to touch the weapon camera setup for VR.

### A7. Misc facts
- Scenes: `Levels` (`RETAIL\Levels.cs`): `CompanyLogoScene`, `StandaloneStart`, `MainMenu`, `worldGenerated`. Pause/menus set `Time.timeScale = 0` (`TimeDirector`, `InputDirector.Update` switches `InputMode.PAUSE`).
- Image effects exist on cameras (classes with `OnRenderImage`): `SENaturalBloomAndDirtyLens`, `SSAOPro`, `StylizedFog`, `Pixelize`, `GifRecorder`. Multi-pass stereo handles these, but cost doubles (perf risk).
- There is a render-to-texture camera named `HeldCamera` (`WeaponVacuum.cameraHeld`, shows the held item) with its own RenderTexture; the MainMenu scene also has its own `FPSCamera` (tagged MainCamera, near 0.1, far 10000, FOV 75) and a second camera "Camera" (depth-only, near 0.3, FOV 60 - likely the menu's vacpack camera).
- [NOTE 2026-12-15, added by main assistant: this Screenshotter was REMOVED from src; the user is writing their own version step by step. The description below is of the parked reference copy in docs/reference/.] Your plugin already has an F9 screenshot: `src\SlimeRancherVR\Experiments\Screenshotter.cs` (uses `ScreenCapture.CaptureScreenshotAsTexture`, saves to `<Game>\Screenshots\shot_*.png`, logs a camera report).

---------------------------------------------------------------------------------------------------

## (b) Open questions / HYPOTHESES (each with a cheap experiment)

| # | Hypothesis | Why I think so | Cheap experiment (all via one log-only diagnostic component, see M1) |
|---|---|---|---|
| H1 | In legacy Unity VR the HMD pose is written to each stereo camera's **local** position/rotation, i.e. relative to its parent (`SimplePlayer`, which is rotated by `m_Yaw`). | Standard behaviour of Unity built-in VR (not verified in this game). Consequence: "just copy head yaw into body yaw" would double-rotate the view. | Log, every 60 frames, in `Update`, `LateUpdate` and `Camera.onPreCull`: `FPSCamera.transform.localPosition/localEulerAngles` vs `InputTracking.GetLocalPosition/Rotation(XRNode.Head)`. If local == tracked, H1 is true. Also log what happens to `localPosition.y` (does it show 1.75 or your real height?). |
| H2 | The **WeaponCamera** (child of FPSCamera, also `m_TargetEye = 3`) gets its OWN head pose applied on top of its parent's -> vacpack rendered with doubled head motion / odd offset. | Camera is a child of another tracked camera. | Log WeaponCamera `localPosition/localEulerAngles` while turning your head; if it is not ~0 it is being driven. Test fix: disable WeaponCamera, add layer 31 to FPSCamera's `cullingMask` and look at the vacpack. |
| H3 | "Vacpack looks huge" is mostly **real 1:1 scale at 0.7-0.9 m in front of your face** plus the model's own scale, not a bug in the camera FOV (FOV is ignored in VR anyway - see log). | A3 numbers; FPS viewmodels are designed for a 75 deg flat screen. | In the diagnostic, log `Renderer.bounds.size` of the `Vacuum` hierarchy (metres) and its distance to the head. Then try `localScale` 0.3-0.5. If it looks right at hand distance, scale is the cause. |
| H4 | Quest 2 controllers are attached as "unknown" InControl devices with no usable profile, so no `InputControlType` is produced. | Log shows `Joystick 1/2 ... OpenVR Controller`; game bindings are XInput-style. | Log `InputManager.Devices` (name, `DeviceClass`, `IsUnknown`, control count) and, for debugging, dump non-zero `Input.GetAxisRaw("joystick 1 analog N")` (N=0..19) and `Input.GetKeyDown(KeyCode.Joystick1ButtonN)`. We do not need these in the end (we will use XR APIs), but it shows whether we must also *ignore* them to avoid double input. |
| H5 | `UnityEngine.XR.InputDevices` (`GetDeviceAtXRNode(XRNode.RightHand)`, `TryGetFeatureValue(CommonUsages.primary2DAxis / trigger / gripButton / primaryButton / secondaryButton / menuButton / devicePosition / deviceRotation)`) works with legacy built-in OpenVR on 2019.4. | The API exists in the DLL; Unity supports it for built-in XR from 2019.1. Not verified here. | Log `InputDevices.GetDevices` list + all feature values every second; wiggle sticks / press buttons. If nothing, fall back to `InputTracking` (poses; proven by Playground) plus `Input.GetAxis("joystick N analog M")`. |
| H6 | Tracking origin is "eye level" by default, so the camera may sit at the feet or at your real height instead of 1.75 m. You did not report a height problem, so maybe fine. | Unknown default for OpenVR; the SteamVR "standing" setup matters. | Log head local Y at start; try `XRDevice.SetTrackingSpaceType(TrackingSpaceType.RoomScale)` (exists in VRModule) and `InputTracking.Recenter()`. |
| H7 | World-space-converting TitleUI/MainMenuUI/HudUI/PauseUI/MapUI/Popups is enough to see menus; buttons keep working via keyboard nav (`PauseActions`). | A5. | M2. |
| H8 | The PC mouse will **not** hit world-space buttons correctly unless `Canvas.worldCamera` is set and the screen-point-to-ray matches the VR camera; stereo cameras make `ScreenPointToRay` unreliable. | Known uGUI/VR issue; not verified. | M6 uses a dedicated pointer camera/module so we do not depend on the mouse. |
| H9 | Keyboard/mouse input requires the PC game window to have focus even though `runInBackground` is on. | Normal Windows/Unity behaviour. | Note when SteamVR dashboard steals focus. |
| H10 | The SRMP mod patches the same player/camera classes. Unknown. | No SRMP source in this repo. | Keep patches few/small; test with SRMP only at the end (M9). |
| H11 | Thumbstick/trigger button names for Quest Touch via the XR `CommonUsages` are standard (primary2DAxis=stick, trigger, grip, primaryButton=A/X, secondaryButton=B/Y, menuButton on left only). | Unity docs. | Part of H5 log. |

Things I could not determine from the sources: exact vacpack model size and `vp_FPWeapon` preset values (stored in a ComponentPreset asset, not read), the children of "HUD Root", what `Overlay` renders in, whether `TitleUI` hosts the "press any key" gate, and how `OpenVR` decides the default tracking origin.

---------------------------------------------------------------------------------------------------

## (c) Milestones (do them in order; each is testable on its own)

Conventions: every patch goes in `src\SlimeRancherVR\Patches\`, one class per file; everything new is behind a BepInEx config toggle so you can switch it off. Build+run with `.\scripts\run.ps1`, read `BepInEx\LogOutput.log`.
Difficulty: S = easy, M = medium, L = hard. Risk: how likely it breaks the game / needs rework.

### M1 - "Eyes and ears": a diagnostic probe + a screenshot that matches the headset  (S, risk: none)
- **Goal:** settle H1-H6 with facts, and get pictures of what is *in the headset*.
- **Why:** a lot of the later design depends on H1/H2/H5. 20 minutes of logging now avoids days of guessing.
- **You will learn:** how to attach a MonoBehaviour to the plugin, `Camera.allCameras`, `Transform` local vs world, the XR APIs, reading a log.
- **Steps:**
  1. Add `Experiments\VrProbe.cs` (a `MonoBehaviour`, like `Screenshotter`). On hotkey F10 (config-bound) write one log block with:
     all cameras (name, parent, localPos/localEuler, world pos/euler, depth, stereoTargetEye, near, far, FOV, cullingMask, targetTexture),
     `InputTracking.GetLocalPosition/Rotation(XRNode.Head, LeftHand, RightHand)`,
     `FPSCamera` and `WeaponCamera` local pose in both `Update` and `LateUpdate` for 3 consecutive frames (use a small coroutine), plus `Camera.onPreCull` once,
     `SceneContext.Instance.Player` root yaw (`transform.eulerAngles.y`) vs `vp_FPCamera.Yaw`,
     Renderer bounds of the `Vacuum` hierarchy and its distance to the head (H3),
     every Canvas in the scene (name, renderMode, scaleFactor, rect size),
     `InputManager.Devices` list (H4), `InputDevices.GetDevices(...)` and the feature values of the left/right hand (H5).
  2. Make the screenshot honest. `Screenshotter` (F9) captures the *desktop window*; ScreenSpaceOverlay UI shows up there although it is invisible in the headset - so the PNG can lie.
     Improve it by also saving an "eye" capture: ranked options (all UNVERIFIED unless noted):
     1. **(recommended)** Plugin renders the main camera into a `RenderTexture` with a script (e.g. `Camera.Render()` into a RT through a temporary clone of FPSCamera with `stereoTargetEye=None`, same pose/mask) -> `ReadPixels` -> PNG into `<Game>\Screenshots\`. Shows exactly the 3D view without overlay canvases; unverified whether cloning a stereo camera works in legacy VR.
     2. `XRSettings.gameViewRenderMode` = `GameViewRenderMode.BothEyes`/`LeftEye` so the desktop window mirrors the eye textures, then reuse the existing `ScreenCapture.CaptureScreenshotAsTexture` path. The property is already used by Screenshotter's camera report (verified to compile); whether the mirror shows overlays is unknown.
     3. Pull from the eye texture directly: `RenderTexture` of the eye is not exposed in legacy VR API (no public property I could find) - skip.
     4. SteamVR's own screenshot (controller combo / dashboard "Screenshots"), or "Display VR View" mirror window + Win+Shift+S. Works without code, quality unknown, flat-overlay content shows like the headset. Good fallback.
     5. Quest-side capture (Meta Quest Developer Hub / Quest Link cast) - shows the compositor output; extra software, mention only.
  3. Put the output folder path in the log and in `HANDOFF.md`; tell the AI helper "read the newest PNG in `<Game>\Screenshots`".
- **Check:** after pressing F10 in the farm, paste the log block into the next chat. Expected insight: H1/H2 true or false, vacpack size in metres, device names.

### M2 - See the menus: convert menu/HUD canvases to World Space  (S-M, risk: low)
- **Goal:** main menu and HUD visible in the headset (static, floating in front of you).
- **Why:** A5 - ScreenSpaceOverlay is simply not drawn in VR. Everything else (move, vac) is hard to test without menus.
- **You will learn:** uGUI render modes, RectTransform scale, Harmony postfixes on `Awake/Start`, `SceneManager.sceneLoaded`.
- **Steps:**
  1. A `VrUiConverter` component on the plugin object listens to `SceneManager.sceneLoaded`. After the scene's first frame, `FindObjectsOfType<Canvas>()`; for each canvas with `renderMode == ScreenSpaceOverlay` and `isRootCanvas`: set `renderMode = WorldSpace`, `worldCamera = <head camera>`, `RectTransform.sizeDelta = new Vector2(1920,1080)` (matches the CanvasScaler reference), `localScale = 0.0012` (about 2.3 m wide), position 2 m ahead of the head at start, rotated to face the head. Log what you converted (names will confirm A5: `TitleUI`, `MainMenuUI`, `HudUI`, `PauseUI`, `MapUI`, `Popups`).
  2. Menu: keep it fixed in the world (do not follow the head). HUD/pause/popups: re-place each time they are opened (see M7).
  3. Check the layer: UI canvases are on layer 5 and the FPSCamera mask includes bit 5 (mask 2692603703 verified) - good. The WeaponCamera only draws layer 31.
  4. Test: start the game; you should see the title/menu floating. Navigate with the keyboard (W/S/Space/Esc - `InputDirector` defaults) or mouse in the PC window (mouse may be off, see H8). Expect pixelation: 1080p-canvas at 2.3 m is low density on Quest 2; raise scale/size later.
- **Risks:** `CanvasScaler` fights the size when you toggle back - disable the CanvasScaler component on converted canvases. Some canvases are re-enabled by game code (`Popups`): re-check after each scene load and on `PauseMenu.PauseGame`. Full-screen fades (`Overlay`) remain invisible: acceptable for now.

### M3 - A virtual VR controller as an InControl device  (M, risk: low-medium)
- **Goal:** left stick walks, buttons do things, menus can be navigated with the controllers. Rotation/aim/pointing comes later.
- **Why:** A4. One class feeds the game's own action system, so *no* game logic is patched and every system (vac, jump, map, slots, menus) just works. Both the retail Steam controller code and the Playground devs use this pattern.
- **You will learn:** InControl `InputDevice` / `PlayerAction`, XR input features, per-frame polling, config-driven mapping.
- **Steps:**
  1. Read `RETAIL\SteamInputDevice.cs` and `RETAIL\SteamDirector.cs` (how it is created/attached) and `PLAY\SteamVRInputDevice.cs`. Read `SRInput.cs` `PlayerActions` and `InputDirector.InitializeDefaultBindings`.
  2. Write `VrInputDevice : InControl.InputDevice` with `base("SlimeRancherVR Touch")`; in `Update(ulong updateTick, float deltaTime)` poll XR (H5 result; fall back to `Input.GetAxis` if H5 fails) and call, e.g.:
     `SRInput.Actions.horizontal`/`vertical`: use the one-axis parts `horizontalPos/Neg`, `verticalPos/Neg` with `UpdateWithRawValue(Mathf.Max(0, stick.x), tick, dt)` etc., exactly like `SteamInputDevice` does for "Move";
     right trigger -> `SRInput.Actions.attack` (shoot), left trigger -> `SRInput.Actions.vac` (suck) (or swap by handedness), A -> `jump`, left stick click -> `run`, B -> `interact`, X -> `burst`, Y -> `light`, right stick click -> `radarToggle`, menu button -> `menu` and `PauseActions.unmenu`, grip/ stick up-down click -> `prevSlot/nextSlot`; pause-mode: left stick/d-pad-equivalent -> `PauseActions.menuUp/Down/Left/Right`, A -> `submit`, B -> `cancel`.
     Respect `action.Enabled` and set `LastInputType = BindingSourceType.DeviceBindingSource` + `RequestActivation()` so the game switches to gamepad prompts/dead-zones (`InputDirector.UsingGamepad`).
  3. `InputManager.AttachDevice(new VrInputDevice())` once the `InputDirector` exists (patch `InputDirector.Awake` postfix, or attach from `SceneManager.sceneLoaded` on `MainMenu`).
  4. Do NOT map RightStick-look yet (see M4); decide whether to ignore the two auto-attached "OpenVR Controller" joysticks (H4).
  5. Test: menu navigation with the left stick + A; on the farm walk with the stick, vac with left trigger. Movement direction will still be mouse-yaw based (M4 fixes).
- **Risks:** `UpdateWithState` on actions bound to key/mouse: both sources may fight on the same frame; the game's own `SteamInputDevice` shows it is workable. Pause mode flips `InputMode` and disables some action sets - always check `action.Enabled`.

### M4 - Make head, body and aim agree: turning and head-relative walking  (M, risk: medium)
- **Goal:** snap/smooth turn on the right stick; "forward" on the left stick = where you are looking; no mouse needed.
- **Why:** A2 - `vp_FPCamera.m_Yaw` is the single body-yaw variable; the head is a separate local offset (H1).
- **You will learn:** Harmony prefix/postfix on `protected` methods, `AccessTools`, why you must not fight the engine's tracking.
- **Design (smallest safe set):**
  1. **Stop the mouse/gamepad look from rotating the body** while VR is active and no menu is open: Harmony `Postfix` on `vp_FPInput.GetMouseLook` (protected virtual `Vector2 GetMouseLook()`) setting `__result = Vector2.zero`. (Config `KeepMouseLook` for desktop debugging.)
  2. **Own the body yaw:** a component calls the public property `vp_FPCamera.Yaw` (`SRSingleton<SceneContext>.Instance.Player.GetComponentInChildren<vp_FPCamera>()`): snap turn `Yaw += 30f` on stick flick, or smooth `Yaw += stick.x * 90f * dt`. Pitch: force `Pitch = 0` each frame (head supplies pitch). Teleports/ladders/platforms keep working because they also change `m_Yaw`.
  3. **Head-relative movement:** Harmony `Postfix` on `vp_FPInput.InputMove` (protected virtual, no args): read `FPPlayer.InputMoveVector`, rotate the 2D vector by the head's yaw relative to the body (yaw from `InputTracking.GetLocalRotation(XRNode.Head).eulerAngles.y`, valid if H1 is true), write back with `.Set(...)`. (Alternative: patch `vp_FPController.UpdateThrottleWalk` - riskier.)
  4. **Do NOT** simply copy head yaw into `m_Yaw`: if H1 is true you would rotate twice (body + head local pose). The proper "body follows head" version needs an extra rig transform between `SimplePlayer` and `FPSCamera`; postpone unless step 3 feels wrong.
  5. Room-scale drift: your physical steps move the camera away from the capsule. First version: accept it, or (M8) vignette/ignore. Better later: counter-offset via the rig transform.
  6. Tracking space / height: apply `XRDevice.SetTrackingSpaceType(TrackingSpaceType.RoomScale)` once and log head Y (H6); add a "recenter" hotkey calling `InputTracking.Recenter()`.
- **Test:** turn in place, walk forward while looking 90 degrees to the side: you should walk where you look. Check the log for `m_Yaw` versus root yaw.
- **Risks:** `UpdateShakes` rotates body yaw on hits (disable in M8); anything else that reads the root's forward (enemy aggro, slimes "look at player") is consistent with body yaw, not head: acceptable.

### M5 - Vacpack in the hand, correct scale, correct aim  (M-L, risk: medium)
- **Goal:** vacpack follows the right (or left) controller; shoots/sucks where the controller points; sensible size.
- **Why:** A3 - the vacpack hangs under the camera, so aim == head; WeaponCamera (H2) and layer 31 complicate rendering; scale (H3).
- **You will learn:** parenting vs scripted pose, `LateUpdate` ordering, layers/culling masks, why the Playground devs touched the same cameras.
- **Steps:**
  1. Resolve H2/H3 from M1's log. First experiment: in VR, disable the `WeaponCamera` GameObject and OR `1<<31` into FPSCamera's `cullingMask` (after `vp_FPCamera.Awake` has cleared it). Result: the vacpack is drawn by the head camera in true stereo; it can clip into walls (acceptable; fixable later with a near-clip/depth trick).
  2. Create `VrHandPose` component: every `LateUpdate` (ordering: scripts' `LateUpdate` order is not guaranteed - use `DefaultExecutionOrder` or do it in `Application.onBeforeRender`) set a "hand anchor" transform to the player root space: `anchor.position = root.TransformPoint(InputTracking.GetLocalPosition(XRNode.RightHand))`, `anchor.rotation = root.rotation * InputTracking.GetLocalRotation(...)`. (World = root * local, consistent with H1.)
  3. Move the vacpack root's *visual* to the anchor. Two ways: (a) re-parent the `vp_FPWeapon` group (`<name>Transform`, created in `vp_FPWeapon.Start`) under the anchor - but `vp_FPWeapon.LateUpdate` keeps writing local offsets and look-down offsets, so patch/disable those (`vp_FPWeapon.UpdateLookDown`-like block around line ~547 and the position springs); or (b) leave `vp_FPWeapon` alone and in `LateUpdate` (after it) overwrite the `m_WeaponGroupTransform` world pose to `anchor * (offsetPos, offsetEuler)` - easier and reversible. Start with (b).
  4. Aim offset: `WeaponVacuum` aims along `vacOrigin.up`; the Playground used for OpenVR `localEulerAngles = (15,10,0)` and `x = -0.16` relative to the controller (`SR_VRManager.Start`). Make offsets config values and tune in headset; log `vacOrigin.up` vs controller forward.
  5. Scale: after H3, put a `vrScale` config (start 0.5) on the group and check `vacOrigin` distance (hold distance of captured plorts depends on world units: do NOT scale the world, scale only the visual root; if aim/held offsets look off, scale the model child `model_vac_v3_prefab(Clone)` only).
  6. Haptics: `InputDevices.GetDeviceAtXRNode(RightHand).SendHapticImpulse(0, amp, duration)` while `WeaponVacuum.GetVacMode()` is VAC/SHOOT (Playground: `SR_VRManager.VacHaptics`, uses `WeaponVacuum.VacMode` which is private in retail - use reflection or poll `SRInput.Actions.vac.IsPressed`).
- **Test:** point at a slime, hold the vac trigger; slimes are sucked from where the barrel points. Tune offsets until it feels natural.
- **Risks:** `vp_FPWeapon` springs, `RetractionOffset` collision pull-back (`vp_FPWeapon` ~464) and the camera-child model rotation may fight you; changing `vacOrigin` parent breaks held-object joints (`WeaponVacuum.CreateJoint` uses `vacOrigin` rotation). Prefer moving the whole group over re-parenting `vacOrigin`.

### M6 - Laser pointer for menus (uGUI)  (M-L, risk: medium)
- **Goal:** point at menu buttons with a controller; trigger = click; works on the converted canvases.
- **Why:** M2 gives visibility, M3 gives stick navigation; a laser is the natural VR feel and needed for Plort Market, map, slime-science screens.
- **You will learn:** uGUI raycasting internals (`GraphicRaycaster`, `PointerEventData`), event modules.
- **Steps:**
  1. Read `RETAIL\SRStandaloneInputModule.cs` and uGUI's `PointerInputModule.GetMousePointerEventData`; read `PLAY\UnityEngine.EventSystems\OVRInputModule.cs`, `OVRRaycaster.cs` (the Oculus utilities' version of the same idea - exists only in the Playground build, listed in `vr-only-files.txt`).
  2. Cheapest first version: do NOT replace the game's module. Create a hidden `Camera` ("PointerCamera", disabled, tiny FOV) placed at the controller pose; set it as `worldCamera` of converted canvases so `GraphicRaycaster` uses it; set `BaseInputModule.inputOverride` (`get_inputOverride` exists in `UnityEngine.UI.dll`) to a `BaseInput` subclass whose `mousePosition` returns the screen centre of that camera and whose `GetMouseButton*` returns the trigger state. `SRStandaloneInputModule` itself reads `Input.mousePosition` directly (`UpdateModule`, `ActivateModule`, `ShouldActivateModule`, `IsModuleSupported` uses `Input.mousePresent`), so also a Harmony postfix on those or a patch to treat "VR pointer moved" as activation is needed (verify: H8).
  3. If that fights the game's module too much (likely), write your own small `PointerInputModule` (VR) and swap it in on the EventSystem when VR is active, copying the navigation part (`SRInput.PauseActions`) from the retail module.
  4. Draw a `LineRenderer` from the controller to the hit point.
- **Test:** point at "New Game", pull the trigger.
- **Risks:** highest uncertainty of the plan; keep M3 stick navigation as a working fallback.

### M7 - HUD, pause, map and popups placed properly  (M, risk: low-medium)
- **Goal:** HUD lazily follows the head or sits on the wrist; pause menu/map/popups appear in front of you when opened; fades and full-screen FX do not break.
- **Why:** head-locked HUD at 2 m is uncomfortable; the pause/popup canvases open and close dynamically.
- **Steps:** patch `PauseMenu.PauseGame` / `UnPauseGame` (verified public methods in `RETAIL\PauseMenu.cs`) postfix: place PauseUI/MapUI in front of the head at open time. For `Popups`, hook `PopupDirector.PopupActivated(Popup)` (public). HUD: "lazy follow" (smooth yaw follow with a dead zone) or attach to the left controller (Playground's `VRSummonMenu` places a panel relative to a controller with an offset and a button to toggle it - idea only). Hide or redo `Overlay` effects (damage, teleport fade): as a world-space quad parented to the head, or reduce to a vignette (M8). Check `CameraDisabler`.

### M8 - Comfort and performance  (S-M, risk: low)
- Disable or reduce: camera bob (`optionsDir.disableCameraBob` is a real game option read by `SRFPCamera.UpdateBob`), `vp_FPCamera.UpdateShakes`/`UpdateEarthQuake`/`OnMessage_CameraGroundStomp`/`FallImpact` (all feed `m_Yaw`/springs), the `Overlay` shakes (`ScreenShaker`).
- Vignette during smooth locomotion/turn (a dark ring quad parented to the head), snap turn default 30 deg, optional fade on teleport (`TeleportablePlayer.TeleportTo`).
- Performance on Quest 2 (~90 Hz target): turn off image effects as needed (`SSAOPro`, `SENaturalBloomAndDirtyLens`, `Pixelize`), copy the Playground's quality choices (`SR_VRManager.SetupQualitySettings` via `SRQualitySettings`), set `XRSettings.eyeTextureResolutionScale` (0.8-1.0) and use SteamVR's render resolution; watch GPU frame time in SteamVR's frame timing.
- Known unknowns: Quest Link bandwidth, reprojection artefacts with 5000+ physics bodies (slimes).

### M9 - Edge cases and mod compatibility  (M, risk: medium)
- Cutscenes/camera takeovers: no Timeline/PlayableDirector usage found in RETAIL scripts (grep). Takeovers go through `Rotation.Set` (A2); death/respawn: `PlayerDeathHandler`, `LockOnDeath` (locks input, wakes up at a destination with a yaw). Test: die, sleep, ladders (`vp_Climb`), teleporters, the intro (`IntroUI`), credits (`CreditsUI` uses `Camera.main`).
- `Camera.main` consumers: `UIDetector`, `UnderwaterFog`, `RadarPanelUI`, `CameraFacingBillboard`, `vp_Billboard`, `vp_Pickup`, `vp_WeaponHandler`: make sure `FPSCamera` stays the single MainCamera (do not tag cloned cameras `MainCamera`).
- SRMP compatibility: not analysed (no source here). Plan: use a unique Harmony ID (already `com.jaxson.slimerancher.vr`), keep patches to Postfix where possible, run with SRMP only after M5 works; ask for the SRMP release and read its patch list (H10).

---------------------------------------------------------------------------------------------------

## (d) Recommended very next step

**Do M1 step 1 only**: add `Experiments\VrProbe.cs` (log-only, F10) exactly as listed, build with `.\scripts\run.ps1`, start SteamVR, enter the farm, press F10 once looking straight ahead and once after turning your head ~90 degrees, then paste the log block back.
It costs ~1 hour, changes no behaviour, and answers H1 (is the head pose local to the rotating body?), H2 (is the WeaponCamera double-tracked?), H3 (real vacpack size in metres), H4/H5 (what the controllers report), H6 (tracking height) - the five facts that decide the designs of M4 and M5.
Second quick win in the same session if time allows: M2 (world-space menus), because seeing the menu in the headset is the first thing that will make the project feel real.
