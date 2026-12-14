using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MoonGuardian : MonoBehaviour, IDamageable
{
    public enum Kind { Attack, Dash, DashCombo }

    [System.Serializable]
    public class Combo
    {
        public string name;
        public Kind kind = Kind.Attack;
        public string[] clips;            // só para Attack (sequência de estados)
        public float minRange = 0f;
        public float maxRange = 2.5f;
        public int onlyBelowHealth = 0;   // 0 = sempre; senão só com esta vida ou menos
        public float gapBetween = 0.2f;   // pausa entre golpes (Attack) ou passagens (DashCombo)
        public float cooldown = 1f;
        public float recovery = 0f;
    }

    [Header("Vida")]
    [SerializeField] private int maxHealth = 120;

    [Header("Movimento")]
    [SerializeField] private float chaseSpeed = 4.5f;
    [SerializeField] private float walkBackSpeed = 2.5f;
    [SerializeField] private bool spriteFacesRight = true;
    [SerializeField] private float activationRange = 14f;
    [SerializeField] private float turnDelay = 0.5f;
    [SerializeField] private float tooCloseRange = 1f;     // abaixo disso recua
    [SerializeField] private float idealRange = 1.8f;      // acima disso persegue
    [SerializeField] private float decisionCooldown = 0.4f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private Transform arenaLeft;
    [SerializeField] private Transform arenaRight;

    [Header("Combate")]
    [SerializeField] private Transform attackHitboxes;     // pai "Attack" com Hitbox1 e Hitbox2
    [SerializeField] private float hurtImmunityTime = 2f;   // depois de reagir, ignora o stun por este tempo
    private float nextHurtAllowed;

    [Header("Moveset")]
    [SerializeField] private Combo[] combos = new Combo[]
    {
        new Combo { name = "Attack1",     kind = Kind.Attack,    clips = new[]{ "Attack1" },            maxRange = 2.5f, cooldown = 0.5f },
        new Combo { name = "Attack2",     kind = Kind.Attack,    clips = new[]{ "Attack2" },            maxRange = 2.5f, cooldown = 1f },
        new Combo { name = "Attack1 + 2", kind = Kind.Attack,    clips = new[]{ "Attack1", "Attack2" }, maxRange = 2.5f, cooldown = 4f },
        new Combo { name = "Dash",        kind = Kind.Dash,      minRange = 2.5f, maxRange = 8f,        cooldown = 4f },
        new Combo { name = "Dash x3",     kind = Kind.DashCombo, minRange = 1f,   maxRange = 5f, onlyBelowHealth = 40, cooldown = 12f },
    };

    [Header("Dash")]
    [SerializeField] private float dashSpeed = 16f;
    [SerializeField] private float dashTime = 0.35f;
    [SerializeField] private int dashDamage = 2;
    [SerializeField] private int dashPasses = 3;

    [Header("Pulo")]
    [SerializeField] private float jumpForce = 12f;
    [SerializeField] private float jumpSpeedX = 5f;
    [SerializeField] private float backJumpForce = 9f;      // pulo para trás do Dash x3
    [SerializeField] private float backJumpSpeedX = 6f;
    [SerializeField] private float fallGravityMultiplier = 2f;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.2f;

    [Header("Fuga (player nas costas)")]
    [SerializeField] private float escapeTriggerDistance = 1.5f;
    [SerializeField] private float escapeCooldown = 4f;

    [SerializeField] private GameObject rewardCard;

    private Animator anim;
    private Rigidbody2D rb;
    private Collider2D col;
    private SpriteRenderer sr;
    private Collider2D playerCol;
    private Transform player;
    private PlayerHealth playerHealth;
    private HitFlash flash;

    private int health;
    private int dir = 1;
    private bool busy, dead, activated;
    private float gravity, nextAction, behindTimer, nextEscape;
    private int lastCombo = -1;
    private readonly Dictionary<int, float> readyAt = new Dictionary<int, float>();
    private ContactFilter2D overlapFilter;
    private readonly Collider2D[] overlapResults = new Collider2D[16];

    private bool HasArena => arenaLeft != null && arenaRight != null;
    private float ArenaMin => Mathf.Min(arenaLeft.position.x, arenaRight.position.x);
    private float ArenaMax => Mathf.Max(arenaLeft.position.x, arenaRight.position.x);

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
        SetHitbox(false);
        if (HasArena)
        {
            float x = Mathf.Clamp(transform.position.x, ArenaMin + 1f, Mathf.Max(ArenaMin + 1f, ArenaMax - 1f));
            transform.position = new Vector3(x, transform.position.y, transform.position.z);
        }
    }

    // Queda mais rápida (não mexe quando a gravidade está zerada, como no dash)
    void Update()
    {
        if (dead || rb.gravityScale == 0f) return;
        rb.gravityScale = rb.linearVelocity.y < -0.1f ? gravity * fallGravityMultiplier : gravity;
    }

    // Nunca passa dos limites da arena
    void LateUpdate()
    {
        if (dead || !HasArena) return;
        float x = transform.position.x;
        float c = Mathf.Clamp(x, ArenaMin, ArenaMax);
        if (!Mathf.Approximately(x, c))
        {
            transform.position = new Vector3(c, transform.position.y, transform.position.z);
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }
    }

    private bool AtEdge(int d) =>
        HasArena && (d > 0 ? transform.position.x >= ArenaMax - 0.05f : transform.position.x <= ArenaMin + 0.05f);

    void FixedUpdate()
    {
        if (dead || busy || player == null || playerHealth.IsDead) return;

        float px = HasArena ? Mathf.Clamp(player.position.x, ArenaMin, ArenaMax) : player.position.x;
        float dist = Mathf.Abs(px - transform.position.x);

        if (!activated)
        {
            if (Mathf.Abs(player.position.x - transform.position.x) > activationRange) { Stop("Idle"); return; }
            activated = true;
        }

        // Player nas costas e perto: pula para a frente para sair de perto
        int want = player.position.x >= transform.position.x ? 1 : -1;
        bool behind = want != dir;
        if (behind && Mathf.Abs(player.position.x - transform.position.x) <= escapeTriggerDistance
            && Time.time >= nextEscape && !AtEdge(dir))
        {
            StartCoroutine(EscapeJump());
            return;
        }

        // Vira para o player só depois do turnDelay
        if (behind)
        {
            behindTimer += Time.fixedDeltaTime;
            if (behindTimer >= turnDelay) { Face(want); behindTimer = 0f; }
        }
        else behindTimer = 0f;

        // Em cooldown geral ou sem ataque disponível: persegue/recua/guarda
        if (Time.time < nextAction) { Reposition(dist); return; }

        int pick = PickCombo(dist);
        if (pick >= 0) StartCoroutine(RunCombo(pick));
        else Reposition(dist);
    }

    // Longe: corre até o player. Perto demais: recua. No meio: fica em guarda.
    private void Reposition(float dist)
    {
        if (dist > idealRange) { Move(dir, chaseSpeed, "RunAlt"); return; }
        if (dist < tooCloseRange) { Move(-dir, walkBackSpeed, "Walk"); return; }
        Stop("Idle");
    }

    private void Move(int d, float speed, string clip)
    {
        if (AtEdge(d)) { Stop("Idle"); return; }
        rb.linearVelocity = new Vector2(d * speed, rb.linearVelocity.y);
        if (!anim.GetCurrentAnimatorStateInfo(0).IsName(clip)) anim.Play(clip, 0, 0f);
    }

    private int PickCombo(float dist)
    {
        var options = new List<int>();
        for (int i = 0; i < combos.Length; i++)
        {
            var c = combos[i];
            if (dist < c.minRange || dist > c.maxRange) continue;
            if (c.onlyBelowHealth > 0 && health > c.onlyBelowHealth) continue;
            if (readyAt.ContainsKey(i) && Time.time < readyAt[i]) continue;
            options.Add(i);
        }
        if (options.Count == 0) return -1;
        if (options.Count > 1) options.Remove(lastCombo);
        return options[Random.Range(0, options.Count)];
    }

    private IEnumerator RunCombo(int index)
    {
        Combo c = combos[index];
        busy = true;
        lastCombo = index;
        readyAt[index] = Time.time + c.cooldown;
        Face(player.position.x >= transform.position.x ? 1 : -1);
        Stop("Idle");

        switch (c.kind)
        {
            case Kind.Attack:
                for (int i = 0; i < c.clips.Length; i++)
                {
                    yield return Play(c.clips[i]);
                    Stop("Idle");
                    SetHitbox(false);
                    if (i < c.clips.Length - 1) yield return WaitFacing(c.gapBetween);
                }
                break;

            case Kind.Dash:
                yield return DashPass(dashTime);
                break;

            case Kind.DashCombo:
                // Pula para trás e faz dash de ida e volta
                int away = AtEdge(-dir) ? dir : -dir;
                yield return JumpRoutine(away, backJumpSpeedX, backJumpForce);
                Face(player.position.x >= transform.position.x ? 1 : -1);
                for (int i = 0; i < dashPasses; i++)
                {
                    yield return DashPass(dashTime * 2f);
                    Face(-dir);
                    if (i < dashPasses - 1) yield return new WaitForSeconds(c.gapBetween);
                }
                break;
        }

        // Recovery: parado, janela para o player punir
        if (c.recovery > 0f)
        {
            Stop("Idle");
            yield return WaitFacing(c.recovery);
        }

        End();
    }

    // Player nas costas: pula para a frente (direção em que olha)
    private IEnumerator EscapeJump()
    {
        busy = true;
        nextEscape = Time.time + escapeCooldown;
        Stop("Idle");
        yield return JumpRoutine(dir, jumpSpeedX, jumpForce);
        rb.gravityScale = gravity;
        End();
    }

    private IEnumerator JumpRoutine(int d, float speedX, float force)
    {
        yield return Play("JumpStart");
        rb.linearVelocity = new Vector2(d * speedX, force);
        anim.Play("JumpLoop", 0, 0f);
        yield return new WaitForSeconds(0.2f);
        for (float t = 3f; !Grounded() && t > 0f; t -= Time.deltaTime) yield return null;
        rb.linearVelocity = Vector2.zero;
        yield return Play("Land");
    }

    // Atravessa o player sem empurrar; dano uma vez. Ao bater no limite, inverte na hora.
    private IEnumerator DashPass(float time)
    {
        rb.gravityScale = 0f;
        if (playerCol != null) Physics2D.IgnoreCollision(col, playerCol, true);
        anim.Play("Dash", 0, 0f);

        bool hit = false;
        for (float t = 0; t < time; t += Time.deltaTime)
        {
            if (AtEdge(dir)) Face(-dir);
            rb.linearVelocity = new Vector2(dir * dashSpeed, 0f);
            if (!hit && OverlapsPlayer())
            {
                hit = true;
                playerHealth.TakeDamage(dashDamage, transform.position, false);
            }
            yield return null;
        }
        rb.linearVelocity = Vector2.zero;

        for (float w = 0; OverlapsPlayer() && w < 1f; w += Time.deltaTime) yield return null;
        if (playerCol != null) Physics2D.IgnoreCollision(col, playerCol, false);
        rb.gravityScale = gravity;
    }

    private IEnumerator WaitFacing(float time)
    {
        behindTimer = 0f;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            int want = player.position.x >= transform.position.x ? 1 : -1;
            if (want != dir)
            {
                behindTimer += Time.deltaTime;
                if (behindTimer >= turnDelay) { Face(want); behindTimer = 0f; }
            }
            else behindTimer = 0f;
            yield return null;
        }
    }

    public void TakeDamage(int amount)
    {
        if (dead) return;
        health -= amount;
        if (flash != null) flash.Flash();
        if (health <= 0) { Kill(); return; }
        if (CameraShake.Instance != null) CameraShake.Instance.ShakeLight();

        // Só reage (stun) se está livre e fora da janela de imunidade
        if (!busy && Time.time >= nextHurtAllowed)
            StartCoroutine(Hit());
    }
    
    private IEnumerator Hit()
    {
        busy = true;
        Stop("Hit");
        yield return Play("Hit");
        nextHurtAllowed = Time.time + hurtImmunityTime;
        End();
    }

    private void Kill()
    {
        dead = true;
        StopAllCoroutines();
        rb.linearVelocity = Vector2.zero;
        if (CameraShake.Instance != null) CameraShake.Instance.ShakeHeavy();
        StartCoroutine(DieRoutine());
    }

    private IEnumerator DieRoutine()
    {
        if (rewardCard != null) rewardCard.SetActive(true);
        SetHitbox(false);
        if (playerCol != null) Physics2D.IgnoreCollision(col, playerCol, false);

        rb.gravityScale = gravity;
        for (float t = 3f; !Grounded() && t > 0f; t -= Time.deltaTime) yield return null;

        col.enabled = false;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;

        yield return Play("Death");
        enabled = false;
    }

    // ---- utilidades ----
    private void End() { nextAction = Time.time + decisionCooldown; busy = false; }

    private bool OverlapsPlayer()
    {
        if (playerCol == null) return false;
        int n = col.Overlap(overlapFilter, overlapResults);
        for (int i = 0; i < n; i++)
            if (overlapResults[i] == playerCol) return true;
        return false;
    }

    private void Stop(string clip)
    {
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        if (!anim.GetCurrentAnimatorStateInfo(0).IsName(clip)) anim.Play(clip, 0, 0f);
    }

    private void Face(int d)
    {
        dir = d;
        sr.flipX = spriteFacesRight ? d < 0 : d > 0;
        if (attackHitboxes != null)
            attackHitboxes.localScale = new Vector3(spriteFacesRight ? d : -d, 1, 1);
    }

    private void SetHitbox(bool on)
    {
        if (attackHitboxes == null) return;
        foreach (var b in attackHitboxes.GetComponentsInChildren<BoxCollider2D>(true)) b.enabled = on;
    }

    private bool Grounded() =>
        groundCheck != null && Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);

    private IEnumerator Play(string clip)
    {
        anim.Play(clip, 0, 0f);
        yield return null;
        for (float t = 4f; t > 0f && anim.GetCurrentAnimatorStateInfo(0).IsName(clip) &&
             anim.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f; t -= Time.deltaTime)
            yield return null;
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
        if (HasArena)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(arenaLeft.position + Vector3.down * 5f, arenaLeft.position + Vector3.up * 5f);
            Gizmos.DrawLine(arenaRight.position + Vector3.down * 5f, arenaRight.position + Vector3.up * 5f);
        }
    }
}