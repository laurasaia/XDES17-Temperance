using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class DevilBoss : MonoBehaviour, IDamageable
{
    [Header("Vida e fases")]
    [SerializeField] private int maxHealth = 150;
    [SerializeField] private int flyingBelow = 100;   // vida <= 100: Flying
    [SerializeField] private int mudBelow = 50;       // vida <= 50: Mud

    [Header("Caminhada (janela de dano)")]
    [SerializeField] private float walkTime = 10f;
    [SerializeField] private float walkSpeed = 2.5f;
    [SerializeField] private Transform centerPoint;
    [SerializeField] private Transform leftPoint;
    [SerializeField] private Transform rightPoint;
    [SerializeField] private bool spriteFacesRight = true;

    [Header("Eventos")]
    public UnityEvent onDeath;

    public bool IsDead { get; private set; }
    public bool Walking { get; private set; }

    private Animator anim;
    private SpriteRenderer sr;
    private HitFlash flash;
    private int health;
    private int walkFloor;
    private string currentAnim;

    void Awake()
    {
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        flash = GetComponent<HitFlash>();
        health = maxHealth;
    }

    void Start()
    {
        if (centerPoint != null) transform.position = centerPoint.position;
        PlayAnim("Idle");
    }

    public void StartWalk()
    {
        if (IsDead || Walking) return;
        StartCoroutine(WalkRoutine());
    }

    private IEnumerator WalkRoutine()
    {
        Walking = true;
        // Piso: abaixo da fase em que a caminhada começou, o dano é anulado
        walkFloor = health > flyingBelow ? flyingBelow : health > mudBelow ? mudBelow : 0;

        float end = Time.time + walkTime;
        int i = 0;
        while (Time.time < end && !IsDead)
        {
            yield return MoveTo(i % 2 == 0 ? leftPoint : rightPoint, end);
            i++;
        }

        // Volta ao centro (ainda andando, vulnerável até chegar)
        yield return MoveTo(centerPoint, float.MaxValue);

        // Chegou: senta e fica invulnerável
        Walking = false;
        if (!IsDead) PlayAnim("Idle", true);
    }

    private IEnumerator MoveTo(Transform target, float endTime)
    {
        while (!IsDead && Time.time < endTime &&
               Mathf.Abs(target.position.x - transform.position.x) > 0.05f)
        {
            float dirX = Mathf.Sign(target.position.x - transform.position.x);
            sr.flipX = spriteFacesRight ? dirX < 0 : dirX > 0;

            transform.position = Vector3.MoveTowards(
                transform.position,
                new Vector3(target.position.x, transform.position.y, transform.position.z),
                walkSpeed * Time.deltaTime);

            PlayAnim(StageAnim());   // só troca quando a fase muda
            yield return null;
        }
    }

    private string StageAnim() => health > flyingBelow ? "Normal" : health > mudBelow ? "Flying" : "Mud";

    public void TakeDamage(int amount)
    {
        if (IsDead) return;
        if (!Walking) return;                        // parado no centro: invulnerável, sem flash

        if (flash != null) flash.Flash();            // o golpe sempre mostra o flash enquanto anda

        if (health <= walkFloor) return;             // já desceu de fase nesta caminhada: sem dano

        health -= amount;
        if (health <= 0)
        {
            health = 0;
            Die();
            return;
        }
        if (CameraShake.Instance != null) CameraShake.Instance.ShakeLight();
    }

    private void Die()
    {
        IsDead = true;
        Walking = false;
        StopAllCoroutines();
        if (CameraShake.Instance != null) CameraShake.Instance.ShakeHeavy();
        PlayAnim("Death", true);
        Collider2D c = GetComponent<Collider2D>();
        if (c != null) c.enabled = false;
        onDeath.Invoke();
    }

    // Só reinicia o clip se o nome mudou (ou se force = true)
    private void PlayAnim(string name, bool force = false)
    {
        if (!force && name == currentAnim) return;
        currentAnim = name;
        anim.Play(name, 0, 0f);
    }
}