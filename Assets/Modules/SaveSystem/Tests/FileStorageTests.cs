using System;
using System.IO;
using NUnit.Framework;

namespace Game.SaveSystem.Tests
{
    public class FileStorageTests
    {
        private string _folder;
        private FileStorage _storage;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "SaveSystemTests_" + Guid.NewGuid().ToString("N"), "Saves");
            _storage = new FileStorage(_folder);
        }

        [TearDown]
        public void TearDown()
        {
            string root = Path.GetDirectoryName(_folder);
            if (Directory.Exists(root))
                Directory.Delete(root, true);
        }

        [Test]
        public void ASaveIsReadBackByItsKeyFromAFolderCreatedOnTheFirstSave()
        {
            Assert.That(Directory.Exists(_folder), Is.False);

            _storage.Save("key", new byte[] { 1, 2, 3 });

            Assert.That(_storage.Load("key"), Is.EqualTo(new byte[] { 1, 2, 3 }));
            Assert.That(Directory.GetFiles(_folder), Is.EquivalentTo(new[] { Path.Combine(_folder, "key") }));
        }

        [Test]
        public void AMissingSaveLoadsAsNull()
        {
            Assert.That(_storage.Load("key"), Is.Null);
        }

        [Test]
        public void ASaveReplacesThePreviousOneAndLeavesNoTempFile()
        {
            _storage.Save("key", new byte[] { 1, 2, 3 });
            _storage.Save("key", new byte[] { 4 });

            Assert.That(_storage.Load("key"), Is.EqualTo(new byte[] { 4 }));
            Assert.That(Directory.GetFiles(_folder), Is.EquivalentTo(new[] { Path.Combine(_folder, "key") }));
        }

        [Test]
        public void ASaveInterruptedAfterTheOldFileWasDroppedIsRecovered()
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllBytes(Path.Combine(_folder, "key.tmp"), new byte[] { 5 });

            Assert.That(_storage.Load("key"), Is.EqualTo(new byte[] { 5 }));
        }

        [Test]
        public void AHalfWrittenTempFileDoesNotReplaceAGoodSave()
        {
            _storage.Save("key", new byte[] { 1, 2, 3 });
            File.WriteAllBytes(Path.Combine(_folder, "key.tmp"), new byte[] { 9 });

            Assert.That(_storage.Load("key"), Is.EqualTo(new byte[] { 1, 2, 3 }));

            _storage.Save("key", new byte[] { 4 });
            Assert.That(_storage.Load("key"), Is.EqualTo(new byte[] { 4 }));
            Assert.That(File.Exists(Path.Combine(_folder, "key.tmp")), Is.False);
        }

        [Test]
        public void DeleteRemovesTheSaveAndItsTempFileAndNothingElse()
        {
            _storage.Save("key", new byte[] { 1 });
            _storage.Save("other", new byte[] { 2 });
            File.WriteAllBytes(Path.Combine(_folder, "key.tmp"), new byte[] { 3 });

            _storage.Delete("key");
            _storage.Delete("never_saved");

            Assert.That(_storage.Load("key"), Is.Null);
            Assert.That(Directory.GetFiles(_folder), Is.EquivalentTo(new[] { Path.Combine(_folder, "other") }));
        }

        [Test]
        public void DeletingFromAFolderThatIsNotThereYetDoesNothing()
        {
            Assert.DoesNotThrow(() => _storage.Delete("key"));
        }

        [TestCase("../key")]
        [TestCase("folder/key")]
        [TestCase("folder\\key")]
        [TestCase("")]
        public void AKeyThatIsNotAFileNameIsRejected(string key)
        {
            Assert.Throws<ArgumentException>(() => _storage.Save(key, new byte[] { 1 }));
            Assert.Throws<ArgumentException>(() => _storage.Load(key));
        }
    }
}
