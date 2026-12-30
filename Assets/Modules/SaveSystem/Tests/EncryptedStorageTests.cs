using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.SaveSystem.Tests
{
    /// <summary>The storage alone, and the whole chain as the game builds it: SaveManager → EncryptedStorage → storage.</summary>
    public class EncryptedStorageTests
    {
        private const string Key = "test_data";
        private static readonly byte[] Secret = Enumerable.Range(100, 32).Select(i => (byte)i).ToArray();

        // What the game wrote before its saves were encrypted: JsonUtility's JSON, as UTF-8.
        private const string OldPlainSave = "{\"Value\":42,\"Entries\":[{\"Id\":\"old\"}]}";

        private MemoryStorage _files;
        private MemoryPlainSaveGate _gate;
        private SaveCipher _cipher;
        private EncryptedStorage _storage;
        private SaveManager _saveManager;

        [SetUp]
        public void SetUp()
        {
            _files = new MemoryStorage();
            _gate = new MemoryPlainSaveGate();
            _cipher = new SaveCipher(Secret);
            _storage = new EncryptedStorage(_files, _cipher, _gate);
            _saveManager = new SaveManager(new JsonUtilitySerializer(), _storage);
            _saveManager.Register<TestData>(Key);
        }

        [Test]
        public void ANewSaveIsWrittenEncryptedAndReadsBack()
        {
            var data = new TestData { Value = 7 };
            data.Entries.Add(new TestEntry { Id = "a" });

            _saveManager.Save(data);
            TestData loaded = _saveManager.Load<TestData>();

            byte[] onDisk = _files.Saves[Key];
            Assert.That(SaveCipher.IsEncrypted(onDisk), Is.True);
            Assert.That(Encoding.UTF8.GetString(onDisk), Does.Not.Contain("Entries"));
            Assert.That(loaded.Value, Is.EqualTo(7));
            Assert.That(loaded.Entries.Single().Id, Is.EqualTo("a"));
            Assert.That(_gate.Closed, Does.Contain(Key), "plain saves under the key are refused from now on");
        }

        [Test]
        public void AnOldPlainSaveIsRead_AndEncryptedOnTheSpot()
        {
            _files.Saves[Key] = Encoding.UTF8.GetBytes(OldPlainSave);

            TestData loaded = _saveManager.Load<TestData>();

            Assert.That(loaded.Value, Is.EqualTo(42));
            Assert.That(loaded.Entries.Single().Id, Is.EqualTo("old"));
            Assert.That(SaveCipher.IsEncrypted(_files.Saves[Key]), Is.True, "encrypted without waiting for a Save");
            Assert.That(_cipher.Decrypt(Key, _files.Saves[Key]), Is.EqualTo(Encoding.UTF8.GetBytes(OldPlainSave)),
                "byte for byte the old content");
            Assert.That(_gate.Closed, Does.Contain(Key));

            TestData again = _saveManager.Load<TestData>();
            Assert.That(again.Value, Is.EqualTo(42), "and read again from the encrypted file");
        }

        [Test]
        public void APlainSavePutInPlaceOfAnEncryptedOne_IsRefused()
        {
            _saveManager.Save(new TestData { Value = 1 });
            _files.Saves[Key] = Encoding.UTF8.GetBytes("{\"Value\":999999}");
            LogAssert.Expect(LogType.Error, new Regex(Key));

            Assert.That(_saveManager.Load<TestData>(), Is.Null, "the game starts that save over");
        }

        [Test]
        public void AnEditedEncryptedSave_IsRefused()
        {
            _saveManager.Save(new TestData { Value = 1 });
            _files.Saves[Key][30] ^= 0x20;
            LogAssert.Expect(LogType.Error, new Regex(Key));

            Assert.That(_saveManager.Load<TestData>(), Is.Null);
        }

        [Test]
        public void ADamagedOldPlainSave_LoadsAsNullLikeBefore()
        {
            _files.Saves[Key] = Encoding.UTF8.GetBytes("{ \"Value\": ");
            LogAssert.Expect(LogType.Error, new Regex(Key));

            Assert.That(_saveManager.Load<TestData>(), Is.Null);
        }

        [Test]
        public void NothingSavedOrAnEmptyFile_PassThroughToTheSaveManager()
        {
            Assert.That(_storage.Load(Key), Is.Null);

            _files.Saves[Key] = new byte[0];
            Assert.That(_storage.Load(Key), Is.Empty);
            Assert.That(_files.Saves[Key], Is.Empty, "nothing written for an empty file");
            Assert.That(_gate.Closed, Is.Empty);
        }

        [Test]
        public void AnOldPlainSaveThatCannotBeRewritten_IsStillRead_AndStaysAcceptedUntilTheNextSave()
        {
            var readOnly = new ReadOnlyStorage();
            readOnly.Inner.Saves[Key] = Encoding.UTF8.GetBytes(OldPlainSave);
            var storage = new EncryptedStorage(readOnly, _cipher, _gate);
            LogAssert.Expect(LogType.Warning, new Regex(Key));

            byte[] loaded = storage.Load(Key);

            Assert.That(loaded, Is.EqualTo(Encoding.UTF8.GetBytes(OldPlainSave)));
            Assert.That(_gate.Closed, Is.Empty, "not closed: the file on disk is still the plain one");
        }

        [Test]
        public void DeleteRemovesTheSave()
        {
            _saveManager.Save(new TestData { Value = 1 });

            _saveManager.RemoveAll();

            Assert.That(_files.Saves, Is.Empty);
            Assert.That(_saveManager.Load<TestData>(), Is.Null);
        }

        [Test]
        public void OnTheRealFileStorage_AnOldSaveFileIsReplacedByAnEncryptedOne()
        {
            string folder = Path.Combine(Path.GetTempPath(), "EncryptedStorageTests_" + System.Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, Key), OldPlainSave);
                var saveManager = new SaveManager(new JsonUtilitySerializer(),
                    new EncryptedStorage(new FileStorage(folder), _cipher, _gate));
                saveManager.Register<TestData>(Key);

                Assert.That(saveManager.Load<TestData>().Value, Is.EqualTo(42));
                Assert.That(SaveCipher.IsEncrypted(File.ReadAllBytes(Path.Combine(folder, Key))), Is.True);
                Assert.That(Directory.GetFiles(folder), Has.Length.EqualTo(1), "no .tmp left");
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [Test]
        public void ThePlayerPrefsGate_ClosesAKeyForGood()
        {
            const string key = "encrypted_storage_tests_key";
            PlayerPrefs.DeleteKey(PlayerPrefsPlainSaveGate.KeyPrefix + key);
            try
            {
                var gate = new PlayerPrefsPlainSaveGate();
                Assert.That(gate.Accepts(key), Is.True);

                gate.Close(key);

                Assert.That(gate.Accepts(key), Is.False);
                Assert.That(new PlayerPrefsPlainSaveGate().Accepts(key), Is.False, "another instance, as after a restart");
            }
            finally
            {
                PlayerPrefs.DeleteKey(PlayerPrefsPlainSaveGate.KeyPrefix + key);
            }
        }
    }
}
