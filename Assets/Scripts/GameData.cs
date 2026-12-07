using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameData
{
    public const string MainMenuScene = "Main Menu";

    public static readonly string[] LevelScenes = { "Level 1", "Level 2", "Level 3" };
    public static readonly float[] LevelTimeLimits = { 60f, 90f, 120f };
    public static readonly string[] LevelSubtitles = { "Forest Edge", "Deep Woods", "Sakura Night" };

    public const int FireReward = 15;
    public const int BlueFireReward = 25;

    // Everything below lives in memory only. Money and upgrades reset at the start of every attempt
    // (restarting a level or loading another one). Unlocked levels and best times last until the
    // game is stopped, so a fresh Play session always starts with only Level 1 open.
    static int money;
    static int unlockedLevel = 1;
    static readonly float[] bestTimes = new float[3];

    public static event System.Action MoneyChanged;

    public static int LevelCount => LevelScenes.Length;

    // Also runs when entering Play mode with domain reload turned off, so nothing leaks between sessions.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession()
    {
        money = 0;
        unlockedLevel = 1;
        System.Array.Clear(bestTimes, 0, bestTimes.Length);
        Upgrades.ResetAll();
        MoneyChanged = null;
    }

    // Called when a level (re)starts: the player begins every attempt broke and without upgrades.
    public static void StartAttempt()
    {
        Upgrades.ResetAll();
        Money = 0;
    }

    public static int Money
    {
        get => money;
        private set
        {
            money = Mathf.Max(0, value);
            MoneyChanged?.Invoke();
        }
    }

    public static void AddMoney(int amount) => Money += amount;

    public static bool TrySpend(int amount)
    {
        if (Money < amount) return false;
        Money -= amount;
        return true;
    }

    // 1-based number of the highest level the player may play.
    public static int UnlockedLevel => Mathf.Clamp(unlockedLevel, 1, LevelCount);

    public static bool IsUnlocked(int levelNumber) => levelNumber <= UnlockedLevel;

    public static void MarkCompleted(int levelNumber, float time)
    {
        unlockedLevel = Mathf.Max(unlockedLevel, Mathf.Min(levelNumber + 1, LevelCount));

        float best = GetBestTime(levelNumber);
        if (best <= 0f || time < best)
            bestTimes[levelNumber - 1] = time;
    }

    public static bool IsCompleted(int levelNumber) => GetBestTime(levelNumber) > 0f;

    public static float GetBestTime(int levelNumber) =>
        levelNumber >= 1 && levelNumber <= bestTimes.Length ? bestTimes[levelNumber - 1] : 0f;

    // Returns 1-based level number for a scene name, or 0 if it is not a level.
    public static int LevelNumberOf(string sceneName)
    {
        for (int i = 0; i < LevelScenes.Length; i++)
            if (LevelScenes[i] == sceneName) return i + 1;
        return 0;
    }

    public static float TimeLimitFor(int levelNumber) =>
        LevelTimeLimits[Mathf.Clamp(levelNumber - 1, 0, LevelTimeLimits.Length - 1)];

    public static void LoadLevel(int levelNumber)
    {
        if (levelNumber < 1 || levelNumber > LevelCount || !IsUnlocked(levelNumber)) return;
        Time.timeScale = 1f;
        SceneManager.LoadScene(LevelScenes[levelNumber - 1]);
    }

    public static void LoadMainMenu(bool openLevelSelect)
    {
        Time.timeScale = 1f;
        MainMenu.OpenLevelSelectOnLoad = openLevelSelect;
        SceneManager.LoadScene(MainMenuScene);
    }

    public static string FormatTime(float seconds)
    {
        seconds = Mathf.Max(0f, seconds);
        int m = (int)(seconds / 60f);
        float s = seconds - m * 60f;
        return $"{m}:{s:00.0}";
    }

    public static string FormatClock(float seconds)
    {
        int total = Mathf.CeilToInt(Mathf.Max(0f, seconds));
        return $"{total / 60}:{total % 60:00}";
    }
}
