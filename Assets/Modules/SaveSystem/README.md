# Save System

Saves the game's data classes, one file per class, and loads them back by type. Its own assembly,
`Game.SaveSystem`, needs nothing but UnityEngine (`JsonUtility`, `PlayerPrefs`, `Debug`) and the .NET crypto classes:
no Zenject, no game code. The game registers its data types with the module, never the other way round.

---

## How it works

```
 game data : ISavableData ──► SaveManager ──IDataSerializer──► JsonUtilitySerializer (UTF-8 JSON)
                              │ Register<T>(key)
                              │ Save<T> · Load<T> · RemoveAll
                              └──IDataStorage──► EncryptedStorage ──► FileStorage (one file per key, in one folder)
                                                 │ SaveCipher: AES-256 + HMAC-SHA256
                                                 └ IPlainSaveGate: old plain saves, once per key
```

* **`SaveManager`** knows which type is saved under which key. A type that was not registered throws
  `InvalidOperationException` on Save and Load; registering a type or a key twice throws too.
* **`Load<T>`** returns `null` when nothing is saved yet. It also returns `null` for a save that cannot be read (empty or
  broken JSON, a save the storage refuses with `InvalidDataException` — an encrypted save that was changed) and logs an
  error: a damaged file must not stop the game from starting. The caller does what it does on the first launch, and its
  next `Save` replaces the damaged file. A failure to read at all (an `IOException`) still throws: starting over would
  overwrite a save that is fine.
* **`FileStorage`** writes `key.tmp`, flushes it to the disk and only then moves it over `key`. A mobile OS can kill the
  game in the middle of a save; the old file stays intact until the new one is complete. If the game dies between
  deleting the old file and moving the new one in, `Load` reads the `.tmp`.
* **`RemoveAll`** deletes the saves of the registered types and nothing else. PlayerPrefs and other files in the folder
  belong to whoever wrote them.

## Encrypted saves

`EncryptedStorage` wraps another storage (the game: `FileStorage`) and keeps every save encrypted, so a save can be
neither read nor edited by hand — on Android the save folder is the app's external one, open to a file manager and adb.

* **`SaveCipher`** — AES-256-CBC with a fresh random IV on every write, then HMAC-SHA256 over the save's key and
  everything written. Layout: `A7 50 53 01` | IV (16) | ciphertext | tag (32). A changed byte, a save copied under
  another key and a save made with another secret are refused before anything is decrypted. Both AES and HMAC keys are
  derived from the one secret the game passes in.
* **Old plain saves** (JSON written before the encryption) are recognised by their first byte — `0xA7` cannot start UTF-8
  text — and still read. Each one is **encrypted the moment it is read**, byte for byte the same content, without
  waiting for the game to save it again (some saves, like the adaptive performance result, are written once and never
  again). A failed write there costs nothing: the save is still read and stays plain until the next save.
* **`IPlainSaveGate`** closes a key once its save is encrypted on the device; after that a plain file under the key is
  refused (someone put it there to edit the save). `PlayerPrefsPlainSaveGate` keeps the closed keys in PlayerPrefs — the
  app's private storage, out of reach of whoever swaps the save files. `OpenPlainSaveGate` always accepts plain saves:
  for the editor, where saves are edited by hand on purpose.
* **The secret never changes.** Every player's save is encrypted with it; with another one no save can be read and the
  game starts over. It is not tied to the device, so Android's backup restoring the saves on a new phone still works.
* The crypto classes are made with `new` (`AesManaged`, `HMACSHA256`, `RNGCryptoServiceProvider`): the `Create()`
  factories look them up by name and break under managed code stripping.

## Using it

```csharp
IDataStorage storage = new EncryptedStorage(
    new FileStorage(Application.persistentDataPath),
    new SaveCipher(secretBytes),          // the game's own secret, at least 16 bytes, the same forever
    new PlayerPrefsPlainSaveGate());      // OpenPlainSaveGate in the editor
var saveManager = new SaveManager(new JsonUtilitySerializer(), storage);
saveManager.Register<PlayerData>("player_data");

PlayerData data = saveManager.Load<PlayerData>() ?? new PlayerData();
data.Coins += 10;
saveManager.Save(data);
```

Plain JSON on disk, as before: pass the `FileStorage` straight to the `SaveManager`.

With Zenject, build it in an installer and bind the instance: `Container.Bind<SaveManager>().FromInstance(saveManager)`.

### Save data

```csharp
public class PlayerData : ISavableData
{
    public int Coins;
    public List<Item> Items = new List<Item>();
}

[Serializable]
public class Item { public string Id; }
```

`JsonUtilitySerializer` follows Unity's serialization rules: public or `[SerializeField]` fields, nested classes marked
`[Serializable]`. Dictionaries, properties and polymorphic fields are not saved. A save written before a field was added
has no value for it: check new fields after `Load` (a new list can come back `null`).

**Field names are the save format.** JsonUtility writes each field under its name, so renaming a field loses its value
in every player's save. Obfuscated builds keep them: the ObfuscationModule's `ProjectRenamePolicy` never renames the
fields of an `ISavableData` class (nested classes are `[Serializable]`, which Obfuz keeps by itself).

### Rules

* **A key is a file name on the players' devices.** Renaming it loses everybody's save of that type. A new type gets a
  new key; old keys stay as they are, even when the type is renamed or moved to another namespace (the key is what
  matters, not the type's name). The encryption binds a save to its key too.
* Keys must be valid file names: no `/`, `\` or other characters a file name cannot have.
* Everything runs synchronously on the calling thread. Save small data, and not every frame.

### Replacing parts

* Another storage (PlayerPrefs, a cloud save): implement `IDataStorage` — `Save`, `Load` (null when missing), `Delete`.
  `EncryptedStorage` can wrap it. `Load` throws `InvalidDataException` for a save it refuses; `SaveManager` treats that
  as a damaged save.
* Another format (Newtonsoft, binary): implement `IDataSerializer`. `Deserialize` may throw on damaged bytes;
  `SaveManager` catches it.

### Reading saves at boot

A storage that is ready only later than the services are built (a platform SDK that starts asynchronously) needs the
services to read their saves later too. `IBootStrapService.BootInitialize()` is that moment: a service that implements
it reads its save there instead of in its constructor or `Initialize`, works on its defaults until then and writes
nothing. The module only declares the interface; the game decides when and in which order the services start.

## Importing into another project

1. Copy `Assets/Modules/SaveSystem` with its `.meta` files.
2. Build a `SaveManager` at boot and register the project's data types (see [Using it](#using-it)). Give the project a
   secret of its own (32 random bytes) for `SaveCipher`.
3. The tests (`Tests/`, assembly `Game.SaveSystem.Tests`, EditMode) need the Test Framework package. Without it, delete
   the `Tests` folder.

## In this game

* `BootInstaller` builds the `SaveManager` with `GameSaves.Create()` (`Assets/_Scripts/SaveData`) before anything else, and
  binds it in the ProjectContext: `EncryptedStorage` over `FileStorage` on `Application.persistentDataPath`, with the secret
  of `SaveEncryptionSecret.cs`. A build refuses plain saves (the game never wrote any); the editor reads them.
* `GameSaves` registers every type of save data. The keys must not change.

  | Key | Data | Owner |
  |---|---|---|
  | `player_progress_data` | missions, cash, fighters, purchases | `PlayerProgress` |
  | `settings_data` | quality level, volumes | `SettingsManager` |
  | `adaptive_performance_data` | whether the performance test ran, and on which version | `AdaptivePerformanceTestState` |
  | `modules_data` | ad block, analytics consent and launch count, rated or not | `ModuleSaves` |

* **Old progress.** The versions before kept everything in PlayerPrefs. Where a save file is missing, its owner asks
  `LegacySaves` for the old records and saves them at once. The old records are never changed or deleted, except by a reset:
  they are the copy to fall back on. Nothing else of the game reads or writes PlayerPrefs, but for the consent platform's own
  `IABTCF_*` records, which the platform writes itself.
* `PlayerProgress` and `SettingsManager` load at boot (`IBootStrapService`, order in `BootInstaller`).
* Cash picked up in a fight is saved a second later and when the game is left; everything else at once.
* **Reset**: *Reset game* in the settings calls `GameSaves.DeleteAll` (the saves and PlayerPrefs). *Reset Savings* in the
  editor's toolbar deletes the files and PlayerPrefs, and restarts a running game from the boot scene.
* **Reading a save**: Tools > Saves > *Decrypt Editor Saves* writes every save of the editor as JSON to
  `Temp/DecryptedSaves/`; *Decrypt Save Folder...* does it for a folder pulled from a phone. To change an editor save, edit
  such a JSON and put it into the save folder under its key (no `.json`).

## Files

| File | What |
|---|---|
| `Scripts/Game.SaveSystem.asmdef` | The module's assembly |
| `Scripts/Base/SaveManager.cs` | Keys by type, Save / Load / RemoveAll |
| `Scripts/Base/ISavableData.cs` | Marks a class as save data |
| `Scripts/Base/IDataSerializer.cs` · `IDataStorage.cs` | The two parts that can be replaced |
| `Scripts/Base/FileStorage.cs` | One file per key, written through a `.tmp` file |
| `Scripts/Base/IBootStrapService.cs` | A service that reads its saves at boot, once the storage can be read |
| `Scripts/Serializers/JsonUtilitySerializer.cs` | UTF-8 JSON through `JsonUtility` |
| `Scripts/Encryption/EncryptedStorage.cs` | Encrypts what it stores; reads and encrypts old plain saves |
| `Scripts/Encryption/SaveCipher.cs` | The format: AES-256-CBC + HMAC-SHA256, bound to the key |
| `Scripts/Encryption/IPlainSaveGate.cs` · `PlayerPrefsPlainSaveGate.cs` · `OpenPlainSaveGate.cs` | Whether a plain save is still accepted under a key |
| `Tests/` | EditMode tests of the manager, the file storage, the cipher and the encrypted storage (old saves included) |
