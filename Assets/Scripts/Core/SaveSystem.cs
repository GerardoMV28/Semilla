using UnityEngine;

namespace MisionBotanica.Core
{
    public static class SaveSystem
    {
        private const string KeyHasSave = "MB_HasSave";
        private const string KeyUnlockedLevel = "MB_UnlockedLevel";
        private const string KeyHighScorePrefix = "MB_HighScore_L";
        private const string KeyMusicVol = "MB_MusicVolume";
        private const string KeySfxVol = "MB_SfxVolume";

        public static bool HasSavedProgress => PlayerPrefs.GetInt(KeyHasSave, 0) == 1;

        public static int UnlockedLevel
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(KeyUnlockedLevel, 1), 1, 3);
            set
            {
                int current = UnlockedLevel;
                if (value > current)
                {
                    PlayerPrefs.SetInt(KeyUnlockedLevel, Mathf.Clamp(value, 1, 3));
                }
                PlayerPrefs.SetInt(KeyHasSave, 1);
                PlayerPrefs.Save();
            }
        }

        public static float MusicVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMusicVol, 0.50f));
            set
            {
                PlayerPrefs.SetFloat(KeyMusicVol, Mathf.Clamp01(value));
                PlayerPrefs.Save();
            }
        }

        public static float SfxVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(KeySfxVol, 0.80f));
            set
            {
                PlayerPrefs.SetFloat(KeySfxVol, Mathf.Clamp01(value));
                PlayerPrefs.Save();
            }
        }

        public static void MarkGameStarted()
        {
            PlayerPrefs.SetInt(KeyHasSave, 1);
            if (!PlayerPrefs.HasKey(KeyUnlockedLevel))
                PlayerPrefs.SetInt(KeyUnlockedLevel, 1);
            PlayerPrefs.Save();
        }

        public static int GetHighScore(int level)
        {
            return PlayerPrefs.GetInt(KeyHighScorePrefix + level, 0);
        }

        public static int GetTotalHighScore()
        {
            return GetHighScore(1) + GetHighScore(2) + GetHighScore(3);
        }

        public static void RecordLevelCompletion(int level, int score)
        {
            MarkGameStarted();
            int prev = GetHighScore(level);
            if (score > prev)
            {
                PlayerPrefs.SetInt(KeyHighScorePrefix + level, score);
            }
            if (level < 3)
            {
                UnlockedLevel = Mathf.Max(UnlockedLevel, level + 1);
            }
            PlayerPrefs.Save();
        }
    }
}
