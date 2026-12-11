using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Rotates and positions the boss's Axe so it is held in the right fist:
//   - handle runs across the palm (ring knuckle -> index knuckle), head on the index/thumb side
//   - blade edge faces the way the knuckles point (the swing direction)
//   - grip point (near the end of the handle) sits at the knuckles
// It reads the Axe mesh to find which end is the head and which side is the edge,
// and the boss's finger bones to find which way the hand faces.
// Runs once automatically while the Axe still has its untouched (identity) rotation.
// Run again any time with: Tools > Boss Fight > Align Boss Axe
[InitializeOnLoad]
public static class AlignBossAxe
{
    const string SceneName = "bossArena01";
    const string AutoRanKey = "BossFight_AlignBossAxeAutoRan";
    const float GripFromHandleEnd = 0.15f;   // grip this fraction of the axe length up from the handle end

    static AlignBossAxe()
    {
        EditorApplication.delayCall += TryAutoRun;
    }

    static void TryAutoRun()
    {
        if (SessionState.GetBool(AutoRanKey, false)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().name != SceneName) return;

        SessionState.SetBool(AutoRanKey, true);
        Transform hand = FindBone("mixamorig:RightHand");
        Transform axe = hand != null ? hand.Find("Axe") : null;
        if (axe == null) return;
        if (axe.localRotation != Quaternion.identity) return;   // already aligned or hand-tuned
        Run();
    }

    static Transform FindBone(string name)
    {
        GameObject boss = GameObject.Find("BossEnemy");
        if (boss == null) return null;
        foreach (Transform t in boss.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    [MenuItem("Tools/Boss Fight/Align Boss Axe")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        bool wasDirty = scene.isDirty;

        Transform hand   = FindBone("mixamorig:RightHand");
        Transform index  = FindBone("mixamorig:RightHandIndex1");
        Transform middle = FindBone("mixamorig:RightHandMiddle1");
        Transform ring   = FindBone("mixamorig:RightHandRing1");
        if (hand == null || index == null || middle == null || ring == null)
        {
            Debug.LogError("[AlignBossAxe] Missing hand/finger bones under BossEnemy.");
            return;
        }
        Transform axe = hand.Find("Axe");
        if (axe == null)
        {
            Debug.LogError("[AlignBossAxe] No 'Axe' under mixamorig:RightHand. Run Tools > Boss Fight > Attach Boss Axe first.");
            return;
        }

        // ---- 1. Axe mesh points, in the Axe root's local space ----
        List<Vector3> pts = new List<Vector3>();
        foreach (MeshFilter mf in axe.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            foreach (Vector3 v in mf.sharedMesh.vertices)
                pts.Add(axe.InverseTransformPoint(mf.transform.TransformPoint(v)));
        }
        if (pts.Count == 0)
        {
            Debug.LogError("[AlignBossAxe] Axe has no mesh vertices.");
            return;
        }

        Vector3 min = pts[0], max = pts[0];
        foreach (Vector3 p in pts) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
        Vector3 size = max - min;

        // Long axis = handle direction, wide axis = blade direction, thin axis = blade thickness
        int[] order = { 0, 1, 2 };
        System.Array.Sort(order, (a, b) => size[b].CompareTo(size[a]));
        int longA = order[0], wideA = order[1], thinA = order[2];
        float len = size[longA];

        // Which end of the long axis is the head? The end that is wider along the blade axis.
        float lowCut = min[longA] + len * 0.25f, highCut = max[longA] - len * 0.25f;
        float lowMinW = float.MaxValue, lowMaxW = float.MinValue, highMinW = float.MaxValue, highMaxW = float.MinValue;
        foreach (Vector3 p in pts)
        {
            if (p[longA] <= lowCut)  { lowMinW = Mathf.Min(lowMinW, p[wideA]);  lowMaxW = Mathf.Max(lowMaxW, p[wideA]); }
            if (p[longA] >= highCut) { highMinW = Mathf.Min(highMinW, p[wideA]); highMaxW = Mathf.Max(highMaxW, p[wideA]); }
        }
        bool headAtHigh = (highMaxW - highMinW) >= (lowMaxW - lowMinW);
        float headSign = headAtHigh ? 1f : -1f;

        // Handle centre line = average blade-axis / thin-axis position of the handle end
        float handleStart = headAtHigh ? min[longA] : max[longA];
        float handleW = 0f, handleT = 0f; int handleN = 0;
        foreach (Vector3 p in pts)
        {
            bool inHandleEnd = headAtHigh ? p[longA] <= lowCut : p[longA] >= highCut;
            if (!inHandleEnd) continue;
            handleW += p[wideA]; handleT += p[thinA]; handleN++;
        }
        if (handleN > 0) { handleW /= handleN; handleT /= handleN; }
        else { handleW = (min[wideA] + max[wideA]) * 0.5f; handleT = (min[thinA] + max[thinA]) * 0.5f; }

        // Which side is the cutting edge? The side the blade sticks out furthest from the handle.
        float headMinW = headAtHigh ? highMinW : lowMinW;
        float headMaxW = headAtHigh ? highMaxW : lowMaxW;
        float edgeSign = (headMaxW - handleW) >= (handleW - headMinW) ? 1f : -1f;

        Vector3 headDirLocal = Vector3.zero; headDirLocal[longA] = headSign;
        Vector3 edgeDirLocal = Vector3.zero; edgeDirLocal[wideA] = edgeSign;

        Vector3 gripLocal = Vector3.zero;
        gripLocal[longA] = handleStart + headSign * len * GripFromHandleEnd;
        gripLocal[wideA] = handleW;
        gripLocal[thinA] = handleT;

        // ---- 2. Hand frame from the finger bones (world space) ----
        Vector3 handleDirWorld = (index.position - ring.position).normalized;   // across the palm, toward the thumb side
        Vector3 fingerDir = (middle.position - hand.position);                  // wrist -> knuckles = swing direction
        Vector3 edgeDirWorld = Vector3.ProjectOnPlane(fingerDir, handleDirWorld).normalized;
        if (edgeDirWorld == Vector3.zero || handleDirWorld == Vector3.zero)
        {
            Debug.LogError("[AlignBossAxe] Could not work out the hand direction from the finger bones.");
            return;
        }

        // ---- 3. Rotate so headDirLocal -> handleDirWorld and edgeDirLocal -> edgeDirWorld ----
        Quaternion localFrame = Quaternion.LookRotation(headDirLocal, edgeDirLocal);
        Quaternion worldFrame = Quaternion.LookRotation(handleDirWorld, edgeDirWorld);

        Undo.RecordObject(axe, "Align Boss Axe");
        axe.rotation = worldFrame * Quaternion.Inverse(localFrame);

        // ---- 4. Put the grip point at the knuckles ----
        Vector3 palm = Vector3.Lerp(hand.position, middle.position, 0.85f);
        axe.position += palm - axe.TransformPoint(gripLocal);

        if (PrefabUtility.IsPartOfPrefabInstance(axe))
            PrefabUtility.RecordPrefabInstancePropertyModifications(axe);
        EditorUtility.SetDirty(axe);
        EditorSceneManager.MarkSceneDirty(scene);

        string[] axisName = { "X", "Y", "Z" };
        Debug.Log("[AlignBossAxe] Axe aligned. " +
                  $"Mesh: long axis {(headSign > 0 ? "+" : "-")}{axisName[longA]} toward head, " +
                  $"edge toward {(edgeSign > 0 ? "+" : "-")}{axisName[wideA]}. " +
                  $"Local position {axe.localPosition.ToString("F3")}, local rotation {axe.localEulerAngles.ToString("F1")}.");

        if (!wasDirty)
        {
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[AlignBossAxe] Scene saved.");
        }
        else
        {
            Debug.Log("[AlignBossAxe] Scene had other unsaved changes, so it was not auto-saved. Press Ctrl+S.");
        }
    }
}
