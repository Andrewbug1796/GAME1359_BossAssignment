using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Sets the "Player" object's tag to "Player" so BossAI can find it.
// Runs once automatically when bossArena01 is open.
// Run again any time with: Tools > Boss Fight > Tag Player
[InitializeOnLoad]
public static class TagPlayer
{
    const string SceneName = "bossArena01";
    const string AutoRanKey = "BossFight_TagPlayerAutoRan";

    static TagPlayer()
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

    [MenuItem("Tools/Boss Fight/Tag Player")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        bool wasDirty = scene.isDirty;

        GameObject player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.LogError("[TagPlayer] Could not find a GameObject named 'Player' in the scene.");
            return;
        }

        if (player.CompareTag("Player"))
        {
            Debug.Log("[TagPlayer] 'Player' is already tagged Player. Nothing to do.");
            return;
        }

        Undo.RecordObject(player, "Tag Player");
        player.tag = "Player";
        EditorUtility.SetDirty(player);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[TagPlayer] Set 'Player' tag to Player.");

        if (!wasDirty)
        {
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[TagPlayer] Scene saved.");
        }
        else
        {
            Debug.Log("[TagPlayer] Scene had other unsaved changes, so it was not auto-saved. Press Ctrl+S.");
        }
    }
}
