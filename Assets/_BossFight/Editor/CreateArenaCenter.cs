using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Creates an empty "ArenaCenter" object in the middle of the arena floor.
// The middle is the center of the arena01 model's bounds, dropped onto the baked NavMesh.
// Runs once automatically when bossArena01 is open.
// Run again any time with: Tools > Boss Fight > Create Arena Center
[InitializeOnLoad]
public static class CreateArenaCenter
{
    const string SceneName = "bossArena01";
    const string AutoRanKey = "BossFight_CreateArenaCenterAutoRan";

    static CreateArenaCenter()
    {
        EditorApplication.delayCall += TryAutoRun;
    }

    static void TryAutoRun()
    {
        if (SessionState.GetBool(AutoRanKey, false)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().name != SceneName) return;

        SessionState.SetBool(AutoRanKey, true);
        if (GameObject.Find("ArenaCenter") != null) return;   // already made; don't move it
        Run();
    }

    [MenuItem("Tools/Boss Fight/Create Arena Center")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        bool wasDirty = scene.isDirty;

        GameObject arena = GameObject.Find("arena01");
        if (arena == null)
        {
            Debug.LogError("[CreateArenaCenter] Could not find 'arena01' in the scene.");
            return;
        }

        // Combined bounds of the arena model
        Renderer[] renderers = arena.GetComponentsInChildren<Renderer>();
        Bounds b;
        if (renderers.Length > 0)
        {
            b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        }
        else
        {
            b = new Bounds(arena.transform.position, Vector3.zero);
        }

        // Drop the center point onto the floor (baked NavMesh first, then a raycast as a fallback)
        Vector3 center = new Vector3(b.center.x, b.min.y, b.center.z);
        if (NavMesh.SamplePosition(center, out NavMeshHit navHit, 20f, NavMesh.AllAreas))
            center = navHit.position;
        else if (Physics.Raycast(new Vector3(b.center.x, b.max.y + 1f, b.center.z), Vector3.down, out RaycastHit rayHit, b.size.y + 5f))
            center = rayHit.point;

        GameObject go = GameObject.Find("ArenaCenter");
        if (go == null)
        {
            go = new GameObject("ArenaCenter");
            Undo.RegisterCreatedObjectUndo(go, "Create ArenaCenter");
        }
        else
        {
            Undo.RecordObject(go.transform, "Move ArenaCenter");
        }
        go.transform.position = center;

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"[CreateArenaCenter] ArenaCenter placed at {center} (arena bounds center {b.center}, size {b.size}).");

        if (!wasDirty)
        {
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[CreateArenaCenter] Scene saved.");
        }
        else
        {
            Debug.Log("[CreateArenaCenter] Scene had other unsaved changes, so it was not auto-saved. Press Ctrl+S.");
        }
    }
}
