using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blinkstrike
{
    /// <summary>Level list and saved progress (PlayerPrefs).</summary>
    public static class GameProgress
    {
        public const string MenuScene = "MainMenu";
        public static readonly string[] Levels = { "Level_1", "Level_2", "Level_3", "Level_4", "Level_5" };

        // Set to true to open all levels (handy for a demo or a defense)
        public static bool UnlockAll = false;

        private const string Key = "Blinkstrike.UnlockedLevels";

        public static int UnlockedCount =>
            UnlockAll ? Levels.Length : Mathf.Clamp(PlayerPrefs.GetInt(Key, 1), 1, Levels.Length);

        public static bool IsUnlocked(int index) { return index >= 0 && index < UnlockedCount; }

        // A level exists only if its scene is in Build Settings
        public static bool Exists(int index)
        {
            return index >= 0 && index < Levels.Length && Application.CanStreamedLevelBeLoaded(Levels[index]);
        }

        public static bool HasNext(int index) { return Exists(index + 1); }

        public static int CurrentIndex()
        {
            return System.Array.IndexOf(Levels, SceneManager.GetActiveScene().name);
        }

        // Highest unlocked level that actually exists
        public static int ContinueIndex()
        {
            for (int i = UnlockedCount - 1; i >= 0; i--)
                if (Exists(i)) return i;
            return 0;
        }

        public static float Best(int i) => PlayerPrefs.GetFloat("Blinkstrike.BestTime." + Levels[i], 0);
        public static float Last(int i) => PlayerPrefs.GetFloat("Blinkstrike.LastTime." + Levels[i], 0);

        public static void CompleteCurrent(float elapsed)
        {
            int i = CurrentIndex();
            if (i < 0) return;
            PlayerPrefs.SetFloat("Blinkstrike.LastTime." + Levels[i], elapsed);
            if (Best(i) <= 0 || elapsed < Best(i)) PlayerPrefs.SetFloat("Blinkstrike.BestTime." + Levels[i], elapsed);
            int want = Mathf.Min(Levels.Length, i + 2);
            if (want > PlayerPrefs.GetInt(Key, 1))
            {
                PlayerPrefs.SetInt(Key, want);
            }
            PlayerPrefs.Save();
        }

        public static void ResetProgress()
        {
            PlayerPrefs.DeleteKey(Key);
            foreach (string level in Levels)
            {
                PlayerPrefs.DeleteKey("Blinkstrike.LastTime." + level);
                PlayerPrefs.DeleteKey("Blinkstrike.BestTime." + level);
            }
            PlayerPrefs.Save();
        }

        public static void Load(int index)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(Levels[index]);
        }

        public static void LoadMenu()
        {
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded(MenuScene)) SceneManager.LoadScene(MenuScene);
        }

        public const int TeleportFromIndex = 3; 
    }
}
