using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Boss brain. Drives the NavMeshAgent and the Boss_CTRL animator parameters:
//   Speed (float), Chasing (bool), Melee / WindUp / Charge / Summon / Dead (triggers)
// Chasing = true means "free to walk around". Every attack sets it to false first,
// because the Any State transitions in Boss_CTRL only fire when Chasing is false.
[RequireComponent(typeof(NavMeshAgent))]
public class BossAI : MonoBehaviour
{
    public enum BossState { Chase, Melee, Charge, Jump, Spread, Dead }

    [Header("References")]
    public Transform player;              // leave empty to find the object tagged "Player"
    public Transform arenaCenter;         // empty GameObject in the middle of the arena
    public Transform firePoint;           // where projectiles spawn (optional)
    public GameObject projectilePrefab;

    [Header("Chase")]
    public float chaseSpeed = 3.5f;
    public float turnSpeed = 8f;

    [Header("Melee (when close)")]
    public float meleeRange = 2f;
    public int meleeDamage = 15;
    public float meleeHitDelay = 0.5f;    // seconds into the swing when the hit lands
    public float meleeDuration = 1.3f;    // total time the swing locks the boss
    public float meleeCooldown = 1f;

    [Header("Charge (when within distance)")]
    public float chargeRange = 10f;       // charge if the player is closer than this...
    public float chargeMinRange = 4f;     // ...but farther than this
    public float windUpTime = 0.8f;
    public float chargeSpeed = 14f;
    public float chargeDuration = 0.8f;
    public float chargeHitRadius = 1.5f;
    public int chargeDamage = 20;
    public float chargeCooldown = 5f;

    [Header("Jump To Middle + Spread Shot (at intervals)")]
    public float spreadInterval = 12f;
    public float jumpDuration = 1f;
    public float jumpHeight = 5f;
    public float castDelay = 0.6f;        // seconds into spellCast before the first volley
    public int volleys = 3;
    public float timeBetweenVolleys = 0.5f;
    public int projectilesPerVolley = 7;
    public float spreadAngle = 60f;
    public float castRecover = 0.8f;

    [Header("Debug")]
    public bool logActions = true;        // prints each attack to the Console
    [SerializeField] private BossState state = BossState.Chase;
    [SerializeField] private float meleeTimer;
    [SerializeField] private float chargeTimer;
    [SerializeField] private float spreadTimer;

    NavMeshAgent agent;
    Animator anim;
    PlayerHealth playerHealth;

    static readonly int SpeedHash   = Animator.StringToHash("Speed");
    static readonly int ChasingHash = Animator.StringToHash("Chasing");
    static readonly int MeleeHash   = Animator.StringToHash("Melee");
    static readonly int WindUpHash  = Animator.StringToHash("WindUp");
    static readonly int ChargeHash  = Animator.StringToHash("Charge");
    static readonly int SummonHash  = Animator.StringToHash("Summon");

    public BossState State => state;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponentInChildren<Animator>();

        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
        }
        if (player != null) playerHealth = player.GetComponentInParent<PlayerHealth>();

        agent.speed = chaseSpeed;
        agent.stoppingDistance = meleeRange * 0.8f;
        spreadTimer = spreadInterval;
    }

    private void Start()
    {
        anim.SetBool(ChasingHash, true);
    }

    private void Update()
    {
        if (state == BossState.Dead || player == null) return;

        float dt = Time.deltaTime;
        meleeTimer -= dt;
        chargeTimer -= dt;
        spreadTimer -= dt;

        if (state != BossState.Chase) return;   // an attack coroutine is in control

        if (playerHealth != null && playerHealth.IsDead)
        {
            StopAgent();
            anim.SetFloat(SpeedHash, 0f, 0.1f, dt);
            return;
        }

        float dist = FlatDistance(player.position);

        // 1. At intervals: jump to the middle and shoot a spread
        if (spreadTimer <= 0f)
        {
            state = BossState.Jump;
            StartCoroutine(JumpAndSpread());
            return;
        }

        // 2. Close: melee attack
        if (dist <= meleeRange)
        {
            if (meleeTimer <= 0f)
            {
                state = BossState.Melee;
                StartCoroutine(MeleeAttack());
            }
            else
            {
                StopAgent();
                FacePlayer();
                anim.SetFloat(SpeedHash, 0f, 0.1f, dt);
            }
            return;
        }

        // 3. Within distance: charge with a melee attack
        if (dist <= chargeRange && dist >= chargeMinRange && chargeTimer <= 0f)
        {
            state = BossState.Charge;
            StartCoroutine(ChargeAttack());
            return;
        }

        // 4. Otherwise walk toward the player
        agent.isStopped = false;
        agent.SetDestination(player.position);
        anim.SetFloat(SpeedHash, agent.velocity.magnitude / agent.speed, 0.1f, dt);
    }

    // ---------------- Attacks ----------------

    IEnumerator MeleeAttack()
    {
        BeginAction();
        Log("Melee swing");
        anim.SetTrigger(MeleeHash);

        float t = 0f;
        while (t < meleeHitDelay)
        {
            FacePlayer();
            t += Time.deltaTime;
            yield return null;
        }

        if (PlayerInMeleeReach()) DamagePlayer(meleeDamage);

        yield return new WaitForSeconds(Mathf.Max(0f, meleeDuration - meleeHitDelay));

        meleeTimer = meleeCooldown;
        EndAction();
    }

    IEnumerator ChargeAttack()
    {
        BeginAction();
        Log($"Charge wind-up (player {FlatDistance(player.position):0.0} units away)");
        anim.SetTrigger(WindUpHash);

        // Wind up: keep tracking the player
        float t = 0f;
        while (t < windUpTime)
        {
            FacePlayer();
            t += Time.deltaTime;
            yield return null;
        }

        // Lock the direction and rush forward
        Vector3 dir = FlatDirectionToPlayer();
        if (dir != Vector3.zero) transform.rotation = Quaternion.LookRotation(dir);
        anim.SetTrigger(ChargeHash);

        t = 0f;
        while (t < chargeDuration)
        {
            agent.Move(dir * chargeSpeed * Time.deltaTime);   // Move() keeps the boss on the NavMesh

            if (FlatDistance(player.position) <= chargeHitRadius)
            {
                DamagePlayer(chargeDamage);
                break;
            }
            t += Time.deltaTime;
            yield return null;
        }

        yield return new WaitForSeconds(0.4f);   // short recovery so the player can punish
        chargeTimer = chargeCooldown;
        EndAction();
    }

    IEnumerator JumpAndSpread()
    {
        BeginAction();

        // --- Jump in an arc to the arena center ---
        Vector3 start = transform.position;
        Vector3 end = arenaCenter != null ? arenaCenter.position : Vector3.zero;
        if (NavMesh.SamplePosition(end, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            end = hit.position;

        Log($"Jumping to the middle: {start} -> {end}");
        agent.enabled = false;   // the agent would snap us back to the ground mid-air
        float t = 0f;
        while (t < jumpDuration)
        {
            float k = t / jumpDuration;
            Vector3 p = Vector3.Lerp(start, end, k);
            p.y += jumpHeight * 4f * k * (1f - k);   // parabola: 0 at start/end, jumpHeight at the top
            transform.position = p;
            FacePlayer();
            t += Time.deltaTime;
            yield return null;
        }
        transform.position = end;
        agent.enabled = true;
        agent.Warp(end);
        StopAgent();
        Log($"Landed at {transform.position}, casting spread");

        // --- Cast and fire the spread ---
        state = BossState.Spread;
        anim.SetTrigger(SummonHash);

        t = 0f;
        while (t < castDelay)
        {
            FacePlayer();
            t += Time.deltaTime;
            yield return null;
        }

        for (int v = 0; v < volleys; v++)
        {
            FireSpread();
            t = 0f;
            while (t < timeBetweenVolleys)
            {
                FacePlayer();
                t += Time.deltaTime;
                yield return null;
            }
        }

        yield return new WaitForSeconds(castRecover);
        spreadTimer = spreadInterval;
        EndAction();
    }

    void FireSpread()
    {
        if (projectilePrefab == null)
        {
            Debug.LogWarning("BossAI: no projectile prefab assigned.");
            return;
        }

        Vector3 origin = firePoint != null ? firePoint.position : transform.position + Vector3.up * 1.2f;
        Vector3 aim = player.position - origin;
        aim.y = 0f;
        if (aim == Vector3.zero) aim = transform.forward;
        aim.Normalize();

        int count = Mathf.Max(1, projectilesPerVolley);
        for (int i = 0; i < count; i++)
        {
            float angle = count == 1 ? 0f : -spreadAngle * 0.5f + spreadAngle * i / (count - 1);
            Vector3 dir = Quaternion.AngleAxis(angle, Vector3.up) * aim;
            Instantiate(projectilePrefab, origin, Quaternion.LookRotation(dir));
        }
        Log($"Fired a spread of {count} projectiles across {spreadAngle} degrees");
    }

    void Log(string msg)
    {
        if (logActions) Debug.Log($"[BossAI] {msg}");
    }

    // ---------------- Death (called by BossHealthScript) ----------------

    public void Die()
    {
        if (state == BossState.Dead) return;
        state = BossState.Dead;
        StopAllCoroutines();
        Log("Died");

        // If it died mid-jump, drop it back to the ground
        if (!agent.enabled)
        {
            agent.enabled = true;
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 10f, NavMesh.AllAreas))
                agent.Warp(hit.position);
        }
        StopAgent();
        agent.enabled = false;

        anim.ResetTrigger(MeleeHash);
        anim.ResetTrigger(WindUpHash);
        anim.ResetTrigger(ChargeHash);
        anim.ResetTrigger(SummonHash);
        anim.SetBool(ChasingHash, false);
        anim.SetFloat(SpeedHash, 0f);
        // BossHealthScript sets the "Dead" trigger, which plays deathBase.
    }

    // ---------------- Helpers ----------------

    void BeginAction()
    {
        StopAgent();
        anim.SetFloat(SpeedHash, 0f);
        anim.SetBool(ChasingHash, false);
    }

    void EndAction()
    {
        anim.SetBool(ChasingHash, true);   // also lets weaponSwing01B go back to the Blend Tree
        state = BossState.Chase;
    }

    void StopAgent()
    {
        if (agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }
    }

    void FacePlayer()
    {
        Vector3 dir = FlatDirectionToPlayer();
        if (dir == Vector3.zero) return;
        Quaternion target = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, target, turnSpeed * Time.deltaTime);
    }

    Vector3 FlatDirectionToPlayer()
    {
        Vector3 d = player.position - transform.position;
        d.y = 0f;
        return d.normalized;
    }

    float FlatDistance(Vector3 target)
    {
        Vector3 d = target - transform.position;
        d.y = 0f;
        return d.magnitude;
    }

    bool PlayerInMeleeReach()
    {
        if (FlatDistance(player.position) > meleeRange + 0.5f) return false;
        return Vector3.Angle(transform.forward, FlatDirectionToPlayer()) < 70f;
    }

    void DamagePlayer(int amount)
    {
        if (playerHealth != null) playerHealth.TakeDamage(amount);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, meleeRange);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, chargeRange);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, chargeMinRange);
    }
}
