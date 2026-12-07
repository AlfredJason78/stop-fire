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

    // highest level you're allowed to play (resets when you close the game)
    public static int levelReached = 1;

    [Header("UI")]
    public TMP_Text messageText;       // the "Put the fires out quickly!" text
    public TMP_Text moneyText;         // the "$100" text next to SHOP
    public SpriteRenderer shopButton;  // the yellow shop square, click it to open the shop

    [Header("Level")]
    public int levelNumber = 1;
    public float timeLimit = 60f;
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

    void Awake()
    {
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
        // Esc goes back to the main menu
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            SceneManager.LoadScene("Main Menu");
        }

        // click the shop square to open the shop
        if (Input.GetMouseButtonDown(0) && !gameOver)
        {
            Vector3 mouse = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            mouse.z = shopButton.transform.position.z;
            if (shopButton.bounds.Contains(mouse))
            {
                shopOpen = !shopOpen;
            }
        }

        if (gameOver)
        {
            if (won && Input.GetKeyDown(KeyCode.Return))
            {
                if (nextLevel == "") SceneManager.LoadScene("Main Menu");
                else SceneManager.LoadScene(nextLevel);
            }
            if (Input.GetKeyDown(KeyCode.R))
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            return;
        }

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
            messageText.text = "Time's up! The fire spread...\nPress R to try again";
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
        if (firesLeft <= 0)
        {
            gameOver = true;
            won = true;
            shopOpen = false;
            audioSource.PlayOneShot(winSound);

            // unlock the next level
            if (levelReached < levelNumber + 1)
            {
                levelReached = levelNumber + 1;
            }

            if (nextLevel == "")
                messageText.text = "You saved the forest!\nPress Enter to go back to the menu";
            else
                messageText.text = "You put out all the fires!\nPress Enter for the next level";
        }
    }

    // ---------- SHOP ----------

    void OnGUI()
    {
        if (!shopOpen) return;

        GUI.skin.box.fontSize = 30;
        GUI.skin.button.fontSize = 24;

        float x = Screen.width / 2 - 250;
        float y = Screen.height / 2 - 230;
        GUI.Box(new Rect(x, y, 500, 460), "SHOP");

        if (GUI.Button(new Rect(x + 50, y + 60, 400, 60), "Longer Hose (" + rangeUpgrade + "/3) - $20"))
        {
            if (Buy(20, rangeUpgrade)) rangeUpgrade++;
        }
        if (GUI.Button(new Rect(x + 50, y + 130, 400, 60), "Wide Spray (" + spreadUpgrade + "/3) - $20"))
        {
            if (Buy(20, spreadUpgrade)) spreadUpgrade++;
        }
        if (GUI.Button(new Rect(x + 50, y + 200, 400, 60), "High Pressure (" + pressureUpgrade + "/3) - $30"))
        {
            if (Buy(30, pressureUpgrade)) pressureUpgrade++;
        }
        if (GUI.Button(new Rect(x + 50, y + 270, 400, 60), "Running Boots (" + bootsUpgrade + "/3) - $15"))
        {
            if (Buy(15, bootsUpgrade)) bootsUpgrade++;
        }
        if (GUI.Button(new Rect(x + 50, y + 370, 400, 60), "Close"))
        {
            shopOpen = false;
        }
    }

    bool Buy(int cost, int currentLevel)
    {
        if (money < cost || currentLevel >= 3) return false;

        money -= cost;
        moneyText.text = "$" + money;
        audioSource.PlayOneShot(buySound);
        return true;
    }
}
