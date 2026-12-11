using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Sets BossEnemy's Boss Health to FinalHealth (200 = 20 sword hits).
// Runs once automatically, only while the health is still the old test value (50),
// so it never overwrites a value you pick yourself later.
// Run again any time with: Tools > Boss Fight > Set Boss Health 200
[InitializeOnLoad]
public static class SetBossHealth
{
    const string SceneName = "bossArena01";
    const string AutoRanKey = "BossFight_SetBossHealthAutoRan";
    const int OldTestValue = 50;
    const int FinalHealth = 200;

    static SetBossHealth()
    {
        EditorApplication.delayCall += TryAutoRun;
    }

    static void TryAutoRun()
    {
        if (SessionState.GetBool(AutoRanKey, false)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().name != SceneName) return;

        SessionState.SetBool(AutoRanKey, true);
        BossHealthScript bh = Object.FindAnyObjectByType<BossHealthScript>();
        if (bh == null || bh.bossHealth != OldTestValue) return;
        Run();
    }

    [MenuItem("Tools/Boss Fight/Set Boss Health 200")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        bool wasDirty = scene.isDirty;

        BossHealthScript bh = Object.FindAnyObjectByType<BossHealthScript>();
        if (bh == null)
        {
            Debug.LogError("[SetBossHealth] No BossHealthScript found in the scene.");
            return;
        }

        int before = bh.bossHealth;
        Undo.RecordObject(bh, "Set Boss Health");
        bh.bossHealth = FinalHealth;
        EditorUtility.SetDirty(bh);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"[SetBossHealth] Boss Health {before} -> {FinalHealth} ({FinalHealth / Mathf.Max(1, bh.hitDamage)} sword hits).");

        if (!wasDirty)
        {
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[SetBossHealth] Scene saved.");
        }
        else
        {
            Debug.Log("[SetBossHealth] Scene had other unsaved changes, so it was not auto-saved. Press Ctrl+S.");
        }
    }
}
