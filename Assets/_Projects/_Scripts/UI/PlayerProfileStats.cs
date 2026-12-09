using UnityEngine;

internal static class PlayerProfileStats
{
    private const string Prefix = "Meowgical.Profile.Stats.";

    public static void StartAttempt(int level)
    {
        Add("Attempts." + level, 1);
        PlayerPrefs.Save();
    }

    public static void FinishAttempt(int level, LevelDifficulty difficulty, bool won)
    {
        if (!won)
        {
            PlayerPrefs.SetInt(Prefix + "Streak", 0);
            PlayerPrefs.Save();
            return;
        }

        int streak = Add("Streak", 1);
        PlayerPrefs.SetInt(Prefix + "BestStreak", Mathf.Max(Get("BestStreak"), streak));
        string clearedKey = "Cleared." + level;
        if (Get(clearedKey) == 0)
        {
            PlayerPrefs.SetInt(Prefix + clearedKey, 1);
            int attempts = Mathf.Max(1, Get("Attempts." + level));
            Add("Cleared", 1);
            Add("AttemptsForCleared", attempts);
            if (attempts == 1) Add("FirstTryWins", 1);
            if (difficulty == LevelDifficulty.Hard) Add("HardWins", 1);
            if (difficulty == LevelDifficulty.SuperHard) Add("SuperHardWins", 1);
        }
        PlayerPrefs.Save();
    }

    public static string[] Values()
    {
        int cleared = Get("Cleared");
        return new[]
        {
            Get("FirstTryWins").ToString(),
            Get("BestStreak").ToString(),
            Get("HardWins").ToString(),
            Get("SuperHardWins").ToString(),
            cleared.ToString(),
            cleared > 0 ? ((float)Get("AttemptsForCleared") / cleared).ToString("0.0") : "—"
        };
    }

    private static int Get(string key) => PlayerPrefs.GetInt(Prefix + key);

    private static int Add(string key, int amount)
    {
        int value = Get(key) + amount;
        PlayerPrefs.SetInt(Prefix + key, value);
        return value;
    }
}
