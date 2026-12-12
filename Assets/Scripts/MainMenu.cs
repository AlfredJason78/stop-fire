using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Title screen and level select. Added automatically by GameBootstrap in the "Main Menu" scene.
public class MainMenu : MonoBehaviour
{
    public static bool OpenLevelSelectOnLoad;

    Canvas canvas;
    GameObject home;
    GameObject levelSelect;
    RectTransform cardRow;
    RectTransform title;

    void Start()
    {
        Time.timeScale = 1f;
        Build(true);
        ShowLevelSelect(OpenLevelSelectOnLoad);
        OpenLevelSelectOnLoad = false;
    }

    // Builds the home screen as it looks when Play is pressed, so the editor's Game view matches it.
    // Called by EditModePreview; returns the menu canvas.
    public Canvas BuildEditorPreview()
    {
        Build(false);
        ShowLevelSelect(false);
        return canvas;
    }

    void Build(bool withEventSystem)
    {
        canvas = UIKit.CreateCanvas("Menu", 10, withEventSystem);

        var shade = UIKit.Image(canvas.transform, "Shade", new Color(0.05f, 0.03f, 0.12f, 0.45f));
        UIKit.Stretch(shade.rectTransform);

        BuildHome();
        BuildLevelSelect();
    }

    void Update()
    {
        if (title != null)
        {
            float s = 1f + 0.03f * Mathf.Sin(Time.unscaledTime * 2.2f);
            title.localScale = new Vector3(s, s, 1f);
            title.localRotation = Quaternion.Euler(0f, 0f, 1.5f * Mathf.Sin(Time.unscaledTime * 1.3f));
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (levelSelect.activeSelf) ShowLevelSelect(false);
        }
    }

    // ---------- Home ----------
    void BuildHome()
{
    home = UIKit.Rect(canvas.transform, "Home", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero).gameObject;
    UIKit.Stretch((RectTransform)home.transform);
    var root = home.transform;

    var titleText = UIKit.Text(root, "Title", "STOP THE FIRE!", 150f, UIKit.Orange);
    titleText.outlineWidth = 0.2f;
    titleText.outlineColor = new Color32(60, 10, 0, 255);
    title = titleText.rectTransform;
    Center(title, new Vector2(0f, 300f), new Vector2(1600f, 200f));

    AddButton(root, "PLAY", UIKit.Green, () => { Sfx.Click(); ShowLevelSelect(true); }, new Vector2(0f, 30f), 56f);
    AddButton(root, "QUIT", UIKit.Red, Quit, new Vector2(0f, -90f), 44f);

    var infoBox = UIKit.Box(root, "Info Panel", UIKit.Panel, UIKit.Orange);
    Center(infoBox.rectTransform, new Vector2(0f, -245f), new Vector2(1000f, 140f));

    var subtitle = UIKit.Text(
        infoBox.transform,
        "Subtitle",
        "Put out every fire before the time runs out",
        28f,
        UIKit.Orange
    );
    subtitle.fontStyle = FontStyles.Bold;
    subtitle.outlineWidth = 0.12f;
    subtitle.outlineColor = new Color32(60, 10, 0, 255);
    Center(subtitle.rectTransform, new Vector2(0f, 30f), new Vector2(930f, 50f));

    var hint = UIKit.Text(
        infoBox.transform,
        "Hint",
        "Each run starts at $0. Put out fires to earn money for upgrades.",
        20f,
        UIKit.Orange
    );
    hint.fontStyle = FontStyles.Bold;
    hint.outlineWidth = 0.12f;
    hint.outlineColor = new Color32(60, 10, 0, 255);
    Center(hint.rectTransform, new Vector2(0f, -30f), new Vector2(930f, 45f));
}

    // ---------- Level select ----------

    void BuildLevelSelect()
    {
        levelSelect = UIKit.Rect(canvas.transform, "Level Select", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero).gameObject;
        UIKit.Stretch((RectTransform)levelSelect.transform);
        var root = levelSelect.transform;

        var heading = UIKit.Text(root, "Title", "SELECT LEVEL", 100f, UIKit.Orange);
        heading.outlineWidth = 0.2f;
        heading.outlineColor = new Color32(60, 10, 0, 255);
        Center(heading.rectTransform, new Vector2(0f, 360f), new Vector2(1400f, 140f));

        cardRow = UIKit.Rect(root, "Cards", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(1500f, 560f));

        AddButton(root, "BACK", UIKit.Red, () => { Sfx.Click(); ShowLevelSelect(false); }, new Vector2(0f, -380f), 44f);
    }

    void RebuildCards()
    {
        for (int i = cardRow.childCount - 1; i >= 0; i--) Destroy(cardRow.GetChild(i).gameObject);

        float spacing = 490f;
        float startX = -spacing * (GameData.LevelCount - 1) * 0.5f;
        for (int i = 1; i <= GameData.LevelCount; i++)
            BuildCard(i, new Vector2(startX + spacing * (i - 1), 0f));
    }

    void BuildCard(int level, Vector2 position)
    {
        bool unlocked = GameData.IsUnlocked(level);
        bool completed = GameData.IsCompleted(level);
        Color accent = completed ? UIKit.Green : unlocked ? UIKit.Orange : UIKit.Locked;

        var card = UIKit.Box(cardRow, "Level " + level, unlocked ? UIKit.Panel : UIKit.Navy, accent, 8f);
        Center(card.rectTransform, position, new Vector2(440f, 560f));
        var t = card.transform;

        var number = UIKit.Text(t, "Number", "LEVEL " + level, 66f, unlocked ? UIKit.TextLight : UIKit.TextDim);
        Center(number.rectTransform, new Vector2(0f, 200f), new Vector2(400f, 90f));

        var subtitle = UIKit.Text(t, "Subtitle", GameData.LevelSubtitles[level - 1], 34f, accent);
        Center(subtitle.rectTransform, new Vector2(0f, 130f), new Vector2(400f, 50f));

        string status = completed
            ? "Cleared!\nBest: " + GameData.FormatTime(GameData.GetBestTime(level))
            : unlocked ? "Not cleared yet" : $"LOCKED\nBeat Level {level - 1} to unlock";
        var statusText = UIKit.Text(t, "Status", status, 34f, completed ? UIKit.Green : unlocked ? UIKit.TextLight : UIKit.TextDim);
        Center(statusText.rectTransform, new Vector2(0f, 20f), new Vector2(400f, 110f));

        var limit = UIKit.Text(t, "Time Limit", "Time limit: " + GameData.FormatClock(GameData.TimeLimitFor(level)), 28f, UIKit.TextDim);
        limit.fontStyle = FontStyles.Normal;
        Center(limit.rectTransform, new Vector2(0f, -80f), new Vector2(400f, 40f));

        string label = completed ? "REPLAY" : unlocked ? "PLAY" : "LOCKED";
        var play = UIKit.Button(t, "Play", label, unlocked ? UIKit.Green : UIKit.Locked, () => { Sfx.Click(); GameData.LoadLevel(level); }, 44f);
        Center((RectTransform)play.transform, new Vector2(0f, -190f), new Vector2(320f, 96f));
        play.interactable = unlocked;
    }

    void ShowLevelSelect(bool show)
    {
        if (show) RebuildCards();
        home.SetActive(!show);
        levelSelect.SetActive(show);
    }

    void Quit()
    {
        Sfx.Click();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------- Helpers ----------

    static void AddButton(Transform parent, string label, Color color, UnityEngine.Events.UnityAction onClick,
        Vector2 position, float fontSize, float width = 520f)
    {
        var b = UIKit.Button(parent, label, label, color, onClick, fontSize);
        Center((RectTransform)b.transform, position, new Vector2(width, 96f));
    }

    static void Center(RectTransform rt, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }
}
