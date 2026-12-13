using UnityEngine;

public class EnemyAttackHitbox : MonoBehaviour
{
    [SerializeField] private int damage = 8;

    private BoxCollider2D box;
    private bool wasEnabled;
    private bool hitThisSwing;

    void Awake() => box = GetComponent<BoxCollider2D>();

    void Update()
    {
        if (box.enabled && !wasEnabled) hitThisSwing = false;
        wasEnabled = box.enabled;
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (hitThisSwing) return;

        PlayerHealth p = other.GetComponentInParent<PlayerHealth>();
        if (p == null) return;

        Debug.Log($"[HITBOX] {name} raiz={transform.root.name} enabled={GetComponent<BoxCollider2D>().enabled} pos={transform.position}", this);
        // Só considera o golpe gasto se o dano realmente entrou
        if (p.TryTakeDamage(damage, transform.position))
            hitThisSwing = true;
    }
}