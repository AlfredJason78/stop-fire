using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Put this on the "Game Manager" object in every level.
public class GameManager : MonoBehaviour
{
    public static GameManager instance;
    public static bool gameOver;
    public static bool shopOpen;

    // money and upgrades start over every time you play a level
    public static int money;
    public static int rangeUpgrade;
    public static int spreadUpgrade;
    public static int pressureUpgrade;
    public static int bootsUpgrade;

    // highest level you're allowed to play (goes back to 1 when you stop the game)
    public static int levelReached = 1;

    [Header("UI")]
    public TMP_Text messageText;       // the "Put the fires out quickly!" text
    public TMP_Text moneyText;         // the "$100" text next to SHOP
    public SpriteRenderer shopButton;  // the yellow shop square, click it to open the shop

    [Header("Level")]
    public int levelNumber = 1;
    public float timeLimit = 20f;
    public string nextLevel = "Level 2"; // leave empty on the last level

    [Header("Sounds")]
    public AudioSource audioSource;
    public AudioClip fireOutSound;
    public AudioClip buySound;
    public AudioClip winSound;
    public AudioClip loseSound;

    float timeLeft;
    int firesLeft;
    bool won;
    float timeTaken;

    // GUI styles for the shop and the end screen
    GUIStyle titleStyle;
    GUIStyle textStyle;
    GUIStyle smallStyle;
    GUIStyle buttonStyle;

    // runs once every time the game starts, so only level 1 is unlocked at the beginning
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetUnlockedLevels()
    {
        levelReached = 1;
    }

    void Awake()
    {
        // this level isn't unlocked yet, go back to the menu
        if (levelNumber > levelReached)
        {
            SceneManager.LoadScene("Main Menu");
            enabled = false;
            return;
        }

        instance = this;
        gameOver = false;
        shopOpen = false;

        money = 0;
        rangeUpgrade = 0;
        spreadUpgrade = 0;
        pressureUpgrade = 0;
        bootsUpgrade = 0;
    }

    void Start()
    {
        timeLeft = timeLimit;
        firesLeft = FindObjectsByType<Fire>().Length;
        moneyText.text = "$" + money;
    }

    void Update()
    {
        // Esc closes the shop, or goes back to the level select
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (shopOpen) shopOpen = false;
            else SceneManager.LoadScene("Main Menu");
        }

        // P opens and closes the shop
        if (Input.GetKeyDown(KeyCode.P) && !gameOver)
        {
            shopOpen = !shopOpen;
        }

        // click the shop square to open the shop
        if (Input.GetMouseButtonDown(0) && !gameOver && !shopOpen)
        {
            Vector3 mouse = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            mouse.z = shopButton.transform.position.z;
            if (shopButton.bounds.Contains(mouse))
            {
                shopOpen = true;
            }
        }

        if (gameOver) return;

        // timer stops while the shop is open
        if (!shopOpen)
        {
            timeLeft -= Time.deltaTime;
        }

        if (timeLeft <= 0)
        {
            timeLeft = 0;
            gameOver = true;
            shopOpen = false;
            audioSource.PlayOneShot(loseSound);
            messageText.text = "Time's up!";
            return;
        }

        messageText.text = "Put the fires out quickly!\n" + timeLeft.ToString("F2") + " seconds left";
    }

    public void FirePutOut(int reward)
    {
        money += reward;
        moneyText.text = "$" + money;
        audioSource.PlayOneShot(fireOutSound);

        firesLeft--;
        if (firesLeft <= 0 && !gameOver)
        {
            gameOver = true;
            won = true;
            shopOpen = false;
            timeTaken = timeLimit - timeLeft;
            audioSource.PlayOneShot(winSound);
            messageText.text = "All fires are out!";

            // unlock the next level
            if (levelReached < levelNumber + 1)
            {
                levelReached = levelNumber + 1;
            }
        }
    }

    // ---------- GUI (shop + level complete / time's up windows) ----------

    void OnGUI()
    {
        if (!shopOpen && !gameOver) return;

        if (titleStyle == null) MakeStyles();

        // the GUI is made for a 1920x1080 screen, this scales it to fit any screen
        float scale = Screen.height / 1080f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        float centerX = Screen.width / scale / 2;
        float centerY = 540;

        // darken the game behind the window
        GUI.color = new Color(0, 0, 0, 0.5f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width / scale, 1080), Texture2D.whiteTexture);
        GUI.color = Color.white;

        if (shopOpen) DrawShop(centerX, centerY);
        else DrawEndScreen(centerX, centerY);
    }

    void DrawShop(float centerX, float centerY)
    {
        Rect window = new Rect(centerX - 450, centerY - 340, 900, 680);
        DrawWindow(window, new Color(1f, 0.55f, 0.1f));

        GUI.Label(new Rect(window.x, window.y + 25, 900, 70), "UPGRADE SHOP", titleStyle);
        GUI.Label(new Rect(window.x, window.y + 95, 900, 45), "Money: $" + money, textStyle);

        float y = window.y + 160;
        DrawUpgrade(window.x, y, "Longer Hose", "Water reaches further", ref rangeUpgrade, 20);
        DrawUpgrade(window.x, y + 100, "Wide Spray", "Thicker water, easier to hit", ref spreadUpgrade, 20);
        DrawUpgrade(window.x, y + 200, "High Pressure", "Puts fires out faster", ref pressureUpgrade, 30);
        DrawUpgrade(window.x, y + 300, "Running Boots", "Walk faster", ref bootsUpgrade, 15);

        GUI.backgroundColor = new Color(1f, 0.35f, 0.3f);
        if (GUI.Button(new Rect(centerX - 150, window.yMax - 95, 300, 70), "Close", buttonStyle))
        {
            shopOpen = false;
        }
        GUI.backgroundColor = Color.white;
        GUI.Label(new Rect(window.x, window.yMax - 25, 900, 25), "Press P to open/close the shop", smallStyle);
    }

    void DrawUpgrade(float windowX, float y, string upgradeName, string description, ref int level, int cost)
    {
        // row background
        GUI.color = new Color(1, 1, 1, 0.08f);
        GUI.DrawTexture(new Rect(windowX + 40, y, 820, 85), Texture2D.whiteTexture);
        GUI.color = Color.white;

        textStyle.alignment = TextAnchor.UpperLeft;
        GUI.Label(new Rect(windowX + 60, y + 6, 450, 40), upgradeName, textStyle);
        textStyle.alignment = TextAnchor.MiddleCenter;
        smallStyle.alignment = TextAnchor.UpperLeft;
        GUI.Label(new Rect(windowX + 60, y + 48, 450, 30), description, smallStyle);
        smallStyle.alignment = TextAnchor.MiddleCenter;

        // level boxes: filled = bought
        for (int i = 0; i < 3; i++)
        {
            if (i < level) GUI.color = new Color(0.3f, 0.8f, 1f);
            else GUI.color = new Color(1, 1, 1, 0.2f);
            GUI.DrawTexture(new Rect(windowX + 500 + i * 40, y + 27, 30, 30), Texture2D.whiteTexture);
        }
        GUI.color = Color.white;

        Rect buttonRect = new Rect(windowX + 650, y + 12, 190, 60);
        if (level >= 3)
        {
            GUI.enabled = false;
            GUI.Button(buttonRect, "MAX", buttonStyle);
            GUI.enabled = true;
            return;
        }

        GUI.enabled = money >= cost; // greyed out if you can't afford it
        GUI.backgroundColor = new Color(0.4f, 1f, 0.4f);
        if (GUI.Button(buttonRect, "$" + cost, buttonStyle))
        {
            money -= cost;
            level++;
            moneyText.text = "$" + money;
            audioSource.PlayOneShot(buySound);
        }
        GUI.backgroundColor = Color.white;
        GUI.enabled = true;
    }

    void DrawEndScreen(float centerX, float centerY)
    {
        Rect window = new Rect(centerX - 400, centerY - 280, 800, won ? 560 : 475);
        float buttonY = window.y + 270;

        if (won)
        {
            DrawWindow(window, new Color(0.3f, 0.9f, 0.3f));
            titleStyle.normal.textColor = new Color(0.4f, 1f, 0.4f);
            GUI.Label(new Rect(window.x, window.y + 35, 800, 80), "LEVEL COMPLETE!", titleStyle);
            GUI.Label(new Rect(window.x + 40, window.y + 130, 720, 110),
                "You put out all the fires in\n" + timeTaken.ToString("F2") + " seconds!", textStyle);

            if (nextLevel != "")
            {
                if (GUI.Button(new Rect(centerX - 175, buttonY, 350, 70), "Next Level", buttonStyle))
                    SceneManager.LoadScene(nextLevel);
            }
            else
            {
                GUI.Label(new Rect(window.x, buttonY, 800, 70), "You saved the whole forest!", textStyle);
            }
        }
        else
        {
            DrawWindow(window, new Color(1f, 0.3f, 0.25f));
            titleStyle.normal.textColor = new Color(1f, 0.4f, 0.35f);
            GUI.Label(new Rect(window.x, window.y + 35, 800, 80), "TIME'S UP!", titleStyle);
            GUI.Label(new Rect(window.x + 40, window.y + 130, 720, 110),
                "The fire got out of control.\n" + firesLeft + " fire(s) still burning.", textStyle);
            buttonY = window.y + 270 - 85; // no "Next Level" button, so move the others up
        }

        if (GUI.Button(new Rect(centerX - 175, buttonY + 85, 350, 70), won ? "Restart" : "Try Again", buttonStyle))
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);

        if (GUI.Button(new Rect(centerX - 175, buttonY + 170, 350, 70), "Level Select", buttonStyle))
            SceneManager.LoadScene("Main Menu");

        titleStyle.normal.textColor = new Color(1f, 0.85f, 0.25f);
    }

    // dark box with a colored border
    void DrawWindow(Rect rect, Color borderColor)
    {
        GUI.color = borderColor;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = new Color(0.12f, 0.12f, 0.2f);
        GUI.DrawTexture(new Rect(rect.x + 6, rect.y + 6, rect.width - 12, rect.height - 12), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void MakeStyles()
    {
        titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 60;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.normal.textColor = new Color(1f, 0.85f, 0.25f);

        textStyle = new GUIStyle(GUI.skin.label);
        textStyle.fontSize = 34;
        textStyle.alignment = TextAnchor.MiddleCenter;
        textStyle.wordWrap = true;
        textStyle.normal.textColor = Color.white;

        smallStyle = new GUIStyle(GUI.skin.label);
        smallStyle.fontSize = 22;
        smallStyle.alignment = TextAnchor.MiddleCenter;
        smallStyle.normal.textColor = new Color(0.75f, 0.75f, 0.8f);

        buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = 32;
        buttonStyle.fontStyle = FontStyle.Bold;
    }
}
