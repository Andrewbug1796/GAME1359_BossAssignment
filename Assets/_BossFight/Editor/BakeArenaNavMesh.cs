using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Adds a NavMesh Surface to the arena and bakes it.
// Runs once automatically when bossArena01 is open and has no NavMesh Surface yet.
// Re-bake any time with: Tools > Boss Fight > Bake Arena NavMesh
[InitializeOnLoad]
public static class BakeArenaNavMesh
{
    const string SceneName = "bossArena01";
    const string AutoRanKey = "BossFight_NavMeshAutoBakeRan";

    static BakeArenaNavMesh()
    {
        EditorApplication.delayCall += TryAutoBake;
    }

    static void TryAutoBake()
    {
        if (SessionState.GetBool(AutoRanKey, false)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().name != SceneName) return;

        SessionState.SetBool(AutoRanKey, true);
        if (Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None).Length > 0) return;

        Bake();
    }

    [MenuItem("Tools/Boss Fight/Bake Arena NavMesh")]
    public static void Bake()
    {
        Scene scene = SceneManager.GetActiveScene();
        bool wasDirty = scene.isDirty;

        GameObject arena = GameObject.Find("arena01");
        if (arena == null)
        {
            Debug.LogError("[BakeArenaNavMesh] Could not find 'arena01' in the scene.");
            return;
        }

        NavMeshSurface surface = arena.GetComponent<NavMeshSurface>();
        if (surface == null) surface = Undo.AddComponent<NavMeshSurface>(arena);

        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = ~0;

        // Hide the characters during the bake so they don't punch holes in the NavMesh
        List<GameObject> hidden = new List<GameObject>();
        foreach (string n in new[] { "Player", "BossEnemy" })
        {
            GameObject go = GameObject.Find(n);
            if (go != null && go.activeSelf) { go.SetActive(false); hidden.Add(go); }
        }

        try
        {
            surface.BuildNavMesh();
        }
        finally
        {
            foreach (GameObject go in hidden) go.SetActive(true);
        }

        if (surface.navMeshData == null)
        {
            Debug.LogError("[BakeArenaNavMesh] Bake produced no NavMesh data.");
            return;
        }

        // Save the NavMesh data as an asset next to the scene (same place Unity's Bake button uses)
        string sceneDir = Path.GetDirectoryName(scene.path).Replace('\\', '/');
        string folder = sceneDir + "/" + scene.name;
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(sceneDir, scene.name);
        string assetPath = folder + "/NavMesh-arena01.asset";

        NavMeshData data = surface.navMeshData;
        if (AssetDatabase.LoadAssetAtPath<NavMeshData>(assetPath) != null) AssetDatabase.DeleteAsset(assetPath);
        AssetDatabase.CreateAsset(data, assetPath);
        AssetDatabase.SaveAssets();

        surface.navMeshData = data;
        surface.RemoveData();
        surface.AddData();
        EditorUtility.SetDirty(surface);
        EditorSceneManager.MarkSceneDirty(scene);

        NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
        Debug.Log($"[BakeArenaNavMesh] Baked NavMesh on 'arena01': {tri.vertices.Length} vertices, {tri.indices.Length / 3} triangles. Saved to {assetPath}");

        // Only auto-save if the scene had no other unsaved changes
        if (!wasDirty)
        {
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[BakeArenaNavMesh] Scene saved.");
        }
        else
        {
            Debug.Log("[BakeArenaNavMesh] Scene had other unsaved changes, so it was not auto-saved. Press Ctrl+S.");
        }
    }
}
