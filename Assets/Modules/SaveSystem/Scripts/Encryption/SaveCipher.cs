using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Game.SaveSystem
{
    /// <summary>
    /// Encrypts a save so that it can be neither read nor edited by hand: AES-256-CBC with a fresh IV on every write,
    /// then HMAC-SHA256 over the save's key and everything written (encrypt-then-MAC). A changed byte, a save copied
    /// under another key and a save made with another secret are all refused before anything is decrypted.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Layout: <c>A7 50 53 version</c> (4 bytes) | IV (16) | ciphertext (PKCS7, a multiple of 16) | tag (32). The first
    /// byte, 0xA7, cannot start UTF-8 text, so an encrypted save is never taken for a plain JSON one; the version
    /// byte lets a later format tell its saves from these.
    /// </para>
    /// <para>
    /// The crypto classes are made with <c>new</c>, never through their <c>Create()</c> factories: those look the class
    /// up by name in <c>CryptoConfig</c>, which managed code stripping cannot see, and come back null in a build.
    /// </para>
    /// </remarks>
    public sealed class SaveCipher
    {
        /// <summary>The shortest secret accepted. The keys are derived from it, so any length from this on works.</summary>
        public const int MinSecretLength = 16;

        private const byte FormatVersion = 1;
        private const int MagicLength = 4;
        private const int IvLength = 16;
        private const int BlockLength = 16;
        private const int TagLength = 32;
        private const int HeaderLength = MagicLength + IvLength;

        private static readonly byte[] Magic = { 0xA7, 0x50, 0x53, FormatVersion };

        private readonly byte[] _encryptionKey;
        private readonly byte[] _macKey;

        /// <param name="secret">The game's own secret, the same in every build: saves made with one cannot be read with another.</param>
        public SaveCipher(byte[] secret)
        {
            if (secret == null || secret.Length < MinSecretLength)
                throw new ArgumentException($"The save secret needs at least {MinSecretLength} bytes.", nameof(secret));

            // Two keys, never the same one for both jobs.
            _encryptionKey = Derive(secret, "Game.SaveSystem/encryption");
            _macKey = Derive(secret, "Game.SaveSystem/authentication");
        }

        /// <summary>Whether the bytes are a save this class wrote — of any format version — rather than a plain one.</summary>
        public static bool IsEncrypted(byte[] data)
        {
            return data != null && data.Length >= MagicLength &&
                   data[0] == Magic[0] && data[1] == Magic[1] && data[2] == Magic[2];
        }

        /// <param name="key">The save's key: the tag covers it, so the save reads back only under the same key.</param>
        public byte[] Encrypt(string key, byte[] plain)
        {
            if (key == null)
                throw new ArgumentNullException(nameof(key));
            if (plain == null)
                throw new ArgumentNullException(nameof(plain));

            var iv = new byte[IvLength];
            using (var random = new RNGCryptoServiceProvider())
                random.GetBytes(iv);

            byte[] ciphertext;
            using (AesManaged aes = CreateAes(iv))
            using (ICryptoTransform encryptor = aes.CreateEncryptor())
                ciphertext = encryptor.TransformFinalBlock(plain, 0, plain.Length);

            var result = new byte[HeaderLength + ciphertext.Length + TagLength];
            Buffer.BlockCopy(Magic, 0, result, 0, MagicLength);
            Buffer.BlockCopy(iv, 0, result, MagicLength, IvLength);
            Buffer.BlockCopy(ciphertext, 0, result, HeaderLength, ciphertext.Length);

            byte[] tag = Tag(key, result, result.Length - TagLength);
            Buffer.BlockCopy(tag, 0, result, result.Length - TagLength, TagLength);
            return result;
        }

        /// <exception cref="InvalidDataException">
        /// The bytes are not an encrypted save, are cut short, were changed, or were encrypted under another key or with
        /// another secret.
        /// </exception>
        public byte[] Decrypt(string key, byte[] data)
        {
            if (key == null)
                throw new ArgumentNullException(nameof(key));
            if (!IsEncrypted(data))
                throw new InvalidDataException("Not an encrypted save.");
            if (data[MagicLength - 1] != FormatVersion)
                throw new InvalidDataException($"Unknown encrypted save format {data[MagicLength - 1]}: this game reads {FormatVersion}.");

            int ciphertextLength = data.Length - HeaderLength - TagLength;
            if (ciphertextLength < BlockLength || ciphertextLength % BlockLength != 0)
                throw new InvalidDataException($"The encrypted save is cut short ({data.Length} bytes).");

            byte[] expected = Tag(key, data, data.Length - TagLength);
            if (!SameBytes(expected, data, data.Length - TagLength))
                throw new InvalidDataException("The encrypted save was changed, or was made under another key or with another secret.");

            var iv = new byte[IvLength];
            Buffer.BlockCopy(data, MagicLength, iv, 0, IvLength);

            try
            {
                using (AesManaged aes = CreateAes(iv))
                using (ICryptoTransform decryptor = aes.CreateDecryptor())
                    return decryptor.TransformFinalBlock(data, HeaderLength, ciphertextLength);
            }
            catch (CryptographicException exception)
            {
                // Cannot happen past a valid tag, but a bad padding must not escape as anything else.
                throw new InvalidDataException("The encrypted save cannot be decrypted: " + exception.Message, exception);
            }
        }

        private AesManaged CreateAes(byte[] iv)
        {
            return new AesManaged
            {
                KeySize = 256,
                BlockSize = BlockLength * 8,
                Mode = CipherMode.CBC,
                Padding = PaddingMode.PKCS7,
                Key = _encryptionKey,
                IV = iv,
            };
        }

        /// <summary>HMAC of the key (its length first, so no two keys and contents run together) and the first bytes of the save.</summary>
        private byte[] Tag(string key, byte[] data, int count)
        {
            byte[] keyBytes = Encoding.UTF8.GetBytes(key);
            int length = keyBytes.Length;
            // Little-endian whatever the platform, so a save reads back on any device.
            var keyLength = new[] { (byte)length, (byte)(length >> 8), (byte)(length >> 16), (byte)(length >> 24) };

            using (var hmac = new HMACSHA256(_macKey))
            {
                hmac.TransformBlock(keyLength, 0, keyLength.Length, null, 0);
                hmac.TransformBlock(keyBytes, 0, keyBytes.Length, null, 0);
                hmac.TransformFinalBlock(data, 0, count);
                return hmac.Hash;
            }
        }

        private static byte[] Derive(byte[] secret, string purpose)
        {
            using (var hmac = new HMACSHA256(secret))
                return hmac.ComputeHash(Encoding.UTF8.GetBytes(purpose));
        }

        /// <summary>Compares the whole tag whatever differs first, so the time taken tells nothing about the right one.</summary>
        private static bool SameBytes(byte[] expected, byte[] data, int offset)
        {
            int difference = 0;
            for (int i = 0; i < expected.Length; i++)
                difference |= expected[i] ^ data[offset + i];
            return difference == 0;
        }
    }
}
