using System.Collections;
using UnityEngine;

public class BossHealthScript : MonoBehaviour
{
    Animator anim;
    public int bossHealth = 300;
    public int hitDamage = 10;

    [Header("Skin Mesh Materials")]
    public SkinnedMeshRenderer skin;
    public Material baseMat;
    public Material hitFlasMat;

    [Header("Stun Timer")]
    public float stunTimer = 0.25f;
    [SerializeField] private float _stun;
    [SerializeField] private bool isDead;

    private void Awake()
    {
        skin = GetComponentInChildren<SkinnedMeshRenderer>();
        anim = GetComponentInChildren<Animator>();
    }

    // Update is called once per frame
    void Update()
    {
        if(_stun > 0) _stun -= Time.deltaTime;
        else _stun = 0;
    }

    private void OnTriggerEnter(Collider other)
    {
        if(other.gameObject.tag == "SwordHitVolume" && _stun <= 0)
        {
            _stun = stunTimer;
            StartCoroutine(TakeDamage());
        }
    }

    IEnumerator TakeDamage()
    {
        if (isDead) yield break;

        bossHealth -= hitDamage;
        if(bossHealth > 0)
        {
            skin.material = hitFlasMat;
            yield return new WaitForSeconds(0.1f);
            skin.material = baseMat;
        }

        else
        {
            isDead = true;
            Debug.Log("BOSS IS DEAD");
            skin.material = baseMat;

            BossAI ai = GetComponent<BossAI>();
            if (ai != null) ai.Die();                 // stop moving / attacking

            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = false;     // can't be hit any more

            anim.SetTrigger("Dead");                  // plays deathBase
        }
    }

}
