using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Dodge roll on the "Dodge" input (Space / gamepad South).
//   - Rolls rollDistance units in the move direction (camera-relative), or forward if standing still
//   - Can't roll while attacking; short cooldown between rolls
//   - Player can't be hurt while rolling (i-frames)
//   - Plays the "Dodge" trigger -> rg_dodgeroll01 in Player_CTRL
// While rolling, PlayerController and PlayerAttack are paused so they don't fight the roll.
[RequireComponent(typeof(CharacterController))]
public class PlayerDodge : MonoBehaviour
{
    [Header("Roll")]
    public float rollDistance = 5f;
    public float rollDuration = 0.7f;
    public float cooldown = 0.4f;
    public bool invulnerableWhileRolling = true;

    [Header("Debug")]
    public bool logRolls = true;
    [SerializeField] private bool isRolling;
    [SerializeField] private float cooldownTimer;

    public bool IsRolling => isRolling;

    static readonly int DodgeHash = Animator.StringToHash("Dodge");

    Player_Inputs inputs;
    CharacterController cc;
    Animator anim;
    PlayerController controller;
    PlayerAttack attack;
    PlayerHealth health;
    Transform cam;

    private void Awake()
    {
        inputs = new Player_Inputs();
        cc = GetComponent<CharacterController>();
        anim = GetComponentInChildren<Animator>();
        controller = GetComponent<PlayerController>();
        attack = GetComponent<PlayerAttack>();
        health = GetComponent<PlayerHealth>();
        if (Camera.main != null) cam = Camera.main.transform;
    }

    private void OnEnable()
    {
        inputs.Enable();
        inputs.Player.Dodge.performed += OnDodge;
    }

    private void OnDisable()
    {
        inputs.Player.Dodge.performed -= OnDodge;
        inputs.Disable();
    }

    private void Update()
    {
        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;
    }

    void OnDodge(InputAction.CallbackContext _)
    {
        if (isRolling || cooldownTimer > 0f) return;
        if (attack != null && attack.isAttacking) return;
        if (health != null && health.IsDead) return;
        StartCoroutine(Roll());
    }

    IEnumerator Roll()
    {
        isRolling = true;

        // Direction: camera-relative move input, or facing direction if no input
        Vector2 input = inputs.Player.Move.ReadValue<Vector2>();
        Vector3 dir;
        if (input.sqrMagnitude > 0.01f)
        {
            float yaw = cam != null ? cam.eulerAngles.y : 0f;
            dir = Quaternion.Euler(0f, yaw, 0f) * new Vector3(input.x, 0f, input.y).normalized;
        }
        else
        {
            dir = transform.forward;
        }
        dir.y = 0f;
        dir.Normalize();
        transform.rotation = Quaternion.LookRotation(dir);

        // Pause normal movement / attacking during the roll
        if (controller != null) controller.enabled = false;
        if (attack != null) attack.enabled = false;

        if (invulnerableWhileRolling && health != null) health.SetInvulnerable(rollDuration);
        if (anim != null)
        {
            anim.SetFloat("Speed", 0f);
            anim.SetTrigger(DodgeHash);
        }
        if (logRolls) Debug.Log($"[PlayerDodge] Roll toward {dir.ToString("F2")}");

        // Fast at the start, slowing to a stop: speed = 2 * avg * (1 - k), which covers exactly rollDistance
        float avgSpeed = rollDistance / rollDuration;
        float t = 0f;
        while (t < rollDuration)
        {
            float k = t / rollDuration;
            cc.Move(dir * avgSpeed * 2f * (1f - k) * Time.deltaTime);
            t += Time.deltaTime;
            yield return null;
        }

        // Hand control back (unless the player died, which turns these off on purpose)
        bool dead = health != null && health.IsDead;
        if (!dead)
        {
            if (controller != null) controller.enabled = true;
            if (attack != null) attack.enabled = true;
        }

        isRolling = false;
        cooldownTimer = cooldown;
    }
}
