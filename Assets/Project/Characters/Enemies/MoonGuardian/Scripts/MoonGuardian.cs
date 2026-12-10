using System.Collections;
using UnityEngine;

public class MoonGuardian : MonoBehaviour, IDamageable
{
    [Header("Vida e dano")]
    [SerializeField] private int maxHealth = 120;
    [SerializeField] private int dashDamage = 2;

    [Header("Movimento")]
    [SerializeField] private float chaseSpeed = 4f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private bool spriteFacesRight = true;
    [SerializeField] private float activationRange = 14f;


    [Header("Combate")]
    [SerializeField] private float meleeRange = 2.2f;
    [SerializeField] private float dashRange = 8f;
    [SerializeField] private float cooldown = 1f;
    [SerializeField] private Transform attackHitboxes; 
    [SerializeField] private float tooCloseRange = 1.0f;
    [SerializeField] private float idealRange = 1.8f;
    [SerializeField] private float walkBackSpeed = 2.5f;

    [Header("Dash")]
    [SerializeField] private float dashSpeed = 16f;
    [SerializeField] private float dashTime = 0.35f;

    [Header("Pulo")]
    [SerializeField] private float jumpForce = 12f;
    [SerializeField] private float jumpSpeedX = 5f;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.2f;

    [SerializeField] private GameObject rewardCard;

    private Animator anim;
    private Rigidbody2D rb;
    private Collider2D col;
    private SpriteRenderer sr;
    private Collider2D playerCol;
    private Transform player;
    private PlayerHealth playerHealth;
    private HitFlash flash;

    private float backOffUntil;
    private const float backOffPause = 1f;
    private bool activated;
    private int health;
    private int dir = 1;
    private bool busy, dead;
    private float nextAction;
    private float gravity;

    private ContactFilter2D overlapFilter;
    private readonly Collider2D[] overlapResults = new Collider2D[16];

    void Awake()
    {
        anim = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();
        flash = GetComponent<HitFlash>();
        health = maxHealth;
        gravity = rb.gravityScale;

        overlapFilter = new ContactFilter2D();
        overlapFilter.NoFilter();
    }

    void Start()
    {
        playerHealth = FindAnyObjectByType<PlayerHealth>();
        if (playerHealth != null)
        {
            player = playerHealth.transform;
            playerCol = player.GetComponent<Collider2D>();
        }
    }

    void FixedUpdate()
    {
        if (dead || busy || player == null || playerHealth.IsDead) return;

        float dx = player.position.x - transform.position.x;
        Face(dx >= 0 ? 1 : -1);
        float dist = Mathf.Abs(dx);

        if (!activated)
        {
            if (dist > activationRange) { Stop("Idle"); return; }
            activated = true;
        }
        // Player colado: inicia um recuo curto (0,8 s), com intervalo antes de poder recuar de novo
        if (dist < tooCloseRange && Time.time > backOffUntil + backOffPause)
            backOffUntil = Time.time + 0.8f;

        if (Time.time < backOffUntil && dist < idealRange)
        {
            float away = transform.position.x >= player.position.x ? 1f : -1f;
            rb.linearVelocity = new Vector2(away * walkBackSpeed, rb.linearVelocity.y);
            if (!anim.GetCurrentAnimatorStateInfo(0).IsName("Walk")) anim.Play("Walk", 0, 0f);
            return;
        }

        if (Time.time < nextAction)
        {
            if (dist > meleeRange) Run(); else Stop("Idle");
            return;
        }

        if (dist <= meleeRange) StartCoroutine(Melee());
        else if (dist <= dashRange && Random.value < 0.6f) StartCoroutine(Dash());
        else if (Random.value < 0.25f) StartCoroutine(Jump());
        else Run();
    }
        // Attack1 -> Attack2 (hitboxes são ligadas pelas animações)
    private IEnumerator Melee()
    {
        busy = true;
        backOffUntil = Time.time;
        Stop("Attack1");
        yield return Play("Attack1");
        Face(player.position.x >= transform.position.x ? 1 : -1);
        yield return Play("Attack2");
        End();
    }

    // Atravessa o player (sem colisão física, sem knockback) e dá dano pelo collider do corpo
    private IEnumerator Dash()
    {
        busy = true;
        backOffUntil = Time.time;
        rb.gravityScale = 0f;
        if (playerCol != null) Physics2D.IgnoreCollision(col, playerCol, true);

        anim.Play("Dash", 0, 0f);
        bool hit = false;
        for (float t = 0; t < dashTime; t += Time.deltaTime)
        {
            rb.linearVelocity = new Vector2(dir * dashSpeed, 0f);

            if (!hit && OverlapsPlayer())
            {
                hit = true; // 1 dano por dash
                playerHealth.TakeDamage(dashDamage, transform.position, false);
            }
            yield return null;
        }
        rb.linearVelocity = Vector2.zero;

        // Se terminou em cima do player, se afasta antes de religar a colisão
        float wait = 0f;
        while (OverlapsPlayer() && wait < 1.5f)
        {
            float away = transform.position.x >= player.position.x ? 1f : -1f;
            rb.linearVelocity = new Vector2(away * chaseSpeed, 0f);
            wait += Time.deltaTime;
            yield return null;
        }
        rb.linearVelocity = Vector2.zero;

        if (playerCol != null) Physics2D.IgnoreCollision(col, playerCol, false);
        rb.gravityScale = gravity;
        End();
    }

    private IEnumerator Jump()
    {
        busy = true;
        backOffUntil = Time.time;
        Stop("JumpStart");
        yield return Play("JumpStart");
        rb.linearVelocity = new Vector2(dir * jumpSpeedX, jumpForce);
        anim.Play("JumpLoop", 0, 0f);
        yield return new WaitForSeconds(0.2f);
        while (!Grounded()) yield return null;
        Stop("Land");
        yield return Play("Land");
        End();
    }

    public void TakeDamage(int amount)
    {
        if (dead) return;
        health -= amount;
        if (flash != null) flash.Flash();
        if (health <= 0) { Kill(); return; }
        if (!busy) StartCoroutine(Hit());
    }

    private IEnumerator Hit()
    {
        busy = true;
        backOffUntil = Time.time;
        Stop("Hit");
        yield return Play("Hit");
        End();
    }

    private void Kill()
    {
        dead = true;
        StopAllCoroutines();   // para tudo antes de iniciar a morte
        StartCoroutine(DieRoutine());
    }

    private IEnumerator DieRoutine()
    {
        if (rewardCard != null) rewardCard.SetActive(true);
        rb.gravityScale = gravity;
        if (playerCol != null) Physics2D.IgnoreCollision(col, playerCol, false);
        if (attackHitboxes != null) attackHitboxes.gameObject.SetActive(false);
        Stop("Death");
        yield return Play("Death");
        col.enabled = false;
        rb.simulated = false;
    }

    // ---- utilidades ----
    private bool OverlapsPlayer()
    {
        if (playerCol == null) return false;
        int n = col.Overlap(overlapFilter, overlapResults);
        for (int i = 0; i < n; i++)
            if (overlapResults[i] == playerCol) return true;
        return false;
    }

    private void End() { nextAction = Time.time + cooldown; busy = false; }

    private void Run()
    {
        rb.linearVelocity = new Vector2(dir * chaseSpeed, rb.linearVelocity.y);
        if (!anim.GetCurrentAnimatorStateInfo(0).IsName("RunAlt")) anim.Play("RunAlt", 0, 0f);
    }

    private void Stop(string animName)
    {
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        if (!anim.GetCurrentAnimatorStateInfo(0).IsName(animName)) anim.Play(animName, 0, 0f);
    }

    private void Face(int d)
    {
        dir = d;
        sr.flipX = spriteFacesRight ? d < 0 : d > 0;
        float s = spriteFacesRight ? d : -d;
        if (attackHitboxes != null) attackHitboxes.localScale = new Vector3(s, 1, 1);
    }

    private bool Grounded() =>
        groundCheck != null &&
        Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);

    void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }

    private IEnumerator Play(string name)
    {
        anim.Play(name, 0, 0f);
        yield return null;
        float timeout = 4f;
        while (timeout > 0f && anim.GetCurrentAnimatorStateInfo(0).IsName(name) &&
               anim.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
        {
            timeout -= Time.deltaTime;
            yield return null;
        }
    }
}