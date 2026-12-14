using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class HealthHud : MonoBehaviour
{
    public static HealthHud Instance { get; private set; }

    [SerializeField] private Image[] hearts;     // da esquerda para a direita (inclua 1 ou 2 extras)
    [SerializeField] private Sprite full;
    [SerializeField] private Sprite half;
    [SerializeField] private Sprite empty;

    [Header("Piscada ao perder vida")]
    [SerializeField] private Color flashColor = Color.white;
    [SerializeField] private float flashTime = 0.1f;
    [SerializeField] private int flashes = 3;
    [SerializeField] private float popScale = 1.25f;

    [Header("Animação ao recuperar vida")]
    [SerializeField] private Color healColor = new Color(0.6f, 1f, 0.6f);
    [SerializeField] private float healStagger = 0.08f;   // atraso entre um coração e o próximo
    [SerializeField] private float healPopScale = 0.8f;   // menor que 1: encolhe e volta (inverso do dano)

    private PlayerHealth player;
    private int lastHealth = -1;
    private int lastMax = -1;
    private Coroutine[] routines;

    // Enquanto true, a HUD segura o máximo antigo (o coração ainda está voando)
    private bool holdMax;
    private int heldMax;

    void Awake() => Instance = this;

    void Start()
    {
        player = FindAnyObjectByType<PlayerHealth>();
        routines = new Coroutine[hearts.Length];
        Refresh(false);
    }

    void Update()
    {
        if (player == null) return;
        if (player.Health != lastHealth || DisplayMax() != lastMax) Refresh(true);
    }

    private int DisplayMax() => holdMax ? heldMax : player.MaxHealth;

    // Chamado pelo urso ANTES de AddHeart: congela o máximo antigo
    public void HoldCurrentMax()
    {
        if (player == null) return;
        holdMax = true;
        heldMax = player.MaxHealth;
    }

    public void ReleaseMax() => holdMax = false;

    // Posição (tela) onde o novo coração vai aparecer
    public Vector3 NextHeartScreenPosition()
    {
        int idx = Mathf.Clamp((heldMax > 0 ? heldMax : player.MaxHealth) / 2, 0, hearts.Length - 1);
        Vector3[] c = new Vector3[4];
        hearts[idx].rectTransform.GetWorldCorners(c);
        return (c[0] + c[2]) * 0.5f;
    }

    private void Refresh(bool animate)
    {
        if (player == null) return;

        int previous = lastHealth;
        int max = DisplayMax();
        lastHealth = player.Health;
        lastMax = max;

        int visible = max / 2;
        int shownHealth = holdMax ? Mathf.Min(lastHealth, max) : lastHealth;

        for (int i = 0; i < hearts.Length; i++)
        {
            if (hearts[i] == null) continue;

            // O objeto do próximo coração continua ativo (para termos o ponto de chegada),
            // mas fica invisível enquanto não cabe no máximo
            bool fits = i < visible;
            hearts[i].enabled = fits;

            int remainingNow = shownHealth - i * 2;
            hearts[i].sprite = remainingNow >= 2 ? full : remainingNow == 1 ? half : empty;

            if (!animate || !fits || previous < 0) continue;

            int before = Mathf.Clamp(previous - i * 2, 0, 2);
            int now = Mathf.Clamp(remainingNow, 0, 2);

            if (now < before) Play(i, flashColor, popScale, 0f);                          // perdeu
            else if (now > before) Play(i, healColor, healPopScale, i * healStagger);     // ganhou
        }
    }

    private void Play(int i, Color color, float scale, float delay)
    {
        if (routines[i] != null) StopCoroutine(routines[i]);
        routines[i] = StartCoroutine(FlashRoutine(hearts[i], i, color, scale, delay));
    }

    private IEnumerator FlashRoutine(Image img, int i, Color color, float scale, float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);

        for (int n = 0; n < flashes; n++)
        {
            img.color = color;
            img.transform.localScale = Vector3.one * scale;
            yield return new WaitForSeconds(flashTime);

            img.color = Color.white;
            img.transform.localScale = Vector3.one;
            yield return new WaitForSeconds(flashTime);
        }

        img.color = Color.white;
        img.transform.localScale = Vector3.one;
        routines[i] = null;
    }
}