using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Builds the boss projectile prefab:
//   Sphere (scale 0.4) + trigger SphereCollider + kinematic Rigidbody + BossProjectile + glowing material
// Saved to Assets/_BossFight/Prefabs/BossProjectile.prefab
// Runs once automatically if the prefab doesn't exist yet.
// Rebuild any time with: Tools > Boss Fight > Create Projectile Prefab
[InitializeOnLoad]
public static class CreateProjectilePrefab
{
    const string AutoRanKey = "BossFight_CreateProjectilePrefabAutoRan";
    const string Folder = "Assets/_BossFight/Prefabs";
    const string PrefabPath = Folder + "/BossProjectile.prefab";
    const string MatPath = Folder + "/MAT_BossProjectile.mat";

    static CreateProjectilePrefab()
    {
        EditorApplication.delayCall += TryAutoRun;
    }

    static void TryAutoRun()
    {
        if (SessionState.GetBool(AutoRanKey, false)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        SessionState.SetBool(AutoRanKey, true);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null) return;
        Run();
    }

    [MenuItem("Tools/Boss Fight/Create Projectile Prefab")]
    public static void Run()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/_BossFight", "Prefabs");

        Material mat = GetOrCreateMaterial();

        Scene scene = SceneManager.GetActiveScene();
        bool wasDirty = scene.isDirty;

        // Build a temporary object, save it as a prefab, then remove it from the scene
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "BossProjectile";
        go.transform.localScale = Vector3.one * 0.4f;

        SphereCollider col = go.GetComponent<SphereCollider>();
        col.isTrigger = true;

        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        go.AddComponent<BossProjectile>();

        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath, out bool success);
        Object.DestroyImmediate(go);

        // Creating the temporary sphere marks the scene dirty; put it back the way it was
        if (!wasDirty) EditorSceneManager.SaveScene(scene);

        if (success && prefab != null)
            Debug.Log($"[CreateProjectilePrefab] Saved {PrefabPath} with material {MatPath}.");
        else
            Debug.LogError("[CreateProjectilePrefab] Failed to save the projectile prefab.");
    }

    static Material GetOrCreateMaterial()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat != null) return mat;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Color orange = new Color(1f, 0.35f, 0.05f);
        mat = new Material(shader);
        mat.name = "MAT_BossProjectile";
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", orange);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", orange);

        // Make it glow so it's easy to see and dodge
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", orange * 3f);

        AssetDatabase.CreateAsset(mat, MatPath);
        AssetDatabase.SaveAssets();
        return mat;
    }
}
