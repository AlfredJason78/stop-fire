using UnityEngine;
using UnityEngine.SceneManagement;

// Put this on the "Main Menu" object in the Main Menu scene.
public class MainMenu : MonoBehaviour
{
    void OnGUI()
    {
        GUI.skin.label.fontSize = 60;
        GUI.skin.label.alignment = TextAnchor.MiddleCenter;
        GUI.skin.button.fontSize = 30;

        float x = Screen.width / 2 - 200;
        float y = Screen.height / 2 - 220;

        GUI.Label(new Rect(Screen.width / 2 - 400, y, 800, 100), "STOP THE FIRE!");

        for (int i = 1; i <= 3; i++)
        {
            string buttonText = "Level " + i;
            if (i > GameManager.levelReached) buttonText = "Level " + i + " (locked)";

            if (GUI.Button(new Rect(x, y + 50 + i * 80, 400, 65), buttonText) && i <= GameManager.levelReached)
            {
                SceneManager.LoadScene("Level " + i);
            }
        }

        if (GUI.Button(new Rect(x, y + 380, 400, 65), "Quit"))
        {
            Application.Quit();
        }

        GUI.skin.label.fontSize = 24;
        GUI.Label(new Rect(Screen.width / 2 - 400, y + 460, 800, 50),
            "Arrows: move/aim    Space: spray    Click SHOP for upgrades");
    }
}
