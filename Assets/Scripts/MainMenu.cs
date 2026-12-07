using UnityEngine;
using UnityEngine.SceneManagement;

// Put this on the "Main Menu" object in the Main Menu scene. This is also the level select.
public class MainMenu : MonoBehaviour
{
    GUIStyle titleStyle;
    GUIStyle smallStyle;
    GUIStyle buttonStyle;

    void OnGUI()
    {
        if (titleStyle == null) MakeStyles();

        // the GUI is made for a 1920x1080 screen, this scales it to fit any screen
        float scale = Screen.height / 1080f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        float centerX = Screen.width / scale / 2;

        GUI.Label(new Rect(centerX - 600, 150, 1200, 120), "STOP THE FIRE!", titleStyle);

        for (int i = 1; i <= 3; i++)
        {
            bool unlocked = i <= GameManager.levelReached;
            string buttonText = "Level " + i;
            if (!unlocked) buttonText = "Level " + i + "  (locked)";

            GUI.enabled = unlocked; // locked levels can't be clicked
            if (GUI.Button(new Rect(centerX - 225, 300 + i * 100, 450, 80), buttonText, buttonStyle))
            {
                SceneManager.LoadScene("Level " + i);
            }
            GUI.enabled = true;
        }

        GUI.backgroundColor = new Color(1f, 0.35f, 0.3f);
        if (GUI.Button(new Rect(centerX - 225, 740, 450, 80), "Quit", buttonStyle))
        {
            Application.Quit(); // only works in the built game
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false; // stops play mode in the editor
#endif
        }
        GUI.backgroundColor = Color.white;

        GUI.Label(new Rect(centerX - 600, 860, 1200, 40), "Beat a level to unlock the next one", smallStyle);
        GUI.Label(new Rect(centerX - 600, 900, 1200, 40),
            "Arrows: move/aim    Space: spray    P: shop    Esc: back to menu", smallStyle);
    }

    void MakeStyles()
    {
        titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 90;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.normal.textColor = new Color(1f, 0.5f, 0.1f);

        smallStyle = new GUIStyle(GUI.skin.label);
        smallStyle.fontSize = 28;
        smallStyle.alignment = TextAnchor.MiddleCenter;
        smallStyle.normal.textColor = new Color(0.1f, 0.1f, 0.2f);

        buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = 36;
        buttonStyle.fontStyle = FontStyle.Bold;
    }
}
