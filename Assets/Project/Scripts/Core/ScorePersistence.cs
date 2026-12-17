using UnityEngine;

namespace Gifted
{
    public static class ScorePersistence
    {
        public const string BestScoreKey = "Gifted_PersonalBest";

        public static int GetPersonalBest()
        {
            return Mathf.Max(0, PlayerPrefs.GetInt(BestScoreKey, 0));
        }

        public static bool TryUpdatePersonalBest(int score, out int currentBest)
        {
            int stored = GetPersonalBest();
            if (score > stored)
            {
                PlayerPrefs.SetInt(BestScoreKey, score);
                PlayerPrefs.Save();
                currentBest = score;
                return true;
            }

            currentBest = stored;
            return false;
        }
    }
}
