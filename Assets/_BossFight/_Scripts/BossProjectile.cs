using UnityEngine;

// Flies straight forward, damages the player on contact,
// and is destroyed when it hits a wall or its lifetime runs out.
[RequireComponent(typeof(Rigidbody))]
public class BossProjectile : MonoBehaviour
{
    public float speed = 10f;
    public int damage = 10;
    public float lifetime = 5f;

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
    }

    private void Start()
    {
        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        transform.position += transform.forward * speed * Time.deltaTime;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<BossAI>() != null) return;   // ignore the boss itself

        PlayerHealth ph = other.GetComponentInParent<PlayerHealth>();
        if (ph != null)
        {
            ph.TakeDamage(damage);
            Destroy(gameObject);
        }
        else if (!other.isTrigger)   // hit a wall / solid object
        {
            Destroy(gameObject);
        }
    }
}
