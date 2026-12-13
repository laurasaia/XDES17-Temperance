using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private int maxHealth = 12;   // 6 corações x 2
    [SerializeField] private float invulnerabilityTime = 1f;
    [SerializeField] private float hurtDuration = 0.3f;
    [SerializeField] private Vector2 knockback = new Vector2(4f, 5f);
    [SerializeField] private float restartDelay = 1.5f;

    private static int savedHealth = -1;   // -1 = vida cheia; sobrevive à troca de cena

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

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() => savedHealth = -1;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        flash = GetComponentInChildren<HitFlash>();
        health = savedHealth < 0 ? maxHealth : Mathf.Min(savedHealth, maxHealth);
    }

    void Update()
    {
        // Terminou a janela de invulnerabilidade: o próximo dano conta normalmente
        if (Time.time >= invulnerableUntil) lastDamage = 0;
    }

    // Cura total (usada pela carta da Estrela)
    public void FullHeal()
    {
        health = maxHealth;
        savedHealth = maxHealth;
    }

    public void TakeDamage(int amount) => TryTakeDamage(amount, transform.position);

    public void TakeDamage(int amount, Vector2 sourcePosition, bool applyKnockback = true)
        => TryTakeDamage(amount, sourcePosition, applyKnockback);

    // Devolve true se o dano realmente entrou (quem ataca usa isso para saber se o golpe foi gasto)
    public bool TryTakeDamage(int amount, Vector2 sourcePosition, bool applyKnockback = true)
    {
        if (IsDead) return false;

        // Durante a invulnerabilidade, nenhum dano entra
        if (Time.time < invulnerableUntil) return false;

        lastDamage = amount;
        health -= amount;
        savedHealth = Mathf.Max(health, 0);
        invulnerableUntil = Time.time + invulnerabilityTime;

        Debug.Log($"[DANO] {amount} | origem={sourcePosition} | vida={health} | t={Time.time:F2}\n" +
          System.Environment.StackTrace);
        if (flash != null) flash.Flash();
        float dirX = transform.position.x >= sourcePosition.x ? 1f : -1f;

        if (health <= 0)
        {
            IsDead = true;
            savedHealth = -1;   // ao renascer, volta com vida cheia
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

    public void Respawn(Vector3 position)
    {
        CancelInvoke(nameof(Restart));
        IsDead = false;
        health = maxHealth;
        savedHealth = maxHealth;
        invulnerableUntil = Time.time + invulnerabilityTime;
        hurtUntil = 0f;
        transform.position = position;
        rb.linearVelocity = Vector2.zero;
    }
}