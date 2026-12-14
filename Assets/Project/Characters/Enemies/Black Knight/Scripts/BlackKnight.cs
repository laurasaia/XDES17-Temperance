using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BlackKnight : MonoBehaviour, IDamageable
{
    [System.Serializable]
    public class Combo
    {
        public string name;
        public string[] clips;              // sequência de estados do Animator
        public float minRange = 0f;         // distância mínima para usar
        public float maxRange = 2f;         // distância máxima para usar
        public float gapBetween = 0.3f;     // pausa entre golpes do combo
        public float recovery = 0.6f;       // pausa no fim (janela de punição)
        public float cooldown = 0f;         // cooldown próprio do combo
    }

    [Header("Vida e dano")]
    [SerializeField] private int maxHealth = 40;
    [SerializeField] private int contactDamage = 1;

    [Header("Movimento")]
    [SerializeField] private float chaseSpeed = 3f;
    [SerializeField] private bool spriteFacesRight = true;
    [SerializeField] private float turnDelay = 0.2f;   // tempo que o player precisa ficar atrás para ele virar
    private float behindTimer;
    [SerializeField] private LayerMask groundLayer;   // Ground
    public bool IsDead => dead;

    [Header("Roll")]
    [SerializeField] private float rollTriggerDistance = 1.2f;
    [SerializeField] private float rollSpeed = 6f;
    [SerializeField] private float rollCooldown = 4f;
    [SerializeField] private float attackCooldownAfterRoll = 1.5f;
    private float noAttackUntil;
    private float nextRoll;

    [Header("Combate")]
    [SerializeField] private float sightRange = 7f;
    [SerializeField] private Transform attackHitbox;
    [SerializeField] private Transform attackHitbox2;

    [Header("Moveset")]
    [SerializeField] private Combo[] combos = new Combo[]
    {
        new Combo { name = "A: heavy2 > attack4", clips = new[]{ "BK_heavy_attack_2", "BK_attack_4" },
                    minRange = 0f, maxRange = 3f, gapBetween = 0.3f, recovery = 1.5f },
        new Combo { name = "B: heavy1 > heavy3",  clips = new[]{ "BK_heavy_attack_1", "BK_heavy_attack_3" },
                    minRange = 0f, maxRange = 2f, gapBetween = 0.3f, recovery = 1.5f },
        new Combo { name = "C: attack3",          clips = new[]{ "BK_attack_3" },
                    minRange = 0f, maxRange = 1.5f, recovery = 0.6f },
        new Combo { name = "D: attack4 solo",     clips = new[]{ "BK_attack_4" },
                    minRange = 1.5f, maxRange = 4f, recovery = 0.6f, cooldown = 3f },
        new Combo { name = "E: weapon art",       clips = new[]{ "BK_weapon_art" },
                    minRange = 0f, maxRange = 4f, recovery = 2f, cooldown = 8f },
    };

    [Header("Weapon Art: avanço")]
    [SerializeField] private string chaseClip = "BK_weapon_art";
    [SerializeField] private float chaseClipSpeed = 4f;      // velocidade durante o clip
    [SerializeField] private float chaseStopDistance = 0.6f; // para de avançar quando está colado

    [Header("Perseguição calma")]
    [SerializeField] private float stepTime = 0.6f;
    [SerializeField] private float pauseTime = 0.8f;
    [SerializeField] private float farRange = 5f;
    private float moveUntil, pauseUntil;

    private const string idleAnim = "BK_weapon_idle";
    private const string runAnim = "BK_weapon_run";
    private const string hurtAnim = "BK_weapon_hurt";
    private const string deathAnim = "BK_death";
    private const string rollAnim = "BK_weapon_roll";

    private Animator anim;
    private Rigidbody2D rb;
    private Collider2D col;
    private SpriteRenderer sr;
    private Transform player;
    private PlayerHealth playerHealth;
    private HitFlash flash;

    private int health;
    private int dir = 1;
    private bool busy, dead;
    public bool Attacking { get; private set; }
    private int lastCombo = -1;
    private readonly Dictionary<int, float> readyAt = new Dictionary<int, float>();

    void Awake()
    {
        anim = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();
        flash = GetComponent<HitFlash>();
        health = maxHealth;
    }

    void Start()
    {
        playerHealth = FindAnyObjectByType<PlayerHealth>();
        if (playerHealth != null) player = playerHealth.transform;
        SetHitbox(false);
    }

    void FixedUpdate()
    {
        if (dead || busy || player == null || playerHealth.IsDead) return;

        float dx = player.position.x - transform.position.x;
        float dist = Mathf.Abs(dx);

        if (dist > sightRange) { Stop(idleAnim); return; }

        Face(dx >= 0 ? 1 : -1);

        // Pós-roll: sem atacar, só se aproxima ou fica em guarda
        if (Time.time < noAttackUntil)
        {
            if (dist > 1.2f) Approach(dist);
            else Stop(idleAnim);
            return;
        }

        int pick = PickCombo(dist);
        if (pick >= 0)
        {
            StartCoroutine(RunCombo(pick));
            return;
        }

        // Nenhum combo disponível: aproxima se estiver longe do menor alcance útil
        if (dist > 1.2f) Approach(dist);
        else Stop(idleAnim);
    }

    // Escolhe entre os combos válidos para a distância, sem repetir o último
    private int PickCombo(float dist)
    {
        var options = new List<int>();
        for (int i = 0; i < combos.Length; i++)
        {
            var c = combos[i];
            if (dist < c.minRange || dist > c.maxRange) continue;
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
        Stop(idleAnim);

        for (int i = 0; i < c.clips.Length; i++)
        {
            if (i == 0 && player != null) Face(player.position.x >= transform.position.x ? 1 : -1);

            float speed = c.clips[i] == chaseClip ? chaseClipSpeed : 0f;
            Attacking = true;
            yield return Play(c.clips[i], speed);
            Attacking = false;
            Stop(idleAnim);          // sai do estado do ataque antes de desligar a hitbox
            SetHitbox(false);

            if (i < c.clips.Length - 1)
                yield return WaitFacing(c.gapBetween);
        }

        // Recuperação: janela para o player punir, mas ele continua olhando para você
        Stop(idleAnim);
        yield return WaitFacing(c.recovery);
        busy = false;
    }

    // Espera olhando para o player, mas só vira depois de um pequeno delay.
    // Se o player está colado atrás, rola para o lado que está olhando.
    private IEnumerator WaitFacing(float time)
    {
        behindTimer = 0f;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            if (player != null)
            {
                float dx = player.position.x - transform.position.x;
                int want = dx >= 0 ? 1 : -1;
                if (want != dir)
                {
                    if (Mathf.Abs(dx) <= rollTriggerDistance && Time.time >= nextRoll)
                    {
                        yield return Roll();
                        yield break;
                    }

                    behindTimer += Time.deltaTime;
                    if (behindTimer >= turnDelay) { Face(want); behindTimer = 0f; }
                }
                else behindTimer = 0f;
            }
            yield return null;
        }
    }

    // Rola na direção em que está olhando (sem virar o corpo)
    private IEnumerator Roll()
    {
        nextRoll = Time.time + rollCooldown;
        anim.Play(rollAnim, 0, 0f);
        yield return null;

        float timeout = 2f;
        while (timeout > 0f && anim.GetCurrentAnimatorStateInfo(0).IsName(rollAnim) &&
               anim.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
        {
            rb.linearVelocity = new Vector2(dir * rollSpeed, rb.linearVelocity.y);
            timeout -= Time.deltaTime;
            yield return null;
        }
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        Stop(idleAnim);
        noAttackUntil = Time.time + attackCooldownAfterRoll;
    }

    void OnCollisionStay2D(Collision2D c)
    {
        if (dead) return;
        PlayerHealth p = c.collider.GetComponentInParent<PlayerHealth>();
        if (p != null) p.TakeDamage(contactDamage, transform.position);
    }

    public void TakeDamage(int amount)
    {
        if (dead) return;
        health -= amount;
        if (flash != null) flash.Flash();
        if (health <= 0) { Kill(); return; }
        if (CameraShake.Instance != null) CameraShake.Instance.ShakeLight();
        if (!busy) StartCoroutine(Hurt());
    }

    private IEnumerator Hurt()
    {
        busy = true;
        Attacking = false;
        SetHitbox(false);
        Stop(hurtAnim);
        yield return Play(hurtAnim);
        busy = false;
    }

    private void Kill()
    {
        dead = true;
        Attacking = false;
        StopAllCoroutines();
        if (CameraShake.Instance != null) CameraShake.Instance.ShakeHeavy();
        StartCoroutine(Die());
    }
    
    private IEnumerator Die()
    {
        SetHitbox(false);
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        yield return Play(deathAnim);
        col.enabled = false;
        rb.simulated = false;
    }

    // ---- utilidades ----
    private void Run()
    {
        rb.linearVelocity = new Vector2(dir * chaseSpeed, rb.linearVelocity.y);
        if (!anim.GetCurrentAnimatorStateInfo(0).IsName(runAnim)) anim.Play(runAnim, 0, 0f);
    }

    // Anda em impulsos curtos, com pausas em guarda
    private void Approach(float dist)
    {
        if (dist > farRange) { Run(); return; }
        if (Time.time < pauseUntil) { Stop(idleAnim); return; }
        if (Time.time < moveUntil) { Run(); return; }

        if (moveUntil > 0f && Time.time >= moveUntil)
        {
            moveUntil = 0f;
            pauseUntil = Time.time + pauseTime;
            Stop(idleAnim);
            return;
        }

        moveUntil = Time.time + stepTime;
        Run();
    }

    // Cai do céu (fall_light em loop) e aterrissa (land) antes de lutar
    public void SpawnFromSky()
    {
        StartCoroutine(SkyRoutine());
    }

    public void SetSight(float range) { sightRange = range; }

    private IEnumerator SkyRoutine()
    {
        busy = true;
        SetHitbox(false);
        anim.Play("BK_weapon_fall_light", 0, 0f);

        yield return new WaitForSeconds(0.1f);
        float timeout = 6f;
        while (timeout > 0f && !GroundedNow())
        {
            timeout -= Time.deltaTime;
            yield return null;
        }

        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        yield return Play("BK_weapon_land");
        busy = false;
    }

    private bool GroundedNow()
    {
        Bounds b = col.bounds;
        return Physics2D.Raycast(new Vector2(b.center.x, b.min.y + 0.05f), Vector2.down, 0.15f, groundLayer);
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
        if (attackHitbox != null) attackHitbox.localScale = new Vector3(s, 1, 1);
        if (attackHitbox2 != null) attackHitbox2.localScale = new Vector3(s, 1, 1);
    }

    private void SetHitbox(bool on)
    {
        SetBoxes(attackHitbox, on);
        SetBoxes(attackHitbox2, on);
    }

    private void SetBoxes(Transform t, bool on)
    {
        if (t == null) return;
        foreach (var b in t.GetComponentsInChildren<BoxCollider2D>(true)) b.enabled = on;
    }

    // Toca o clip até o fim; com advance > 0, avança em direção ao player durante o clip
    private IEnumerator Play(string name, float advance = 0f)
    {
        anim.Play(name, 0, 0f);
        yield return null;
        float timeout = 5f;
        while (timeout > 0f && anim.GetCurrentAnimatorStateInfo(0).IsName(name) &&
               anim.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
        {
            if (advance > 0f && player != null)
            {
                float dx = player.position.x - transform.position.x;
                Face(dx >= 0 ? 1 : -1);
                float v = Mathf.Abs(dx) > chaseStopDistance ? dir * advance : 0f;
                rb.linearVelocity = new Vector2(v, rb.linearVelocity.y);
            }
            timeout -= Time.deltaTime;
            yield return null;
        }
        if (advance > 0f) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }
}