using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Runs a level: wires up the player, fires and hose, draws the HUD, counts down the timer
// and shows the pause, shop, complete and fail screens. Added automatically by GameBootstrap.
public class LevelManager : MonoBehaviour
{
    enum State { Playing, Paused, Won, Lost }

    public static bool InputBlocked => instance != null && instance.state != State.Playing;

    static LevelManager instance;

    int levelNumber;
    float timeLimit;
    float elapsed;
    int totalFires;
    int earned;
    float winDelay = -1f;
    State state = State.Playing;
    string introText = "Put the fires out quickly!";

    Canvas canvas;
    RectTransform timerFill;
    Image timerFillImage;
    TextMeshProUGUI timerText;
    TextMeshProUGUI moneyText;
    TextMeshProUGUI firesText;
    CanvasGroup banner;
    float bannerTime;
    GameObject openPanel;

    void Awake()
    {
        instance = this;
        Time.timeScale = 1f;
        levelNumber = GameData.LevelNumberOf(SceneManager.GetActiveScene().name);
        timeLimit = GameData.TimeLimitFor(levelNumber);
        GameData.StartAttempt(); // every attempt starts with $0 and no upgrades
    }

    void Start()
    {
        var player = SetUpPlayer();
        SetUpFires();
        SetUpHose(player);
        HideOldHud();
        BuildHud();

        Fire.Extinguished += OnFireExtinguished;
        GameData.MoneyChanged += RefreshMoney;
        RefreshMoney();
        RefreshFires();
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
        Fire.Extinguished -= OnFireExtinguished;
        GameData.MoneyChanged -= RefreshMoney;
        Time.timeScale = 1f;
    }

    // ---------- Scene wiring ----------

    PlayerMovement SetUpPlayer()
    {
        var go = GameObject.Find("Player");
        if (go == null) return null;

        var sprite = go.GetComponent<SpriteRenderer>();
        if (sprite != null && sprite.sortingOrder < 4) sprite.sortingOrder = 4;

        var rb = go.GetComponent<Rigidbody2D>();
        if (rb == null)
        {
            rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
        }
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        var hosePoint = go.transform.Find("HosePoint");
        if (hosePoint == null)
        {
            hosePoint = new GameObject("HosePoint").transform;
            hosePoint.SetParent(go.transform, false);
            hosePoint.localPosition = HoseRenderer.DefaultNozzleOffset;
        }

        var sprayer = go.GetComponent<WaterSprayer>();
        if (sprayer == null) sprayer = go.AddComponent<WaterSprayer>();
        if (sprayer.hosePoint == null) sprayer.hosePoint = hosePoint;

        var movement = go.GetComponent<PlayerMovement>();
        if (movement == null) movement = go.AddComponent<PlayerMovement>();
        if (movement.waterSprayer == null) movement.waterSprayer = sprayer;
        return movement;
    }

    void SetUpFires()
    {
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                string n = sr.gameObject.name;
                bool isFire = (n.StartsWith("Fire") || n.StartsWith("Blue Fire")) && !n.StartsWith("Fire Truck");
                if (isFire && sr.GetComponent<Fire>() == null) sr.gameObject.AddComponent<Fire>();
            }
        }
        totalFires = Fire.Active.Count;
    }

    void SetUpHose(PlayerMovement player)
    {
        var truck = GameObject.Find("Fire Truck");
        if (truck == null || player == null) return;
        var hose = truck.GetComponent<HoseRenderer>();
        if (hose == null) hose = truck.AddComponent<HoseRenderer>();
        hose.Bind(player.transform, player.waterSprayer != null ? player.waterSprayer.hosePoint : null);
    }

    // The old HUD mixed world-space sprites with screen-space text, which is why the text drifted
    // off its boxes at other resolutions. It is replaced by a single screen-space HUD.
    void HideOldHud()
    {
        introText = FindIntroText(gameObject.scene, introText);
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            string n = root.name;
            if (n.EndsWith("Square Timer") || n.EndsWith("Square Shop"))
            {
                root.SetActive(false);
            }
            else if (root.GetComponent<Canvas>() != null && root != gameObject)
            {
                root.SetActive(false);
            }
        }
    }

    // The level's intro line lives in the old (now disabled) scene canvas.
    static string FindIntroText(Scene scene, string fallback)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.GetComponent<Canvas>() == null || root.GetComponent<LevelManager>() != null) continue;
            foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
                if (t.text.Contains("fire")) fallback = t.text.Trim();
        }
        return fallback;
    }

    // ---------- Edit-mode preview ----------

    // Builds the HUD exactly as it looks on the first frame of play, so the Game view in the editor
    // matches what appears after pressing Play. Called by EditModePreview; returns the HUD canvas.
    public Canvas BuildEditorPreview(Scene scene)
    {
        levelNumber = GameData.LevelNumberOf(scene.name);
        timeLimit = GameData.TimeLimitFor(levelNumber);
        introText = FindIntroText(scene, introText);

        totalFires = 0;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>())
            {
                string n = sr.gameObject.name;
                if ((n.StartsWith("Fire") || n.StartsWith("Blue Fire")) && !n.StartsWith("Fire Truck")) totalFires++;
            }

        BuildHud(false);
        moneyText.text = "$0";
        firesText.text = $"LEVEL {levelNumber}   <color=#FF7A1A>FIRES {totalFires}/{totalFires}</color>";
        UpdateTimerHud();
        return canvas;
    }

    // ---------- HUD ----------

    void BuildHud(bool withEventSystem = true)
    {
        canvas = UIKit.CreateCanvas("HUD", 10, withEventSystem);
        var root = canvas.transform;

        // Timer bar, top centre.
        var timerBox = UIKit.Box(root, "Timer", UIKit.Navy, UIKit.Yellow, 6f);
        SetTop(timerBox.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(760f, 86f));
        var barArea = UIKit.Rect(timerBox.transform, "Bar Area", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        UIKit.Stretch(barArea, 12f);
        timerFillImage = UIKit.Image(barArea, "Bar", UIKit.Orange);
        timerFill = timerFillImage.rectTransform;
        UIKit.Stretch(timerFill);
        timerText = UIKit.FillText(timerBox.transform, "", 46f, UIKit.TextLight);

        // Level and fires counter, top left.
        var infoBox = UIKit.Box(root, "Info", UIKit.Panel, UIKit.PanelLight);
        SetTop(infoBox.rectTransform, new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(360f, 86f));
        firesText = UIKit.FillText(infoBox.transform, "", 36f, UIKit.TextLight, 12f);

        // Money, top right.
        var moneyBox = UIKit.Box(root, "Money", UIKit.Panel, UIKit.PanelLight);
        SetTop(moneyBox.rectTransform, new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(280f, 86f));
        moneyText = UIKit.FillText(moneyBox.transform, "", 46f, UIKit.Money);

        // Shop button under the money box.
        var shop = UIKit.Button(root, "Shop", "SHOP", UIKit.Orange, OpenShop, 40f);
        SetTop((RectTransform)shop.transform, new Vector2(1f, 1f), new Vector2(-24f, -126f), new Vector2(280f, 76f));

        // Intro banner that fades out after a few seconds.
        var bannerBox = UIKit.Box(root, "Banner", UIKit.Panel, UIKit.Orange);
        SetTop(bannerBox.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(980f, 150f));
        banner = bannerBox.gameObject.AddComponent<CanvasGroup>();
        banner.blocksRaycasts = false;
        var title = UIKit.Text(bannerBox.transform, "Title", introText, 36f, UIKit.Yellow);
        UIKit.Stretch(title.rectTransform, 14f);
        title.rectTransform.offsetMin = new Vector2(14f, 60f);
        var help = UIKit.Text(bannerBox.transform, "Controls", "Arrows / A-D: move     Up-Down / W-S: aim     Space: spray     Esc: pause", 26f, UIKit.TextDim);
        UIKit.Stretch(help.rectTransform, 14f);
        help.rectTransform.offsetMax = new Vector2(-14f, -80f);
        help.fontStyle = FontStyles.Normal;
    }

    static void SetTop(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    void RefreshMoney()
    {
        if (moneyText != null) moneyText.text = "$" + GameData.Money;
    }

    void RefreshFires()
    {
        if (firesText != null)
            firesText.text = $"LEVEL {levelNumber}   <color=#FF7A1A>FIRES {Fire.Active.Count}/{totalFires}</color>";
    }

    void UpdateTimerHud()
    {
        float remaining = Mathf.Max(0f, timeLimit - elapsed);
        float fraction = timeLimit > 0f ? remaining / timeLimit : 0f;
        timerFill.anchorMax = new Vector2(fraction, 1f);
        timerText.text = GameData.FormatClock(remaining);

        bool urgent = remaining <= 10f;
        timerFillImage.color = urgent ? UIKit.Red : Color.Lerp(UIKit.Red, UIKit.Orange, Mathf.Clamp01(fraction * 3f));
        float pulse = urgent ? 1f + 0.08f * Mathf.Abs(Mathf.Sin(elapsed * 6f)) : 1f;
        timerText.transform.localScale = new Vector3(pulse, pulse, 1f);
    }

    // ---------- Game flow ----------

    void Update()
    {
        if (bannerTime < 5f && banner != null)
        {
            bannerTime += Time.unscaledDeltaTime;
            banner.alpha = bannerTime < 4f ? 1f : 1f - (bannerTime - 4f);
            if (bannerTime >= 5f) banner.gameObject.SetActive(false);
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (state == State.Playing) OpenPause();
            else if (state == State.Paused) ClosePanel();
        }

        if (state != State.Playing) return;

        if (winDelay >= 0f)
        {
            winDelay -= Time.deltaTime;
            if (winDelay < 0f) Win();
            return;
        }

        elapsed += Time.deltaTime;
        UpdateTimerHud();
        if (elapsed >= timeLimit) Lose();
    }

    void OnFireExtinguished(Fire fire)
    {
        earned += fire.reward;
        RefreshFires();
        if (Fire.Active.Count == 0 && state == State.Playing && winDelay < 0f)
            winDelay = 0.8f; // let the last puff play before the results screen
    }

    void OpenShop()
    {
        if (state != State.Playing) return;
        Sfx.Click();
        Pause();
        openPanel = ShopPanel.Create(canvas.transform, Resume).gameObject;
    }

    void OpenPause()
    {
        Sfx.Click();
        Pause();
        var panel = Window("PAUSED", UIKit.Yellow, 560f, out var w);
        AddButton(w, "RESUME", UIKit.Green, ClosePanel, 60f);
        AddButton(w, "RESTART", UIKit.Orange, Restart, -50f);
        AddButton(w, "LEVEL SELECT", UIKit.Water, ToLevelSelect, -160f);
        openPanel = panel;
    }

    void Pause()
    {
        state = State.Paused;
        Time.timeScale = 0f;
    }

    void Resume()
    {
        openPanel = null;
        state = State.Playing;
        Time.timeScale = 1f;
    }

    void ClosePanel()
    {
        if (openPanel != null)
        {
            var shop = openPanel.GetComponent<ShopPanel>();
            if (shop != null)
            {
                shop.Close(); // calls Resume
                return;
            }
            Destroy(openPanel);
        }
        Sfx.Click();
        Resume();
    }

    void Win()
    {
        state = State.Won;
        Time.timeScale = 0f;
        Sfx.Win();

        float previousBest = GameData.GetBestTime(levelNumber);
        GameData.MarkCompleted(levelNumber, elapsed);
        bool newBest = previousBest <= 0f || elapsed < previousBest;
        bool lastLevel = levelNumber >= GameData.LevelCount;

        var panel = Window(lastLevel ? "ALL FIRES OUT!" : "LEVEL COMPLETE!", UIKit.Green, 760f, out var w);

        string best = newBest ? "<color=#FFD23F>NEW BEST!</color>" : "Best: " + GameData.FormatTime(GameData.GetBestTime(levelNumber));
        var body = UIKit.Text(w, "Stats",
            $"Time: {GameData.FormatTime(elapsed)}\n{best}\n<color=#38FF00>Earned: ${earned}</color>",
            46f, UIKit.TextLight);
        Center(body.rectTransform, new Vector2(0f, 100f), new Vector2(760f, 200f));

        if (lastLevel)
        {
            var done = UIKit.Text(w, "Done", "You saved the whole forest!", 32f, UIKit.Yellow);
            Center(done.rectTransform, new Vector2(0f, -20f), new Vector2(760f, 50f));
        }
        else
        {
            AddButton(w, "NEXT LEVEL", UIKit.Green, () => GameData.LoadLevel(levelNumber + 1), -20f);
        }
        AddButton(w, "RESTART", UIKit.Orange, Restart, -130f);
        AddButton(w, "LEVEL SELECT", UIKit.Water, ToLevelSelect, -240f);
        openPanel = panel;
    }

    void Lose()
    {
        state = State.Lost;
        Time.timeScale = 0f;
        UpdateTimerHud();
        Sfx.Lose();

        var panel = Window("TIME'S UP!", UIKit.Red, 640f, out var w);
        var body = UIKit.Text(w, "Message",
            $"The fire got out of control.\n{Fire.Active.Count} fire(s) still burning. Try again!",
            38f, UIKit.TextLight);
        Center(body.rectTransform, new Vector2(0f, 60f), new Vector2(800f, 130f));
        var tip = UIKit.Text(w, "Tip", "Tip: money and upgrades reset every attempt. Spend wisely in the SHOP!", 26f, UIKit.TextDim);
        Center(tip.rectTransform, new Vector2(0f, -30f), new Vector2(800f, 40f));
        tip.fontStyle = FontStyles.Normal;

        AddButton(w, "RETRY", UIKit.Orange, Restart, -110f);
        AddButton(w, "LEVEL SELECT", UIKit.Water, ToLevelSelect, -215f);
        openPanel = panel;
    }

    void Restart()
    {
        Sfx.Click();
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void ToLevelSelect()
    {
        Sfx.Click();
        GameData.LoadMainMenu(true);
    }

    // ---------- Panel helpers ----------

    GameObject Window(string title, Color accent, float height, out RectTransform window)
    {
        var overlay = UIKit.Overlay(canvas.transform, title);
        var box = UIKit.Box(overlay, "Window", UIKit.Panel, accent, 8f);
        window = box.rectTransform;
        window.sizeDelta = new Vector2(900f, height);
        var t = UIKit.Text(window, "Title", title, 76f, accent);
        Center(t.rectTransform, new Vector2(0f, height * 0.5f - 80f), new Vector2(860f, 100f));
        return overlay.gameObject;
    }

    static void AddButton(RectTransform window, string label, Color color, UnityEngine.Events.UnityAction onClick, float y)
    {
        var b = UIKit.Button(window, label, label, color, onClick, 40f);
        Center((RectTransform)b.transform, new Vector2(0f, y), new Vector2(420f, 90f));
    }

    static void Center(RectTransform rt, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }
}
