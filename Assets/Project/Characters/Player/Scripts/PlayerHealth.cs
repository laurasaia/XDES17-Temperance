using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private int maxHealth = 12;   // 6 corações x 2
    [SerializeField] private float invulnerabilityTime = 1f;
    [SerializeField] private float hurtDuration = 0.3f;
    [SerializeField] private Vector2 knockback = new Vector2(4f, 5f);
    [SerializeField] private float restartDelay = 1.5f;

    private Rigidbody2D rb;
    private int health;
    private int lastDamage;
    private float invulnerableUntil;
    private float hurtUntil;
    private HitFlash flash;

    public int Health => health;
    public int MaxHealth => maxHealth;
    public bool IsHurt => Time.time < hurtUntil;
    public bool IsDead { get; private set; }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        flash = GetComponentInChildren<HitFlash>(); 
        health = maxHealth;
    }

    void Update()
    {
        // Terminou a janela de invulnerabilidade: o próximo dano conta normalmente
        if (Time.time >= invulnerableUntil) lastDamage = 0;
    }

    public void TakeDamage(int amount) => TryTakeDamage(amount, transform.position);

    public void TakeDamage(int amount, Vector2 sourcePosition, bool applyKnockback = true)
        => TryTakeDamage(amount, sourcePosition, applyKnockback);

    // Devolve true se o dano realmente entrou (quem ataca usa isso para saber se o golpe foi gasto)
    public bool TryTakeDamage(int amount, Vector2 sourcePosition, bool applyKnockback = true)
    {
        if (IsDead) return false;

        // Durante a invulnerabilidade, só passa dano MAIOR que o último recebido
        if (Time.time < invulnerableUntil && amount <= lastDamage) return false;

        lastDamage = amount;
        health -= amount;
        invulnerableUntil = Time.time + invulnerabilityTime;

        Debug.Log($"Player levou {amount} de dano. Vida: {health}");
        if (flash != null) flash.Flash();
        float dirX = transform.position.x >= sourcePosition.x ? 1f : -1f;

        if (health <= 0)
        {
            IsDead = true;
            rb.linearVelocity = Vector2.zero;

            if (CameraShake.Instance != null) CameraShake.Instance.ShakeHeavy(dirX);

            if (DeathSequence.Instance != null) DeathSequence.Instance.Play();
            else Invoke(nameof(Restart), restartDelay);
            return true;
        }

        if (CameraShake.Instance != null) CameraShake.Instance.ShakeLight(dirX);

        hurtUntil = Time.time + hurtDuration;
        if (applyKnockback)
            rb.linearVelocity = new Vector2(dirX * knockback.x, knockback.y);
        return true;
    }

    private void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}