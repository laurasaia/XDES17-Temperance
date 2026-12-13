using System.Collections;
using UnityEngine;

public class FallZone : MonoBehaviour
{
    [SerializeField] private CanvasGroup fade;          // opcional: imagem preta (Alpha 0)
    [SerializeField] private float fadeTime = 0.3f;
    [SerializeField] private int damage = 0;            // 0 = sem dano
    [SerializeField] private float killY = -60f;        // rede de segurança: abaixo disso sempre respawna

    private bool busy;
    private PlayerInventory playerRef;

    void Start() => playerRef = FindAnyObjectByType<PlayerInventory>();

    // Stay: se o player já estava dentro da zona quando o busy liberou, tenta de novo
    void OnTriggerStay2D(Collider2D other)
    {
        if (busy || other.isTrigger) return;
        var inv = other.GetComponentInParent<PlayerInventory>();
        if (inv == null || !Checkpoint.HasCheckpoint) return;

        StartCoroutine(Respawn(inv.transform));
    }

    // Rede por altura: funciona mesmo se o player atravessar o collider
    void Update()
    {
        if (busy || playerRef == null || !Checkpoint.HasCheckpoint) return;
        if (playerRef.transform.position.y < killY)
            StartCoroutine(Respawn(playerRef.transform));
    }

    private IEnumerator Respawn(Transform player)
    {
        busy = true;

        // Dano primeiro, sem knockback
        PlayerHealth hp = null;
        if (damage > 0)
        {
            hp = player.GetComponent<PlayerHealth>();
            if (hp != null) hp.TakeDamage(damage, player.position, false);
        }

        // Se o dano matou, a DeathSequence assume: não teleporta
        if (hp != null && hp.IsDead)
        {
            busy = false;
            yield break;
        }

        // Trava: desliga os controles e congela o corpo
        SetControl(player, false);
        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
        }

        if (fade != null) yield return Fade(0f, 1f);

        // Teleporta e devolve o controle
        player.position = Checkpoint.Current;
        if (rb != null)
        {
            rb.simulated = true;
            rb.linearVelocity = Vector2.zero;
        }
        SetControl(player, true);
        busy = false;                       // libera já, para nova queda ser aceita no clareamento

        if (fade != null) yield return Fade(1f, 0f);
    }

    // Liga/desliga todos os scripts do player, menos vida e inventário
    private void SetControl(Transform player, bool on)
    {
        foreach (var mb in player.GetComponents<MonoBehaviour>())
        {
            if (mb is PlayerHealth || mb is PlayerInventory) continue;
            mb.enabled = on;
        }
    }

    private IEnumerator Fade(float from, float to)
    {
        float t = 0f;
        while (t < fadeTime)
        {
            t += Time.deltaTime;
            fade.alpha = Mathf.Lerp(from, to, t / fadeTime);
            yield return null;
        }
        fade.alpha = to;
    }
}