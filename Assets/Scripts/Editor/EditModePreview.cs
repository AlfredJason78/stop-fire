using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// The HUD, menu and hose are built from code when Play starts, and the old HUD objects are disabled.
// This draws the same UI in the editor's Game view while not playing, so pressing Play doesn't
// suddenly change how the screen looks. The preview objects are hidden from the Hierarchy, never
// saved into the scene, and removed before Play mode starts.
[InitializeOnLoad]
static class EditModePreview
{
    const string Prefix = "[Edit Preview] ";
    static readonly List<GameObject> spawned = new List<GameObject>();
    static HoseRenderer hose;

    static EditModePreview()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        EditorSceneManager.sceneOpened += (scene, mode) => Rebuild();
        EditorSceneManager.sceneClosing += (scene, removing) => Clear();
        EditorSceneManager.activeSceneChangedInEditMode += (from, to) => Rebuild();
        AssemblyReloadEvents.beforeAssemblyReload += Clear;
        EditorApplication.update += KeepHoseAttached;
        EditorApplication.delayCall += Rebuild;
    }

    [MenuItem("Tools/Refresh Game View Preview")]
    static void Rebuild()
    {
        Clear();
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded) return;

        try
        {
            if (scene.name == GameData.MainMenuScene)
            {
                var controller = Spawn("Main Menu");
                Track(controller.AddComponent<MainMenu>().BuildEditorPreview().gameObject);
            }
            else if (GameData.LevelNumberOf(scene.name) > 0)
            {
                var controller = Spawn("Level Manager");
                Track(controller.AddComponent<LevelManager>().BuildEditorPreview(scene).gameObject);
                BuildHose();
            }
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            Clear();
        }

        Canvas.ForceUpdateCanvases();
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }

    static void BuildHose()
    {
        var truck = GameObject.Find("Fire Truck");
        var player = GameObject.Find("Player");
        if (truck == null || player == null) return;

        var go = Spawn("Hose");
        hose = go.AddComponent<HoseRenderer>();
        hose.Init(truck.GetComponent<SpriteRenderer>());
        Track(hose.Coupling.gameObject);
        hose.Bind(player.transform, player.transform.Find("HosePoint"));
        hose.Redraw();
    }

    // Follows the player and truck if they are moved in the Scene view.
    static void KeepHoseAttached()
    {
        if (hose != null && !EditorApplication.isPlayingOrWillChangePlaymode) hose.Redraw();
    }

    static void OnPlayModeChanged(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.ExitingEditMode) Clear();
        else if (change == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Rebuild;
    }

    static GameObject Spawn(string name)
    {
        var go = new GameObject(Prefix + name);
        Track(go);
        return go;
    }

    static void Track(GameObject root)
    {
        if (!root.name.StartsWith(Prefix)) root.name = Prefix + root.name;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            t.gameObject.hideFlags = HideFlags.HideAndDontSave;
        if (!spawned.Contains(root)) spawned.Add(root);
    }

    static void Clear()
    {
        hose = null;
        foreach (var go in spawned)
            if (go != null) Object.DestroyImmediate(go);
        spawned.Clear();

        // Anything left behind by an earlier domain reload.
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go != null && go.transform.parent == null && go.name.StartsWith(Prefix) &&
                (go.hideFlags & HideFlags.DontSave) != 0)
                Object.DestroyImmediate(go);
    }
}
