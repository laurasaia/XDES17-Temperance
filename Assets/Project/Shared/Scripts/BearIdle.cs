using System.Collections;
using UnityEngine;

public class BearIdle : MonoBehaviour
{
    [SerializeField] private float wakeRange = 3f;      // distância para levantar
    [SerializeField] private float sleepRange = 4f;     // distância para abaixar (maior = evita tremer na borda)
    [SerializeField] private bool spriteFacesRight = false;   // para onde o sprite original olha

    private const string idleAnim = "Idle";
    private const string standUpAnim = "Levanta";
    private const string sitDownAnim = "Desce";

    private Animator animator;
    private SpriteRenderer sr;
    private Transform player;
    private bool standing;
    private Coroutine routine;

    void Awake()
    {
        animator = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        var p = FindAnyObjectByType<PlayerInventory>();
        if (p != null) player = p.transform;
        animator.Play(idleAnim, 0, 0f);
    }

    void Update()
    {
        if (player == null) return;

        float dist = Vector2.Distance(player.position, transform.position);

        if (!standing && dist <= wakeRange)
        {
            standing = true;
            if (routine != null) StopCoroutine(routine);
            animator.Play(standUpAnim, 0, 0f);
        }
        else if (standing && dist > sleepRange)
        {
            standing = false;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(SitDown());
        }

        // Só vira para o player enquanto está de pé
        if (standing)
        {
            bool playerOnRight = player.position.x >= transform.position.x;
            sr.flipX = spriteFacesRight ? !playerOnRight : playerOnRight;
        }
    }

    // Toca Desce até o fim e volta para Idle
    private IEnumerator SitDown()
    {
        animator.Play(sitDownAnim, 0, 0f);
        yield return null;

        float timeout = 4f;
        while (timeout > 0f &&
               animator.GetCurrentAnimatorStateInfo(0).IsName(sitDownAnim) &&
               animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
        {
            timeout -= Time.deltaTime;
            yield return null;
        }

        animator.Play(idleAnim, 0, 0f);
        routine = null;
    }
}