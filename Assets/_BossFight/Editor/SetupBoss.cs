using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Sets up BossEnemy:
//   - Rigidbody: Is Kinematic on, gravity off (so physics doesn't fight the NavMeshAgent)
//   - Adds BossAI and fills Player, Arena Center, Projectile Prefab
//   - Creates a FirePoint child in front of the boss's chest
//   - Turns off Apply Root Motion on the boss's Animator
// Runs once automatically when bossArena01 is open and BossEnemy has no BossAI yet.
// Run again any time with: Tools > Boss Fight > Setup Boss
[InitializeOnLoad]
public static class SetupBoss
{
    const string SceneName = "bossArena01";
    const string AutoRanKey = "BossFight_SetupBossAutoRan";
    const string PrefabPath = "Assets/_BossFight/Prefabs/BossProjectile.prefab";

    static SetupBoss()
    {
        EditorApplication.delayCall += TryAutoRun;
    }

    static void TryAutoRun()
    {
        if (SessionState.GetBool(AutoRanKey, false)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().name != SceneName) return;

        SessionState.SetBool(AutoRanKey, true);
        GameObject boss = GameObject.Find("BossEnemy");
        if (boss != null && boss.GetComponent<BossAI>() != null) return;
        Run();
    }

    [MenuItem("Tools/Boss Fight/Setup Boss")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        bool wasDirty = scene.isDirty;

        GameObject boss = GameObject.Find("BossEnemy");
        if (boss == null)
        {
            Debug.LogError("[SetupBoss] Could not find 'BossEnemy' in the scene.");
            return;
        }

        // 1. Rigidbody
        Rigidbody rb = boss.GetComponent<Rigidbody>();
        if (rb != null)
        {
            Undo.RecordObject(rb, "Setup Boss Rigidbody");
            rb.isKinematic = true;
            rb.useGravity = false;
            EditorUtility.SetDirty(rb);
        }

        // 2. BossAI + references
        BossAI ai = boss.GetComponent<BossAI>();
        if (ai == null) ai = Undo.AddComponent<BossAI>(boss);
        Undo.RecordObject(ai, "Setup BossAI");

        GameObject player = GameObject.Find("Player");
        GameObject center = GameObject.Find("ArenaCenter");
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

        if (player != null) ai.player = player.transform;
        else Debug.LogWarning("[SetupBoss] 'Player' not found; BossAI will look for the Player tag at runtime.");

        if (center != null) ai.arenaCenter = center.transform;
        else Debug.LogWarning("[SetupBoss] 'ArenaCenter' not found; the boss will jump to (0,0,0).");

        if (prefab != null) ai.projectilePrefab = prefab;
        else Debug.LogWarning($"[SetupBoss] Projectile prefab not found at {PrefabPath}.");

        // 3. FirePoint: in front of the chest
        Transform fire = boss.transform.Find("FirePoint");
        if (fire == null)
        {
            GameObject fp = new GameObject("FirePoint");
            Undo.RegisterCreatedObjectUndo(fp, "Create FirePoint");
            fp.transform.position = boss.transform.position + boss.transform.forward * 0.8f + Vector3.up * 1.2f;
            fp.transform.rotation = boss.transform.rotation;
            fp.transform.SetParent(boss.transform, true);
            fire = fp.transform;
        }
        ai.firePoint = fire;
        EditorUtility.SetDirty(ai);

        // 4. Animator root motion off
        Animator anim = boss.GetComponentInChildren<Animator>();
        if (anim != null)
        {
            Undo.RecordObject(anim, "Disable Root Motion");
            anim.applyRootMotion = false;
            if (PrefabUtility.IsPartOfPrefabInstance(anim))
                PrefabUtility.RecordPrefabInstancePropertyModifications(anim);
            EditorUtility.SetDirty(anim);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[SetupBoss] BossEnemy set up: " +
                  $"Rigidbody kinematic={(rb != null && rb.isKinematic)}, " +
                  $"player={(ai.player != null ? ai.player.name : "none")}, " +
                  $"arenaCenter={(ai.arenaCenter != null ? ai.arenaCenter.name : "none")}, " +
                  $"projectile={(ai.projectilePrefab != null ? ai.projectilePrefab.name : "none")}, " +
                  $"firePoint={fire.position}, " +
                  $"rootMotion={(anim != null ? anim.applyRootMotion.ToString() : "no animator")}.");

        if (!wasDirty)
        {
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[SetupBoss] Scene saved.");
        }
        else
        {
            Debug.Log("[SetupBoss] Scene had other unsaved changes, so it was not auto-saved. Press Ctrl+S.");
        }
    }
}
