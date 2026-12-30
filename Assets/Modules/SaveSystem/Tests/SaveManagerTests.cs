using System;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.SaveSystem.Tests
{
    public class SaveManagerTests
    {
        private MemoryStorage _storage;
        private SaveManager _saveManager;

        [SetUp]
        public void SetUp()
        {
            _storage = new MemoryStorage();
            _saveManager = new SaveManager(new JsonUtilitySerializer(), _storage);
            _saveManager.Register<TestData>("test_data");
            _saveManager.Register<OtherTestData>("other_data");
        }

        [Test]
        public void ARegisteredTypeComesBackAsItWasSaved()
        {
            var data = new TestData { Value = 7 };
            data.Entries.Add(new TestEntry { Id = "a" });

            _saveManager.Save(data);
            TestData loaded = _saveManager.Load<TestData>();

            Assert.That(_storage.Saves.Keys, Is.EquivalentTo(new[] { "test_data" }), "saved under its own key");
            Assert.That(loaded, Is.Not.SameAs(data));
            Assert.That(loaded.Value, Is.EqualTo(7));
            Assert.That(loaded.Entries, Has.Count.EqualTo(1));
            Assert.That(loaded.Entries[0].Id, Is.EqualTo("a"));
        }

        [Test]
        public void NothingSavedYetLoadsAsNull()
        {
            Assert.That(_saveManager.Load<TestData>(), Is.Null);
        }

        [Test]
        public void AnUnregisteredTypeCannotBeSavedOrLoaded()
        {
            Assert.Throws<InvalidOperationException>(() => _saveManager.Save(new UnregisteredTestData()));
            Assert.Throws<InvalidOperationException>(() => _saveManager.Load<UnregisteredTestData>());
            Assert.That(_storage.Saves, Is.Empty);
        }

        [Test]
        public void ATypeOrAKeyCannotBeRegisteredTwice()
        {
            Assert.Throws<InvalidOperationException>(() => _saveManager.Register<TestData>("another_key"));
            Assert.Throws<InvalidOperationException>(() => _saveManager.Register<UnregisteredTestData>("test_data"));
            Assert.Throws<ArgumentException>(() => _saveManager.Register<UnregisteredTestData>(""));
        }

        [Test]
        public void NullIsNotSaved()
        {
            Assert.Throws<ArgumentNullException>(() => _saveManager.Save<TestData>(null));
            Assert.That(_storage.Saves, Is.Empty);
        }

        [TestCase("{ \"Value\": ")]
        [TestCase("")]
        public void ADamagedSaveLoadsAsNullInsteadOfThrowing(string damaged)
        {
            _storage.Saves["test_data"] = Encoding.UTF8.GetBytes(damaged);
            LogAssert.Expect(LogType.Error, new Regex("test_data"));

            Assert.That(_saveManager.Load<TestData>(), Is.Null);
        }

        [Test]
        public void DeleteRemovesThatTypesSaveOnly()
        {
            _saveManager.Save(new TestData());
            _saveManager.Save(new OtherTestData());

            _saveManager.Delete<TestData>();
            // Nothing there any more: not an error.
            _saveManager.Delete<TestData>();

            Assert.That(_storage.Saves.Keys, Is.EquivalentTo(new[] { "other_data" }));
            Assert.That(_saveManager.Load<TestData>(), Is.Null);
        }

        [Test]
        public void RemoveAllDeletesTheRegisteredSavesOnly()
        {
            _saveManager.Save(new TestData());
            _saveManager.Save(new OtherTestData());
            _storage.Saves["someone_elses_file"] = new byte[] { 1 };

            _saveManager.RemoveAll();

            Assert.That(_storage.Saves.Keys, Is.EquivalentTo(new[] { "someone_elses_file" }));
            Assert.That(_saveManager.Load<TestData>(), Is.Null);
        }

        [Test]
        public void ASaveTheStorageRefusesLoadsAsNull_ButAFailedReadStillThrows()
        {
            var refusing = new SaveManager(new JsonUtilitySerializer(),
                new ThrowingStorage(new System.IO.InvalidDataException("refused")));
            refusing.Register<TestData>("test_data");
            LogAssert.Expect(LogType.Error, new Regex("test_data.*refused"));
            Assert.That(refusing.Load<TestData>(), Is.Null);

            // The save may be fine, the disk just not there: starting over would overwrite it.
            var failing = new SaveManager(new JsonUtilitySerializer(),
                new ThrowingStorage(new System.IO.IOException("no disk")));
            failing.Register<TestData>("test_data");
            Assert.Throws<System.IO.IOException>(() => failing.Load<TestData>());
        }
    }
}
