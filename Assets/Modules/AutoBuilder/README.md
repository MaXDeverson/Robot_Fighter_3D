# AutoBuilder Module

**One button for the Google Play bundle.** `Tools > AutoBuilder` (or the AutoBuilder button on the main toolbar) checks
the project, builds the Android App Bundle into its own named file, and — only when the build succeeded — raises the
game version and the version code for the next upload. A failed or cancelled build leaves the project as it was.
The same button builds an **APK** instead, for installing on a phone or sending to testers.
The module is editor only: nothing of it ends up in a build.

```
 checks ──ok──> BuildPipeline (AAB or APK, signed) ──succeeded──> 0.0.1 (1) → 0.0.2 (2) ──> history
   │                                                │
   └─ an error: nothing is built                    └─ failed / cancelled: version untouched, failure in history
```

---

## The window

| Section | What it does |
| --- | --- |
| Header | Product, package name, git branch @ commit and how many files are uncommitted. ↻ re-reads git. |
| **Version** | The version and the code, editable in place (Enter applies). *Raise now* bumps by hand: + Patch / + Minor / + Major also raise the code, + Code raises only the code. *After a build* shows what the project will become. |
| **Build** | *AAB* (the bundle Google Play takes) or *APK* (installs directly; Google Play does not take it). *Release* or *Development* (Development Build + script debugging, for our phones only). Which part of the version is raised after a build (Patch by default) or not raising at all — for APKs too. *Build & Run* installs and starts the build on the USB phone. *Native symbols in the bundle* (AAB only) lets Play Console show native crash stacks. Output folder, one per format (default `build/aab` and `build/apk`, already in .gitignore). |
| **Signing** | The keystore and alias from Player Settings, and both passwords. |
| **Release notes** | "What's new" text for Play Console. *Copy* puts it on the clipboard; it is saved with the build. |
| **Checks** | Everything that is wrong, with a button to fix it where one exists (switch to Android, open Player Settings, open the scene list). Red stops the build, yellow does not. |
| **Build AAB / Build APK** | Asks to save modified scenes, builds, beeps when done. |
| **Last build / History** | The last 30 builds on this machine: version, code, AAB or APK, size, time, branch @ commit (`*` = built with uncommitted changes), the notes (*Notes* copies them) and the file (📁 shows it in Explorer). |

Files are named `PortalQuest_v0.0.1_c1_2026-10-03_1530.aab` (or `.apk`; `_dev` after the code for development builds),
so builds never overwrite each other and the name says which upload it is.

### What is checked

Errors (no build): Play Mode or compiling; the active platform is not Android; the version is not `major.minor.patch`;
no scene enabled; the keystore file, the alias or a password is missing. For a **Release AAB** also: the backend is
not IL2CPP, ARM64 is off, or the bundle would be signed with Unity's debug key — Google Play takes none of those.
For Development builds and for APKs these three are only warnings. For an APK also: *Split APKs by target
architecture* is on (it would make several files instead of one).

Warnings: unsaved scenes, uncommitted git changes, an AAB whose version code is not higher than the last successful
AAB's (Google Play rejects such an upload; APKs are not uploaded, so they are left out), a development build.

**Checks of other modules.** A module adds its own by implementing `IAutoBuilderCheck` (public, in this assembly) in an
editor assembly that references `Game.AutoBuilder.Editor`; the AutoBuilder finds it by type, so it never references the
module. Its errors stop the build like the ones above. The window reruns them every 2 s at most; a build always runs
them fresh. In this project: the ObfuscationModule's preflight (keys, rule files, every assembly of ours obfuscated) —
see its README; obfuscation turned off is an error for a release AAB.

---

## Versions

- The version is read as major.minor.patch; `1.4` is read as 1.4.0, so after a bump it is written as `1.4.1`.
- Patch → 0.0.**2**, Minor → 0.**1**.0, Major → **1**.0.0. The version code always goes +1.
- The new values are written both to Player Settings in memory and as exactly two lines of
  `ProjectSettings/ProjectSettings.asset` (`bundleVersion`, `AndroidBundleVersionCode`). Unity has no call that saves
  only the player settings, and `AssetDatabase.SaveAssets` would also save every other unsaved asset in the editor.
- **Commit the bump yourself.** The module never runs git commands that change anything.
- *Build & Run*: if the install on the phone fails, Unity reports the whole build as failed, so the version is not
  raised even though the .aab / .apk is on disk. Install it again or build once more.

---

## Settings and passwords

Everything the window remembers lives in `UserSettings/` — Unity's folder for per-user state, kept out of git by the
project's .gitignore:

- `UserSettings/AutoBuilderUserSettings.asset` — the window's choices, the release notes draft and both keystore
  passwords **in plain text** (Unity itself forgets them on every restart). Whoever can read this file and the keystore
  can sign as the game.
- `UserSettings/AutoBuilderHistory.asset` — the build history.

The build sets `buildAppBundle` (on for AAB, off for APK) and, with symbols on, the debug symbol level/format only for
its own duration and puts the previous values back afterwards, so plain `File > Build` keeps behaving as before.

---

## Command line

The same build without the window, e.g. for CI:

```
Unity.exe -batchmode -projectPath <project> -buildTarget Android -logFile -
  -executeMethod Game.AutoBuilder.AutoBuilderCommandLine.Build
  [-abFormat Aab|Apk] [-abKind Release|Development] [-abBump Patch|Minor|Major|None] [-abOutput <folder>]
```

Anything not given comes from this machine's window settings (without `-abOutput`, the output folder is the window's
folder for that format). Passwords come from `AUTOBUILDER_KEYSTORE_PASS` and `AUTOBUILDER_KEYALIAS_PASS` when those
environment variables are set. The editor exits with 0 when the AAB or APK is built, 1 otherwise. Build & Run is
always off here.

---

## Contents

| File | What it is |
| --- | --- |
| `Editor/Window/AutoBuilderWindow.cs` | The window, its menu item and the main toolbar button. |
| `Editor/Build/AabBuilder.cs` | The build: checks, BuildPipeline, the version raise, the history record. |
| `Editor/Build/BuildPreflight.cs` | The checks. |
| `Editor/Build/IAutoBuilderCheck.cs` | The door for other modules' checks. |
| `Editor/Build/AabBuildRequest.cs` | What to build (`AabBuildRequest`, AAB or APK) and what came out (`AabBuildResult`). |
| `Editor/Build/AutoBuilderCommandLine.cs` | `-executeMethod` entry point. |
| `Editor/Versioning/AppVersion.cs` | major.minor.patch: parse and bump. |
| `Editor/Versioning/ProjectSettingsVersionFile.cs` | Writes the version and the code to Player Settings and the settings file. |
| `Editor/Settings/*` | The window's settings and the history in `UserSettings/`. |
| `Editor/Git/GitInfo.cs` | Branch, commit and uncommitted files — read only. |
| `Editor/AutoBuilderPaths.cs` | Project root, output folders, the .aab / .apk file name. |
| `Tests/*` | EditMode tests for versions, file names and the settings file rewrite; none of them builds. |

Assembly `Game.AutoBuilder.Editor` (namespace `Game.AutoBuilder`), editor only, auto-referenced, no dependencies.

The build itself is obfuscated by Obfuz on every player build, this window's included (ObfuscationModule): a release
build puts `<file name>.symbol-mapping.xml` next to the `.aab`/`.apk` — keep it with the file to read its stack traces.
