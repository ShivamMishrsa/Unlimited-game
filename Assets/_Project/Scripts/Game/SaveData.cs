using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>What is remembered between runs on this phone.</summary>
    public static class SaveData
    {
        public static int BestScore { get => PlayerPrefs.GetInt("best_score", 0); private set => PlayerPrefs.SetInt("best_score", value); }
        public static float BestDistance { get => PlayerPrefs.GetFloat("best_distance", 0f); private set => PlayerPrefs.SetFloat("best_distance", value); }
        public static int Coins { get => PlayerPrefs.GetInt("coins", 0); private set => PlayerPrefs.SetInt("coins", value); }

        /// <summary>Self-playing tests turn this on, so they never touch the real scores.</summary>
        public static bool ReadOnly;

        public static void AddRun(int score, float distance, int coins)
        {
            if (ReadOnly) return;
            if (score > BestScore) BestScore = score;
            if (distance > BestDistance) BestDistance = distance;
            Coins += coins;
            PlayerPrefs.Save();
        }
    }
}
