using System.Collections;
using UnityEngine;

public class Slime : MonoBehaviour, IDamageable, IKnockbackable
{
    private enum State { Patrol, Chase, Attack, Hurt, Dead }

    [Header("Vida e contato")]
    [SerializeField] private int maxHealth = 30;
    [SerializeField] private int contactDamage = 1; // o golpe (2) fica no EnemyAttackHitbox

    [Header("Movimento")]
    [SerializeField] private float patrolSpeed = 1.5f; // 0 = fica parado até ver o player
    [SerializeField] private float chaseSpeed = 3f;
    [SerializeField] private bool canChase = true;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private bool spriteFacesRight = true;

    [Header("Combate")]
    [SerializeField] private Transform attackHitbox; // filho AttackHitBox (trigger) animado no clip Attack
    [SerializeField] private float sightRange = 6f;
    [SerializeField] private float attackRange = 1.2f;
    [SerializeField] private float attackCooldown = 1f;

    [Header("Resistência a stun")]
    [SerializeField] private bool armorWhileAttacking = true;
    [SerializeField] private float hurtImmunityTime = 0.8f;

    private const string idleAnim = "Idle";
    private const string walkAnim = "Walk";
    private const string attackAnim = "Attack";
    private const string hurtAnim = "Hurt";
    private const string deathAnim = "Death";

    private Animator animator;
    private Rigidbody2D rb;
    private Collider2D col;
    private SpriteRenderer sr;
    private Transform player;
    private PlayerHealth playerHealth;

    private State state = State.Patrol;
    private int health;
    private int dir = 1;
    private string currentAnim;
    private float nextAttackTime;
    private float nextHurtAllowed;
    private float knockbackUntil;
    private Coroutine actionRoutine;
    private HitFlash flash;

    void Awake()
    {
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();
        flash = GetComponent<HitFlash>();
        health = maxHealth;
    }

    void Start()
    {
        PlayerHealth p = FindAnyObjectByType<PlayerHealth>();
        if (p != null)
        {
            player = p.transform;
            playerHealth = p;
        }
    }

    void FixedUpdate()
    {
        if (state == State.Dead) return;
        if (Time.time < knockbackUntil) return;

        if (state == State.Hurt || state == State.Attack)
        {
            Stop();
            return;
        }

        float dx = 0f;
        bool sees = false;

        if (player != null && playerHealth != null && !playerHealth.IsDead)
        {
            dx = player.position.x - transform.position.x;
            float dy = Mathf.Abs(player.position.y - transform.position.y);
            sees = canChase && Mathf.Abs(dx) <= sightRange && dy <= 2f;
        }

        if (sees)
        {
            state = State.Chase;
            dir = dx >= 0f ? 1 : -1;
            UpdateFlip();

            if (Mathf.Abs(dx) <= attackRange)
            {
                Stop();
                PlayAnim(idleAnim);
                if (Time.time >= nextAttackTime) actionRoutine = StartCoroutine(Attack());
            }
            else
            {
                Move(chaseSpeed);
            }
        }
        else
        {
            state = State.Patrol;

            if (patrolSpeed <= 0f)
            {
                Stop();
                PlayAnim(idleAnim);
            }
            else
            {
                if (!PathClear()) dir = -dir;
                UpdateFlip();
                Move(patrolSpeed);
            }
        }
    }

    // Contato fraco; durante o ataque só vale a hitbox
    void OnCollisionStay2D(Collision2D collision)
    {
        if (state == State.Dead || state == State.Attack) return;

        PlayerHealth p = collision.collider.GetComponentInParent<PlayerHealth>();
        if (p != null && contactDamage > 0) p.TakeDamage(contactDamage, transform.position);
    }

    public void ApplyKnockback(Vector2 velocity)
    {
        if (state == State.Dead) return;

        rb.linearVelocity = velocity;
        knockbackUntil = Time.time + 0.2f;
    }

    public void TakeDamage(int amount)
    {
        if (state == State.Dead) return;

        health -= amount;
        if (flash != null) flash.Flash();

        if (health <= 0)
        {
            if (actionRoutine != null) StopCoroutine(actionRoutine);
            actionRoutine = StartCoroutine(Die());
            return;
        }

        if (armorWhileAttacking && state == State.Attack) return;
        if (Time.time < nextHurtAllowed) return;

        if (actionRoutine != null) StopCoroutine(actionRoutine);
        actionRoutine = StartCoroutine(Hurt());
    }

    private IEnumerator Hurt()
    {
        state = State.Hurt;
        DisableHitbox();
        PlayAnim(hurtAnim, true);
        yield return WaitForAnimation(hurtAnim);

        nextHurtAllowed = Time.time + hurtImmunityTime;
        currentAnim = null;
        state = State.Patrol;
        actionRoutine = null;
    }

    private IEnumerator Die()
    {
        if (CameraShake.Instance != null) CameraShake.Instance.ShakeHeavy();
        state = State.Dead;
        DisableHitbox();
        col.enabled = false;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;

        PlayAnim(deathAnim, true);
        yield return WaitForAnimation(deathAnim);

        // O corpo fica no último quadro do Death
        enabled = false;
    }

    private IEnumerator Attack()
    {
        state = State.Attack;
        UpdateFlip(); // garante o lado certo da hitbox
        PlayAnim(attackAnim, true);

        yield return WaitForAnimation(attackAnim);

        DisableHitbox();
        nextAttackTime = Time.time + attackCooldown;
        currentAnim = null;
        state = State.Patrol;
        actionRoutine = null;
    }

    // Garante que a hitbox nunca fique ligada se o ataque for interrompido
    private void DisableHitbox()
    {
        if (attackHitbox == null) return;
        BoxCollider2D b = attackHitbox.GetComponent<BoxCollider2D>();
        if (b != null) b.enabled = false;
    }

    private void Move(float speed)
    {
        if (!PathClear())
        {
            Stop();
            PlayAnim(idleAnim);
            return;
        }

        rb.linearVelocity = new Vector2(dir * speed, rb.linearVelocity.y);
        PlayAnim(walkAnim);
    }

    private void Stop()
    {
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    private bool PathClear()
    {
        Bounds b = col.bounds;
        float frontX = b.center.x + dir * (b.extents.x + 0.05f);

        // Parede: terreno OU outro inimigo
        int wallMask = groundLayer | (1 << gameObject.layer);

        RaycastHit2D[] hits = Physics2D.RaycastAll(b.center, Vector2.right * dir, b.extents.x + 0.1f, wallMask);
        bool wall = false;
        foreach (RaycastHit2D h in hits)
        {
            if (h.collider == col) continue;          // ignora o próprio collider
            if (h.collider.isTrigger) continue;       // ignora hitboxes (trigger)
            wall = true;
            break;
        }

        bool ground = Physics2D.Raycast(new Vector2(frontX, b.min.y + 0.1f), Vector2.down, 0.4f, groundLayer);

        return !wall && ground;
    }

    private void UpdateFlip()
    {
        sr.flipX = spriteFacesRight ? dir < 0 : dir > 0;

        // Espelha a hitbox pela escala (inverte Offset e Size do collider)
        if (attackHitbox != null)
        {
            float side = spriteFacesRight ? dir : -dir;
            attackHitbox.localScale = new Vector3(side, 1f, 1f);
        }
    }

    private void PlayAnim(string anim, bool restart = false)
    {
        if (anim == currentAnim && !restart) return;
        currentAnim = anim;
        animator.Play(anim, 0, 0f);
    }

    private IEnumerator WaitForAnimation(string anim)
    {
        yield return null;

        float timeout = 2f;
        while (timeout > 0f && !animator.GetCurrentAnimatorStateInfo(0).IsName(anim))
        {
            timeout -= Time.deltaTime;
            yield return null;
        }

        float maxWait = 3f;
        while (maxWait > 0f &&
               animator.GetCurrentAnimatorStateInfo(0).IsName(anim) &&
               animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
        {
            maxWait -= Time.deltaTime;
            yield return null;
        }
    }
}