using UnityEngine;
using UnityEngine.SceneManagement;

// Adds the menu or level controller to every scene as it loads, so scenes need no manual setup.
public static class GameBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Setup(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Setup(scene);

    static void Setup(Scene scene)
    {
        if (scene.name == GameData.MainMenuScene)
        {
            if (Object.FindAnyObjectByType<MainMenu>() == null)
                Create<MainMenu>(scene, "Main Menu Controller");
        }
        else if (GameData.LevelNumberOf(scene.name) > 0)
        {
            if (Object.FindAnyObjectByType<LevelManager>() == null)
                Create<LevelManager>(scene, "Level Manager");
        }
    }

    static void Create<T>(Scene scene, string name) where T : Component
    {
        var go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<T>();
    }
}
