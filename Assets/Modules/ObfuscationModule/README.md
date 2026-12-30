# Obfuscation Module

**Code obfuscation of the builds with [Obfuz](https://github.com/focus-creative-games/obfuz)** (v4.0.0, MIT, from git
in `Packages/manifest.json`). In an IL2CPP build every class, method and field name of the game lands in
`global-metadata.dat`, and Il2CppDumper turns it back into readable C# signatures in a minute. Obfuz renames them,
encrypts the constants and, where it pays off, scrambles the code itself.

Obfuz works **only on player builds**: right after the scripts compile it rewrites the DLLs, before IL2CPP. The editor,
Play Mode and the tests run the original code, so whatever obfuscation breaks shows up only in a build — test on a
device.

```
 AutoBuilder window ─► Checks (ObfuscationAutoBuilderCheck: the preflight below, red before Build is pressed)
 any player build ─► preflight ─► unity-callbacks.generated.xml ─► naming mode ─► scripts compile ─► Obfuz rewrites
                     (keys, rules,  (methods assets call by name)   dev: $Name                       the DLLs
                      assemblies)                                   rel: obfuscated                   │ fails → stop
                                                                                                      ▼
                                                                                         IL2CPP ─► .apk/.aab
                                                                                                      │ release
                                                                                                      ▼
                                                                         <build>.symbol-mapping.xml next to it
 game start ─► ObfuzBootstrap (SubsystemRegistration) hands Obfuz the key ─► obfuscated code can run
```

The module was brought over from Potato Please; its keys, encryption VM and symbol mapping are this game's own.

---

## What runs where

| Code | Passes |
| --- | --- |
| Every assembly of ours (light) | renamed symbols, encrypted constants (decrypted once, then cached), const fields removed |
| Heavy assemblies: Cheating, Ads, SaveSystem, SaveData. In Assembly-CSharp: the purchases, the player's cash, ads gating, the device id panel | light + calls through encrypted proxies, scrambled arithmetic, flattened branches |
| Zenject, UniTask, Odin, GameAnalytics, AdMob, Unity IAP, the art packs with their own asmdef and other third-party code | untouched |

`Rules/obfuscation-passes.xml` decides it, assembly by assembly and, in Assembly-CSharp, class by class. Heavy passes
make the code slower — keep them off anything that does real work every frame (the fight, the enemies, input).
Project Settings → Obfuz → Enabled Passes is the ceiling for everything.

---

## Names that must survive

Unity and some libraries find code by its name. Obfuz itself keeps: MonoBehaviour / ScriptableObject classes, Unity
messages (`Awake`, `Update`, `OnTriggerEnter`…), `[Serializable]` classes with their serialized fields, methods with
`[RuntimeInitializeOnLoadMethod]`. The module adds the rest:

| What | Why | How |
| --- | --- | --- |
| **Fields of the save data** (`ISavableData` classes, also through a base class) | `JsonUtility` writes every field under its name, and the top-level save classes (`PlayerProgressData`, `SettingsData`, `ModulesData`…) are not `[Serializable]`: Obfuz would rename their fields and every save made before the build would read back empty | `ProjectRenamePolicy` |
| Methods set in the Inspector (buttons, sliders, Timeline signals) and animation events | Unity calls them by name | `Rules/unity-callbacks.generated.xml`, rewritten before every build from the scenes, prefabs, `.anim` clips and model import settings (Obfuz → Regenerate Unity Callback Rules does it by hand) |
| Methods called by name from code: `Invoke("Ready", 1f)`, `SendMessage("Death")`, `StartCoroutine("KnockDownSequence")`, with `nameof` too | the fight is built on them, and Unity looks the method up by the string | the same file: the scripts are scanned along with the assets |
| Enum members | their names reach GameAnalytics (`ToString()`) and come back via `Enum.Parse` | `ProjectRenamePolicy` |
| `[OdinSerialize]` fields and properties | Odin stores data under member names | `ProjectRenamePolicy` |
| Subclasses of our `[Serializable]` classes, with their serialized fields | Odin and `[SerializeReference]` store the concrete class name, and the attribute is not inherited | `ProjectRenamePolicy` |

The nested classes of the saves (`ModulesData.Entry`) are `[Serializable]` — JsonUtility
needs that — so Obfuz keeps their fields itself. A save class keeps its fields but may lose its name: a save is found
by its key, never by its class. The save files themselves are encrypted by the SaveSystem module (`EncryptedStorage`),
which has nothing to do with Obfuz: changing the Obfuz keys never touches the saves.

The generated file is committed: its diff shows when a new listener, animation event or call by name appeared. A listener whose
class or method is gone is logged as a warning (Unity could not call it either).

**Writing new code** that finds something by name — `Type.GetType("…")`, `GetMethod("…")`, `SendMessage(_name)`
with the name in a variable (the scan warns about it), JSON keys from property names of a class that is not
`[Serializable]` — mark it `[ObfuzIgnore]`
(`using Obfuz;`) or add a rule. Obfuz's build log flags such calls as `[ReflectionCompatibilityDetector]` warnings.
`GetType().Name` in logs and in the event history of the debug panel shows obfuscated names in a release build; that is
expected.

---

## The build

`ObfuscationBuildHooks` runs on every player build (AutoBuilder, File → Build, command line):

1. **Preflight** — stops the build when: the secret keys are Obfuz's defaults; the key file is missing or made from
   another key (the game could not decrypt anything); the callback rules or `ProjectRenamePolicy` were removed from the
   settings; **an assembly of ours is not obfuscated** (Assembly-CSharp and every asmdef under `Assets/Modules/` or
   `Assets/_Scripts/` — third-party code there is listed in
   `ObfuscationPreflight.ThirdPartyInGameFolders`); an obfuscated assembly no longer exists or is missing from
   `obfuscation-passes.xml`; a preloaded asset holds an obfuscated script.
2. **Callback rules** are rescanned (a few seconds over all of `Assets`).
3. **Naming mode**, for this build only: a *development* build gets `$OriginalName` — the Profiler and device logs stay
   readable; a *release* build gets real obfuscated names.
4. **Obfuz fails → the build fails.** Obfuz on its own would only log it and ship the readable DLLs.
5. **Release build → mapping copy**: `<build file name>.symbol-mapping.xml` next to the `.apk`/`.aab`
   (AutoBuilder: `build/aab/<the .aab's name without .aab>.symbol-mapping.xml`).

**In the AutoBuilder window** the same preflight shows under *Checks* (`Editor/AutoBuilder/`, assembly
`Game.Obfuscation.AutoBuilder.Editor`, through AutoBuilder's `IAutoBuilderCheck`), so a broken setup is red and the
Build button is off before anything is built. Obfuscation switched off is an error there for a release AAB (the one for
Google Play) and a warning for anything else.

To build without obfuscation: Project Settings → Obfuz → Build Pipeline Settings → Enable off (the build warns; a
release AAB in the AutoBuilder refuses — make a Development build).

---

## Symbol mapping and stack traces

An exception from a release build names obfuscated classes and methods. To read it you need the mapping:

- `SymbolMapping/symbol-mapping.xml` — Obfuz updates it on every release build. **Commit it.** Obfuz reuses it, so a
  class keeps the same obfuscated name from version to version, and it keeps entries of removed code, so it decodes
  the traces of every older version too. Losing it means new names everywhere.
- The copy next to each built file — the mapping exactly as of that upload (`build/` is not in git; keep the copy with
  the `.aab` if you archive it).

Decoding: [DeobfuscateStackTrace](https://github.com/focus-creative-games/obfuz-tools/releases) (.NET 8):

```
DeobfuscateStackTrace -m Assets/Modules/ObfuscationModule/SymbolMapping/symbol-mapping.xml -i obfuscated.log -o readable.log
```

**Google Play cannot use this file.** Play Console's *deobfuscation file* (`mapping.txt`) is the R8/ProGuard mapping
of Java/Kotlin code; there is nothing of ours to upload there. C# exceptions do not crash a Unity game and never reach
Play Console — they go to logcat and GameAnalytics. Play Console shows native crashes and ANRs, decoded with the native
symbols AutoBuilder puts into the bundle; C# methods in those stacks carry their obfuscated names — look them up in the
mapping.

---

## Files

| File | What |
| --- | --- |
| `ProjectSettings/Obfuz.asset` | Obfuz settings (Project Settings → Obfuz): assemblies, passes, keys, rule files, `ProjectRenamePolicy` |
| `Runtime/ObfuzBootstrap.cs` | hands Obfuz the key when the game starts; `[ObfuzIgnore]`, it runs before the key is there |
| `Runtime/GeneratedEncryptionVirtualMachine.cs` | the encryption VM, generated by Obfuz → GenerateEncryptionVM. Do not edit |
| `Resources/Obfuz/defaultStaticSecretKey.bytes` | the key, generated by Obfuz → GenerateSecretKeyFile; ships in the build |
| `Rules/obfuscation-passes.xml` | light / heavy per assembly and class — hand-written |
| `Rules/const-encryption.xml` | constants are decrypted once, then cached — hand-written |
| `Rules/unity-callbacks.generated.xml` | methods assets and scripts call by name — generated, committed |
| `SymbolMapping/symbol-mapping.xml` | original ↔ obfuscated names — written by release builds, committed |
| `Editor/ProjectRenamePolicy.cs` | the name rules Obfuz's XML cannot express (save data, enums, Odin, serializable subclasses) |
| `Editor/Callbacks/` | scanner of assets and scripts → resolver to our methods → rule file writer |
| `Editor/Build/` | preflight and the build hooks |
| `Editor/AutoBuilder/` | the preflight among the AutoBuilder's checks — the only part that knows the AutoBuilder; delete it in a project without one |

The dynamic key (for hot-update assemblies, not used) is generated into `Library/Obfuz/` so it never ships; the `$Name`
mapping of development builds goes there too.

---

## Changes

- **A new runtime asmdef of ours** — add it to Project Settings → Obfuz → Assembly Settings → Assemblies To Obfuscate
  and to `obfuscation-passes.xml` (light or heavy). The preflight names any that is missing from either.
- **New save data** — nothing to do: a class implementing `ISavableData` keeps its fields by itself. Its nested classes
  must be `[Serializable]` anyway, or JsonUtility does not write them.
- **New keys** — change Default Static Secret Key / Code Generation Secret Key, then run Obfuz → GenerateEncryptionVM
  and Obfuz → GenerateSecretKeyFile. Names in the mapping do not depend on the keys, and neither do the saves.
- **Updating Obfuz** — change the tag in `Packages/manifest.json`, then GenerateEncryptionVM (the build refuses a VM
  that does not match the settings).

## Not covered

Obfuz protects code only. Asset data stays readable with AssetStudio: configs, prices, admin device ids
(`CheatingConfig`) and any other ScriptableObject or prefab values. The key file ships in the build as well —
obfuscation raises the cost of reading the code, it does not make it impossible.

## Tests

EditMode, `Tests/`: the asset and script parsers, the resolver (nested classes, base classes, old listeners traced through the
file), the rule file writer, `ProjectRenamePolicy` run through dnlib over the test assembly the way Obfuz runs it (the
save data samples included), the assembly checks, and the project's own setup passing the preflight.
