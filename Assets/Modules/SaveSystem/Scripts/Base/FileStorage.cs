using System;
using System.IO;

namespace Game.SaveSystem
{
    /// <summary>
    /// Keeps every save in a file of its own, named by its key, in one folder (the game passes
    /// <c>Application.persistentDataPath</c>).
    /// </summary>
    /// <remarks>
    /// A save is written to "key.tmp" first and takes the old file's place only once it is complete and on the disk: a
    /// mobile OS kills the game whenever it likes, and a half-written file must never replace a good save. A kill between
    /// dropping the old file and moving the new one in leaves only the ".tmp" file, and <see cref="Load"/> reads that.
    /// </remarks>
    public class FileStorage : IDataStorage
    {
        private const string TempExtension = ".tmp";

        private readonly string _folder;

        public FileStorage(string folder)
        {
            if (string.IsNullOrEmpty(folder))
                throw new ArgumentException("The save folder cannot be empty.", nameof(folder));

            _folder = folder;
        }

        public void Save(string key, byte[] data)
        {
            string path = PathOf(key);
            string temp = path + TempExtension;

            Directory.CreateDirectory(_folder);
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(data, 0, data.Length);
                stream.Flush(true);
            }

            if (File.Exists(path))
                File.Delete(path);
            File.Move(temp, path);
        }

        public byte[] Load(string key)
        {
            string path = PathOf(key);
            if (File.Exists(path))
                return File.ReadAllBytes(path);

            string temp = path + TempExtension;
            return File.Exists(temp) ? File.ReadAllBytes(temp) : null;
        }

        public void Delete(string key)
        {
            string path = PathOf(key);
            DeleteIfExists(path);
            DeleteIfExists(path + TempExtension);
        }

        private string PathOf(string key)
        {
            if (string.IsNullOrEmpty(key)
                || key.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
                || key.IndexOf('/') >= 0
                || key.IndexOf('\\') >= 0)
                throw new ArgumentException($"The save key \"{key}\" cannot be a file name.", nameof(key));

            return Path.Combine(_folder, key);
        }

        private static void DeleteIfExists(string path)
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }
}
