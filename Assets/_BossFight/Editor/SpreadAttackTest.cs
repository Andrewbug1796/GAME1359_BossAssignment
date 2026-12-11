using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Automated play test for the jump-to-the-middle spread attack.
//   1. Enters Play mode
//   2. Sets the boss's spread timer to 2 seconds (instead of 12) - play mode only, nothing is saved
//   3. Lets the fight run for TestSeconds without player input
//   4. Logs a summary and exits Play mode
// BossAI's own [BossAI] log lines show the jump, landing and each volley.
// Run it with: Tools > Boss Fight > Run Spread Attack Test
[InitializeOnLoad]
public static class SpreadAttackTest
{
    const string PhaseKey = "BossFight_SpreadTestPhase";       // 0 idle, 1 entering play, 2 running
    const string StartKey = "BossFight_SpreadTestStart";
    const string MaxProjKey = "BossFight_SpreadTestMaxProj";
    const float TestSeconds = 14f;
    const float ForcedSpreadDelay = 2f;

    static SpreadAttackTest()
    {
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        // No auto-run: start it from the Tools menu so Play mode never starts on its own.
    }

    [MenuItem("Tools/Boss Fight/Run Spread Attack Test")]
    public static void Run()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[SpreadTest] Already in Play mode. Stop Play mode and run the test again.");
            return;
        }
        Debug.Log("[SpreadTest] Starting: entering Play mode.");
        SessionState.SetInt(PhaseKey, 1);
        SessionState.SetInt(MaxProjKey, 0);
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        int phase = SessionState.GetInt(PhaseKey, 0);
        if (phase == 0) return;

        if (!EditorApplication.isPlaying)
        {
            // Still on the way into Play mode, or the user stopped it
            if (phase == 2 && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.Log("[SpreadTest] Play mode was stopped before the test finished.");
                SessionState.SetInt(PhaseKey, 0);
            }
            return;
        }

        BossAI boss = Object.FindAnyObjectByType<BossAI>();
        if (boss == null) return;

        if (phase == 1)
        {
            FieldInfo timer = typeof(BossAI).GetField("spreadTimer", BindingFlags.NonPublic | BindingFlags.Instance);
            if (timer != null) timer.SetValue(boss, ForcedSpreadDelay);
            SessionState.SetFloat(StartKey, (float)EditorApplication.timeSinceStartup);
            SessionState.SetInt(PhaseKey, 2);
            Debug.Log($"[SpreadTest] In Play mode. Spread attack forced to start in {ForcedSpreadDelay}s; watching for {TestSeconds}s.");
            return;
        }

        // phase == 2: watch
        int alive = Object.FindObjectsByType<BossProjectile>(FindObjectsSortMode.None).Length;
        if (alive > SessionState.GetInt(MaxProjKey, 0)) SessionState.SetInt(MaxProjKey, alive);

        float elapsed = (float)EditorApplication.timeSinceStartup - SessionState.GetFloat(StartKey, 0f);
        if (elapsed < TestSeconds) return;

        PlayerHealth ph = Object.FindAnyObjectByType<PlayerHealth>();
        Debug.Log("[SpreadTest] Finished. " +
                  $"Boss state: {boss.State}. " +
                  $"Most projectiles in the air at once: {SessionState.GetInt(MaxProjKey, 0)}. " +
                  $"Player health: {(ph != null ? ph.CurrentHealth.ToString() : "n/a")}/{(ph != null ? ph.maxHealth.ToString() : "n/a")}.");
        SessionState.SetInt(PhaseKey, 0);
        EditorApplication.isPlaying = false;
    }
}
