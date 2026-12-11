using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Adds the PlayerHealth component to the "Player" object.
// Runs once automatically when bossArena01 is open.
// Run again any time with: Tools > Boss Fight > Add Player Health
[InitializeOnLoad]
public static class AddPlayerHealth
{
    const string SceneName = "bossArena01";
    const string AutoRanKey = "BossFight_AddPlayerHealthAutoRan";

    static AddPlayerHealth()
    {
        EditorApplication.delayCall += TryAutoRun;
    }

    static void TryAutoRun()
    {
        if (SessionState.GetBool(AutoRanKey, false)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().name != SceneName) return;

        SessionState.SetBool(AutoRanKey, true);
        Run();
    }

    [MenuItem("Tools/Boss Fight/Add Player Health")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        bool wasDirty = scene.isDirty;

        GameObject player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.LogError("[AddPlayerHealth] Could not find a GameObject named 'Player' in the scene.");
            return;
        }

        if (player.GetComponent<PlayerHealth>() != null)
        {
            Debug.Log("[AddPlayerHealth] 'Player' already has PlayerHealth. Nothing to do.");
            return;
        }

        Undo.AddComponent<PlayerHealth>(player);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[AddPlayerHealth] Added PlayerHealth to 'Player'.");

        if (!wasDirty)
        {
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[AddPlayerHealth] Scene saved.");
        }
        else
        {
            Debug.Log("[AddPlayerHealth] Scene had other unsaved changes, so it was not auto-saved. Press Ctrl+S.");
        }
    }
}
