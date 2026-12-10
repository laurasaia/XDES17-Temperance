using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class HealthHud : MonoBehaviour
{
    [SerializeField] private Image[] hearts;     // da esquerda para a direita
    [SerializeField] private Sprite full;
    [SerializeField] private Sprite half;
    [SerializeField] private Sprite empty;

    [Header("Piscada ao perder vida")]
    [SerializeField] private Color flashColor = Color.white;
    [SerializeField] private float flashTime = 0.1f;
    [SerializeField] private int flashes = 3;
    [SerializeField] private float popScale = 1.25f;

    private PlayerHealth player;
    private int lastHealth = -1;
    private Coroutine[] routines;

    void Start()
    {
        player = FindAnyObjectByType<PlayerHealth>();
        routines = new Coroutine[hearts.Length];
        Refresh(false);
    }

    void Update()
    {
        if (player == null) return;
        if (player.Health != lastHealth) Refresh(true);
    }

    private void Refresh(bool animate)
    {
        if (player == null) return;

        int previous = lastHealth;
        lastHealth = player.Health;

        for (int i = 0; i < hearts.Length; i++)
        {
            if (hearts[i] == null) continue;

            int remainingNow = lastHealth - i * 2;
            Sprite s = remainingNow >= 2 ? full : remainingNow == 1 ? half : empty;
            hearts[i].sprite = s;

            // Piscar só os corações que perderam algo
            if (animate && previous >= 0 && lastHealth < previous)
            {
                int remainingBefore = previous - i * 2;
                int before = Mathf.Clamp(remainingBefore, 0, 2);
                int now = Mathf.Clamp(remainingNow, 0, 2);
                if (now < before) Flash(i);
            }
        }
    }

    private void Flash(int i)
    {
        if (routines[i] != null) StopCoroutine(routines[i]);
        routines[i] = StartCoroutine(FlashRoutine(hearts[i], i));
    }

    private IEnumerator FlashRoutine(Image img, int i)
    {
        Color original = Color.white;
        Vector3 baseScale = Vector3.one;

        for (int n = 0; n < flashes; n++)
        {
            img.color = flashColor;
            img.transform.localScale = baseScale * popScale;
            yield return new WaitForSeconds(flashTime);

            img.color = original;
            img.transform.localScale = baseScale;
            yield return new WaitForSeconds(flashTime);
        }

        img.color = original;
        img.transform.localScale = baseScale;
        routines[i] = null;
    }
}