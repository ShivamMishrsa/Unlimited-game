using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Slidventure.Core
{
    /// <summary>
    /// Keeps the profile in a file. The old file stays as a backup until the new one is complete,
    /// so a phone that switches off in the middle of saving loses at most the last change.
    /// </summary>
    public sealed class SaveStore
    {
        readonly string _main, _backup, _temp;

        public SaveStore(string folder)
        {
            Directory.CreateDirectory(folder);
            _main = Path.Combine(folder, "progress.sav");
            _backup = _main + ".bak";
            _temp = _main + ".tmp";
        }

        /// <summary>Null when there is no usable file at all.</summary>
        public Profile Load() => Read(_main) ?? Read(_backup);

        public bool Save(Profile profile)
        {
            try
            {
                string json = JsonUtility.ToJson(profile);
                using (var file = new FileStream(_temp, FileMode.Create, FileAccess.Write))
                {
                    var bytes = Encoding.UTF8.GetBytes(Sum(json) + "\n" + json);
                    file.Write(bytes, 0, bytes.Length);
                    file.Flush(true);       // really on the disk, not only in memory
                }
                // A damaged main file must never replace a good backup.
                if (File.Exists(_main))
                {
                    if (Read(_main) != null) { File.Delete(_backup); File.Move(_main, _backup); }
                    else File.Delete(_main);
                }
                File.Move(_temp, _main);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Progress was not saved: " + e.Message);
                return false;
            }
        }

        static Profile Read(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                string text = File.ReadAllText(path, Encoding.UTF8);
                int line = text.IndexOf('\n');
                if (line < 0 || text.Substring(0, line) != Sum(text.Substring(line + 1))) return null;
                var profile = JsonUtility.FromJson<Profile>(text.Substring(line + 1));
                profile?.Repair();
                return profile;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException) { return null; }
        }

        /// <summary>Finds damaged files. It is not a protection against cheating.</summary>
        static string Sum(string text)
        {
            uint h = 2166136261;
            foreach (char c in text) h = (h ^ c) * 16777619;
            return h.ToString("x8");
        }
    }
}
