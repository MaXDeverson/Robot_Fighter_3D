using System;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace Game.SaveSystem.Tests
{
    public class SaveCipherTests
    {
        private static readonly byte[] Secret = Enumerable.Range(1, 32).Select(i => (byte)i).ToArray();
        private static readonly byte[] Plain = Encoding.UTF8.GetBytes("{\"Coins\":120,\"Name\":\"Картопля\"}");

        private SaveCipher _cipher;

        [SetUp]
        public void SetUp()
        {
            _cipher = new SaveCipher(Secret);
        }

        [Test]
        public void ASaveDecryptsBackToTheSameBytes()
        {
            byte[] encrypted = _cipher.Encrypt("player_data", Plain);

            Assert.That(_cipher.Decrypt("player_data", encrypted), Is.EqualTo(Plain));
            Assert.That(new SaveCipher(Secret.ToArray()).Decrypt("player_data", encrypted), Is.EqualTo(Plain),
                "another instance with the same secret, as after a restart");
        }

        [Test]
        public void TheEncryptedSaveShowsNothingOfTheJson()
        {
            byte[] encrypted = _cipher.Encrypt("player_data", Plain);
            string asText = Encoding.UTF8.GetString(encrypted);

            Assert.That(SaveCipher.IsEncrypted(encrypted), Is.True);
            Assert.That(asText, Does.Not.Contain("Coins"));
            Assert.That(asText, Does.Not.Contain("120"));
        }

        [Test]
        public void EverySaveOfTheSameDataIsDifferent()
        {
            Assert.That(_cipher.Encrypt("player_data", Plain), Is.Not.EqualTo(_cipher.Encrypt("player_data", Plain)),
                "a fresh IV each time");
        }

        [TestCase("")]
        [TestCase("{}")]
        [TestCase("exactly 16 bytes")]
        public void AnyLengthRoundTrips(string text)
        {
            byte[] plain = Encoding.UTF8.GetBytes(text);

            Assert.That(_cipher.Decrypt("k", _cipher.Encrypt("k", plain)), Is.EqualTo(plain));
        }

        [Test]
        public void AChangedByteAnywhereIsRefused()
        {
            byte[] encrypted = _cipher.Encrypt("player_data", Plain);

            for (int i = 0; i < encrypted.Length; i++)
            {
                byte[] changed = encrypted.ToArray();
                changed[i] ^= 0x01;
                // The first three bytes make it not an encrypted save at all, the fourth an unknown version: refused too.
                Assert.Throws<InvalidDataException>(() => _cipher.Decrypt("player_data", changed), $"byte {i}");
            }
        }

        [Test]
        public void ASaveCutShortIsRefused()
        {
            byte[] encrypted = _cipher.Encrypt("player_data", Plain);

            Assert.Throws<InvalidDataException>(() => _cipher.Decrypt("player_data", encrypted.Take(encrypted.Length - 1).ToArray()));
            Assert.Throws<InvalidDataException>(() => _cipher.Decrypt("player_data", encrypted.Take(20).ToArray()));
        }

        [Test]
        public void ASaveReadsBackOnlyUnderItsOwnKey()
        {
            byte[] encrypted = _cipher.Encrypt("player_data", Plain);

            Assert.Throws<InvalidDataException>(() => _cipher.Decrypt("other_data", encrypted));
        }

        [Test]
        public void ASaveMadeWithAnotherSecretIsRefused()
        {
            byte[] otherSecret = Secret.Select(b => (byte)(b + 1)).ToArray();
            byte[] encrypted = new SaveCipher(otherSecret).Encrypt("player_data", Plain);

            Assert.Throws<InvalidDataException>(() => _cipher.Decrypt("player_data", encrypted));
        }

        [Test]
        public void PlainJsonIsNotTakenForAnEncryptedSave()
        {
            Assert.That(SaveCipher.IsEncrypted(Plain), Is.False);
            Assert.That(SaveCipher.IsEncrypted(Encoding.UTF8.GetPreamble().Concat(Plain).ToArray()), Is.False, "with a BOM");
            Assert.That(SaveCipher.IsEncrypted(new byte[0]), Is.False);
            Assert.That(SaveCipher.IsEncrypted(null), Is.False);
            Assert.Throws<InvalidDataException>(() => _cipher.Decrypt("player_data", Plain));
        }

        [Test]
        public void AShortSecretIsRejected()
        {
            Assert.Throws<ArgumentException>(() => new SaveCipher(new byte[SaveCipher.MinSecretLength - 1]));
            Assert.Throws<ArgumentException>(() => new SaveCipher(null));
        }
    }
}
