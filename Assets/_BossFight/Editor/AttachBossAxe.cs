using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Puts Assets/Axe.fbx into the boss's right hand (mixamorig:RightHand),
// scales it to about TargetLength world units, and strips any colliders on it
// (boss damage is handled by BossAI, so the axe is visual only).
// Runs once automatically if the boss doesn't have an "Axe" yet.
// Run again any time with: Tools > Boss Fight > Attach Boss Axe
[InitializeOnLoad]
public static class AttachBossAxe
{
    const string SceneName = "bossArena01";
    const string AutoRanKey = "BossFight_AttachBossAxeAutoRan";
    const string AxePath = "Assets/Axe.fbx";
    const string HandBone = "mixamorig:RightHand";
    const float TargetLength = 1.0f;   // longest side of the axe, in world units (boss is ~1.6 tall)

    static AttachBossAxe()
    {
        EditorApplication.delayCall += TryAutoRun;
    }

    static void TryAutoRun()
    {
        if (SessionState.GetBool(AutoRanKey, false)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().name != SceneName) return;

        SessionState.SetBool(AutoRanKey, true);
        Transform hand = FindHand();
        if (hand != null && hand.Find("Axe") != null) return;
        Run();
    }

    static Transform FindHand()
    {
        GameObject boss = GameObject.Find("BossEnemy");
        if (boss == null) return null;
        foreach (Transform t in boss.GetComponentsInChildren<Transform>(true))
            if (t.name == HandBone) return t;
        return null;
    }

    [MenuItem("Tools/Boss Fight/Attach Boss Axe")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        bool wasDirty = scene.isDirty;

        GameObject axeAsset = AssetDatabase.LoadAssetAtPath<GameObject>(AxePath);
        if (axeAsset == null)
        {
            Debug.LogError($"[AttachBossAxe] Could not load {AxePath}.");
            return;
        }

        Transform hand = FindHand();
        if (hand == null)
        {
            Debug.LogError($"[AttachBossAxe] Could not find '{HandBone}' under BossEnemy.");
            return;
        }

        // Replace an existing one so re-running gives a clean result
        Transform old = hand.Find("Axe");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        GameObject axe = (GameObject)PrefabUtility.InstantiatePrefab(axeAsset, scene);
        Undo.RegisterCreatedObjectUndo(axe, "Attach Boss Axe");
        axe.name = "Axe";
        axe.transform.SetParent(hand, false);
        axe.transform.localPosition = Vector3.zero;
        axe.transform.localRotation = Quaternion.identity;
        axe.transform.localScale = Vector3.one;

        // Measure in world space, then scale so the longest side is TargetLength
        Bounds b = WorldBounds(axe);
        float longest = Mathf.Max(b.size.x, b.size.y, b.size.z);
        if (longest > 0.0001f)
        {
            float k = TargetLength / longest;
            axe.transform.localScale = Vector3.one * k;
        }

        // Visual only: no colliders, no shadows from tiny pieces fighting the boss
        int removed = 0;
        foreach (Collider c in axe.GetComponentsInChildren<Collider>(true))
        {
            Undo.DestroyObjectImmediate(c);
            removed++;
        }

        int skinned = axe.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length;
        int meshes = axe.GetComponentsInChildren<MeshRenderer>(true).Length;

        EditorSceneManager.MarkSceneDirty(scene);
        Bounds after = WorldBounds(axe);
        Debug.Log($"[AttachBossAxe] Axe attached to {HandBone}. Original size {b.size}, " +
                  $"scale now {axe.transform.localScale.x:0.####}, final size {after.size}. " +
                  $"MeshRenderers={meshes}, SkinnedMeshRenderers={skinned}, colliders removed={removed}.");

        if (!wasDirty)
        {
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[AttachBossAxe] Scene saved.");
        }
        else
        {
            Debug.Log("[AttachBossAxe] Scene had other unsaved changes, so it was not auto-saved. Press Ctrl+S.");
        }
    }

    static Bounds WorldBounds(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }
}
