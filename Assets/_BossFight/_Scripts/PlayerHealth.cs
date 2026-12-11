using UnityEngine;

// Player health. The boss melee, charge and projectiles call TakeDamage().
public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 100;
    [SerializeField] private int currentHealth;
    public float invulnerableTime = 0.5f;   // brief i-frames so one spread can't hit 7 times at once
    [SerializeField] private float _invuln;

    public bool IsDead => currentHealth <= 0;
    public int CurrentHealth => currentHealth;

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    private void Update()
    {
        if (_invuln > 0) _invuln -= Time.deltaTime;
    }

    // Used by PlayerDodge: no damage for the next `seconds`
    public void SetInvulnerable(float seconds)
    {
        _invuln = Mathf.Max(_invuln, seconds);
    }

    public void TakeDamage(int amount)
    {
        if (IsDead || _invuln > 0) return;

        currentHealth = Mathf.Max(0, currentHealth - amount);
        _invuln = invulnerableTime;
        Debug.Log($"Player hit for {amount}. Health: {currentHealth}/{maxHealth}");

        if (IsDead) Die();
    }

    void Die()
    {
        Debug.Log("PLAYER IS DEAD");
        // Stop all player control
        PlayerController pc = GetComponent<PlayerController>();
        if (pc != null) pc.enabled = false;
        PlayerAttack pa = GetComponent<PlayerAttack>();
        if (pa != null) pa.enabled = false;

        Animator anim = GetComponentInChildren<Animator>();
        if (anim != null) anim.SetFloat("Speed", 0f);
    }
}
