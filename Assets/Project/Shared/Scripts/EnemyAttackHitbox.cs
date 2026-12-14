using UnityEngine;

public class EnemyAttackHitbox : MonoBehaviour
{
    [SerializeField] private int damage = 8;

    private BoxCollider2D box;
    private BlackKnight knight;   // só existe se o dono for um Black Knight
    private bool wasEnabled;
    private bool hitThisSwing;

    void Awake()
    {
        box = GetComponent<BoxCollider2D>();
        knight = GetComponentInParent<BlackKnight>();
    }

    void Update()
    {
        if (box.enabled && !wasEnabled) hitThisSwing = false;
        wasEnabled = box.enabled;
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (hitThisSwing) return;

        // Hitbox presa ligada fora de um golpe não machuca (só vale para o Black Knight)
        if (knight != null && !knight.Attacking) return;

        PlayerHealth p = other.GetComponentInParent<PlayerHealth>();
        if (p == null) return;

        // Só considera o golpe gasto se o dano realmente entrou
        if (p.TryTakeDamage(damage, transform.position))
            hitThisSwing = true;
    }
}