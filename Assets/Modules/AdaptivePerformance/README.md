# Adaptive Performance Module

**Start-up calibration of the graphics quality.** Once, when the game starts, the service measures FPS and the CPU
and GPU time per frame on the current quality level. If the device cannot keep up, it lowers the level by one and
measures again, until a level holds up or the lowest level allowed is reached. Then it stops. It never raises the
level.

```
             +--------- warmup ---------+     +------- window -------+
Run() -----> | ignore loading hitches   | --> | FPS, CPU ms, GPU ms  | --> passed? ---- yes ---> Completed
             +--------------------------+     +----------------------+        |
                         ^                                                     no
                         |                                                     v
                         +------------------ level - 1 <---- above the floor? -+-- no --> Completed
```

A run is bounded: at most one warmup and one window per quality level. With the default config (2.5 s warmup, 3 s
window) and the three levels of this game that is 16.5 seconds at worst.

---

## Contents

| File | What it is |
| --- | --- |
| `Scripts/Core/IAdaptivePerformance.cs` | Public face: state, history, events, `Run()`. |
| `Scripts/Core/AdaptivePerformanceService.cs` | The `MonoBehaviour` that runs the calibration. |
| `Scripts/Core/IQualityLevelSwitcher.cs` | How the service reads and changes the quality level. |
| `Scripts/Core/UnityQualityLevelSwitcher.cs` | Fallback: `QualitySettings` directly, used when nothing is bound. |
| `Scripts/Core/PhysicsRateApplier.cs` | Keeps the physics steps per second of the current quality level. |
| `Scripts/Config/AdaptivePerformanceConfig.cs` | `ScriptableObject` with thresholds, timing, the lowest level allowed and the physics rate per level. |
| `Scripts/Measurement/FrameTimingReader.cs` | `FrameTimingManager` capture, once per frame for all readers. |
| `Scripts/Measurement/FrameStatsSampler.cs` | Averages frames into `FrameStats`. |
| `Scripts/Data/*` | `FrameStats`, `FrameTimingSample`, `MeasurementResult`, `PerformanceIssues`. |
| `Scripts/DI/AdaptivePerformanceInstaller.cs` | `MonoInstaller` that creates the service in its context. |
| `Configs/AdaptivePerformanceConfig.asset` | The default config. |
| `Test/Scripts/*` | The readout panel and the synthetic load generator of the test scene. |

Outside the module, `Assets/_Scripts/Quality/SettingsQualityLevelSwitcher.cs` implements `IQualityLevelSwitcher`
through `SettingsManager`, and `BootInstaller` binds it in the `ProjectContext`. `SettingsManager` saves the level
and puts it back on every launch: Unity forgets a level picked at runtime when the game closes.

### Assemblies

`Game.AdaptivePerformance` (namespace `Game.AdaptivePerformance`) is auto-referenced and depends only on `Zenject`.
The test scene scripts live in `Game.AdaptivePerformance.TestScene`, which also pulls in `UnityEngine.UI`, so the module
itself stays free of UI.

---

## What counts as bad

A window fails when **any** of these holds, averaged over the window:

- FPS below `Min Fps` (default 45);
- CPU time per frame above `Max Cpu Frame Ms` (default 22) — the slower of the main thread (minus its wait for
  Present) and the render thread;
- GPU time per frame above `Max Gpu Frame Ms` (default 22).

A platform that does not report CPU or GPU time has that check skipped, not failed. GPU time in particular is
missing on some Android GPUs and drivers; FPS still catches a GPU bound device there.

`Min Fps` has to stay under `Application.targetFrameRate`. `GameBoot` asks for 120. A scene left at the mobile
default of 30 fails every window and ends on the lowest level.

### What resets a window

A scene load or a return from background throws the current window away and starts a new warmup on the same level.
A single long frame cannot eat the warmup on its own either: each frame counts for at most 0.1 s of it.

---

## Physics rate per quality level

`Physics Steps Per Second` in the config, by quality level index. This game keeps **50 on every level**: the rigidbodies
of the fighters are not interpolated, so a lower rate would be seen as stepping, and the fight must not depend on the
quality of the graphics.

`PhysicsRateApplier` turns the number into `Time.fixedDeltaTime`. `BootInstaller` binds it in the `ProjectContext` with
the config assigned on `Assets/Resources/ProjectContext.prefab`, so it works in every scene and on every launch, not only
while the calibration runs. It follows `QualitySettings.activeQualityLevelChanged`. A level with no entry, or 0, keeps the
project's Fixed Timestep.

---

## Quality levels of this game

`Project Settings > Quality`, each with its own pipeline asset in `Assets/ProjectSettings/QualityLevels`:

| Level | Pipeline asset | Render scale | HDR | Shaders |
| --- | --- | --- | --- | --- |
| Low (0) | `Low_RPAsset` | 0.55 | off | `LOW_QUALITY_SHADING`: no mirror image of the fighters, simpler wet floor |
| High (1), the default | `High_RPAsset` | 0.8 | off | full |
| Ultra (2) | `Ultra_RPAsset` | 1 | on | full |

- `QualityLevelShading` switches the global shader keyword with the level.
- `FullResolutionScene` on the menu camera keeps the render scale at 1 while the menu is open: its canvas is drawn by the
  camera and would be blurred.
- The order matters: the calibration lowers the index by one, and the settings window shows the levels in this order.

---

## Using it in the game

The calibration runs in a scene of its own, `Assets/_Scenes/AdaptivePerformanceTest.unity`: a rainy level with a wet
street, the player and the five enemies of the largest wave as dummies, a camera that runs along the street, a loading
screen and the test panel. **Tools > Neon Stages > Rebuild performance test scene** builds it anew
(`PerformanceSceneBuilder`), so change the builder rather than the scene.

```
first launch:       Boot --> AdaptivePerformanceTest --(Completed)--> Menu
after an update:    Boot --> AdaptivePerformanceTest --(Completed)--> Menu   (once per version)
every launch after: Boot --> Menu
admin, settings:    Perf. Test button --> AdaptivePerformanceTest --(Completed)--> Menu
```

- `GameBoot` asks `AdaptivePerformanceData.TryStartOnLaunch()`: the scene opens until the test has completed once, and once
  more whenever the saved game version is not `Application.version`. The version is saved as the scene opens, so after an
  update a test closed halfway is not run again; the first launch still waits for the test to complete.
- `AdaptivePerformanceMenuLoader` (`Assets/_Scripts/Quality`) fills the loading bar from `ProgressChanged`, shows the fun
  log lines, and on `Completed` publishes `QualityCalibrated` (analytics: `AdaptivePerformanceQualityLv:<name>`), saves
  that the test ran and loads the menu.
- The first launch is on High (`SettingsManager.DefaultLevel` and the default level of every platform in the project
  settings), so the calibration starts from it and never picks Ultra: the player does that in the settings.
- A rerun starts from the quality level the player is on and can only go down, so an update never raises a level an
  earlier test lowered. The player can raise it in the settings.
- The service sits on the scene's `AdaptivePerformance` object with the config assigned in the inspector. The scene
  container injects `SettingsQualityLevelSwitcher` into it, so a downgrade is saved for the next launches.
- In the admin mode the loading screen is hidden (`CheatingContentActivator`) and the test panel is seen instead. The
  scene goes on to the menu by itself all the same; **MENU** leaves before the test is over.
- Everything is in the save files of the game (SaveSystem), so resetting the game forgets the level and the next start runs the test again.

The service can also live in the `ProjectContext` instead: add `AdaptivePerformanceInstaller` to
`Assets/Resources/ProjectContext.prefab` and its **Mono Installers** list, and assign the config to it. Code that
needs to know the result injects `IAdaptivePerformance` and listens to `Completed`, or reads `State` and `History`.

Set `Run On Start` off on the service to start it yourself with `Run()`, or with `Run(level)` from a given level.

### In the editor

The quality level is a project setting in the editor, so a level lowered during play mode would still be lowered
after it. The service puts back the level it found on its first run when play mode ends, and `SettingsManager` the
level play mode started on (it also applies the saved level at boot).

---

## Test scene

Turn the admin mode on, then press Play with `Assets/_Scenes/AdaptivePerformanceTest.unity` open (Boot off in the
toolbar) or press **Perf. Test** in the settings. The panel shows:

- **State** of the run and the time left in the current warmup or window;
- **Quality** levels, with the current one highlighted and the ones under the floor dimmed;
- **Run**: the starting level, the floor and how many downgrades happened;
- **Limits** from the config;
- **Live** FPS / CPU / GPU over the last half second, which keeps going after the run has finished;
- **Window**: what the window being measured has seen so far;
- **History**: every window of the run, its numbers, its verdict and the level it moved to;
- **Test load**: the synthetic load currently applied.

Buttons: **From Ultra** (resets to the top level and runs), **Run again** (from the current level), and CPU / GPU
load up and down. CPU load is a busy wait on the main thread; GPU load is full-screen overdraw, which darkens the
screen as it grows. Raise either past the thresholds and start a run to watch the levels drop.
