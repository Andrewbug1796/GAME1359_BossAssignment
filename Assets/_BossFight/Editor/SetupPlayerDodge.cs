using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Wires up the player's dodge roll:
//   1. Player_CTRL: adds a "Dodge" trigger, an rg_dodgeroll01 state (sped up to match PlayerDodge.rollDuration),
//      Any State -> roll on Dodge, and roll -> Movement when it finishes
//   2. Player: adds the PlayerDodge component
// Runs once automatically if either part is missing.
// Run again any time with: Tools > Boss Fight > Setup Player Dodge
[InitializeOnLoad]
public static class SetupPlayerDodge
{
    const string SceneName = "bossArena01";
    const string AutoRanKey = "BossFight_SetupPlayerDodgeAutoRan";
    const string CtrlPath = "Assets/_BossFight/PlayerFiles/Player_CTRL.controller";
    const string ClipPath = "Assets/_BossFight/PlayerFiles/rg_dodgeroll01.anim";
    const string StateName = "rg_dodgeroll01";
    const string ParamName = "Dodge";

    static SetupPlayerDodge()
    {
        EditorApplication.delayCall += TryAutoRun;
    }

    static void TryAutoRun()
    {
        if (SessionState.GetBool(AutoRanKey, false)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().name != SceneName) return;

        SessionState.SetBool(AutoRanKey, true);
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(CtrlPath);
        GameObject player = GameObject.Find("Player");
        bool ctrlDone = ctrl != null && ctrl.parameters.Any(p => p.name == ParamName);
        bool playerDone = player != null && player.GetComponent<PlayerDodge>() != null;
        if (ctrlDone && playerDone) return;
        Run();
    }

    [MenuItem("Tools/Boss Fight/Setup Player Dodge")]
    public static void Run()
    {
        // ---------- 1. Animator ----------
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(CtrlPath);
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
        if (ctrl == null || clip == null)
        {
            Debug.LogError($"[SetupPlayerDodge] Could not load {CtrlPath} or {ClipPath}.");
            return;
        }

        if (!ctrl.parameters.Any(p => p.name == ParamName))
            ctrl.AddParameter(ParamName, AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState movement = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == "Movement");
        if (movement == null) movement = sm.defaultState;

        AnimatorState roll = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == StateName);
        if (roll == null)
        {
            roll = sm.AddState(StateName, new Vector3(300f, 320f, 0f));
        }
        roll.motion = clip;

        // Play the whole clip in the same time PlayerDodge moves the player
        float rollDuration = 0.7f;
        GameObject playerGo = GameObject.Find("Player");
        PlayerDodge existing = playerGo != null ? playerGo.GetComponent<PlayerDodge>() : null;
        if (existing != null && existing.rollDuration > 0.05f) rollDuration = existing.rollDuration;
        roll.speed = clip.length / rollDuration;

        // Any State -> roll on Dodge (replace any old one so re-running stays clean)
        foreach (var t in sm.anyStateTransitions.Where(t => t.destinationState == roll).ToArray())
            sm.RemoveAnyStateTransition(t);
        AnimatorStateTransition toRoll = sm.AddAnyStateTransition(roll);
        toRoll.AddCondition(AnimatorConditionMode.If, 0f, ParamName);
        toRoll.hasExitTime = false;
        toRoll.duration = 0.05f;
        toRoll.canTransitionToSelf = false;

        // roll -> Movement at the end
        foreach (var t in roll.transitions.ToArray()) roll.RemoveTransition(t);
        AnimatorStateTransition back = roll.AddTransition(movement);
        back.hasExitTime = true;
        back.exitTime = 0.85f;
        back.duration = 0.15f;

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        Debug.Log($"[SetupPlayerDodge] Player_CTRL: '{ParamName}' trigger, '{StateName}' state (speed {roll.speed:0.00}, " +
                  $"clip {clip.length:0.00}s -> {rollDuration:0.00}s), Any State -> roll, roll -> {movement.name}.");

        // ---------- 2. Player component ----------
        Scene scene = SceneManager.GetActiveScene();
        bool wasDirty = scene.isDirty;
        if (playerGo == null)
        {
            Debug.LogError("[SetupPlayerDodge] No 'Player' in the scene.");
            return;
        }
        if (existing == null)
        {
            Undo.AddComponent<PlayerDodge>(playerGo);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[SetupPlayerDodge] Added PlayerDodge to 'Player'.");

            if (!wasDirty)
            {
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[SetupPlayerDodge] Scene saved.");
            }
            else
            {
                Debug.Log("[SetupPlayerDodge] Scene had other unsaved changes, so it was not auto-saved. Press Ctrl+S.");
            }
        }
        else
        {
            Debug.Log("[SetupPlayerDodge] 'Player' already has PlayerDodge.");
        }
    }
}
