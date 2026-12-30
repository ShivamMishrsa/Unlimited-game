using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>The player's progress on this phone.</summary>
    public static class SaveData
    {
        /// <summary>Self-playing tests turn this on, so they never touch the real progress.</summary>
        public static bool ReadOnly;

        static Profile _now;
        static SaveStore _store;

        public static Profile Now => _now ?? (_now = Load());

        static Profile Load()
        {
            _store = new SaveStore(Application.persistentDataPath);
            var profile = _store.Load();
            if (profile != null) return profile;
            // Versions before 0.5 kept three numbers in another place.
            return new Profile { BestScore = PlayerPrefs.GetInt("best_score", 0), BestDistance = PlayerPrefs.GetFloat("best_distance", 0f), Coins = PlayerPrefs.GetInt("coins", 0) };
        }

        public static bool Save()
        {
            var now = Now;          // loading also opens the store
            return ReadOnly || _store.Save(now);
        }

        /// <summary>
        /// Saves the progress as if the run ended now, without ending it. If the phone closes the game in the
        /// background, the coins of that run are kept; if the player comes back, the run simply goes on.
        /// </summary>
        public static bool SaveWith(RunSimulation sim, int dailyDay)
        {
            if (ReadOnly) return true;
            var copy = JsonUtility.FromJson<Profile>(JsonUtility.ToJson(Now));
            copy.AddRun(sim, dailyDay);
            copy.Usage.CountRun(Profile.DayOf(System.DateTime.Now));
            return _store.Save(copy);
        }

#if UNITY_EDITOR || SLIDVENTURE_DEMO
        /// <summary>For tests: an empty profile in memory, or a real file in another folder.</summary>
        public static void UseTest(string folder = null)
        {
            ReadOnly = folder == null;
            _store = folder == null ? null : new SaveStore(folder);
            _now = _store?.Load() ?? new Profile();
        }
#endif
    }
}
