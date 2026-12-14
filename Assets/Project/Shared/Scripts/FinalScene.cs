using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class FinalScene : MonoBehaviour
{
    [Header("Fade de entrada")]
    [SerializeField] private CanvasGroup introFade;      // imagem preta em tela cheia (Alpha 1 no início)
    [SerializeField] private float introFadeTime = 2f;
    [SerializeField] private float introHold = 0.5f;     // tempo todo preto antes de clarear

    [Header("Fade entre as fases 1 e 2")]
    [SerializeField] private float phaseFadeTime = 1.5f;
    [SerializeField] private float phaseHold = 0.5f;     // tempo todo preto na troca

    [Header("Fase 1 (imagens + texto central)")]
    [SerializeField] private GameObject phase1Group;
    [SerializeField] private float phase1Duration = 30f;

    [Header("Transição (antes da fase 2)")]
    [SerializeField] private Image leftImage;
    [SerializeField] private Image rightImage;
    [SerializeField] private Sprite rightNewSprite;
    [SerializeField] private float fadeDuration = 1.5f;
    [SerializeField] private float holdAfterFade = 1f;

    [Header("Fase 2 (conteúdo rolando)")]
    [SerializeField] private GameObject phase2Group;
    [SerializeField] private RectTransform scrollContent;   // container com todos os textos e imagens
    [SerializeField] private float scrollSpeed = 80f;
    [SerializeField] private bool scrollDown = false;
    [SerializeField] private float startGap = 200f;         // quanto do conteúdo já está dentro da tela no início (0 = totalmente fora)

    [Header("Depois do texto")]
    [SerializeField] private string sceneAfter = "";
    [SerializeField] private float waitBeforeLoad = 2f;

    [SerializeField] private float revealDuration = 2.5f;
    [SerializeField] private Color rightNewColor = Color.white;

    void Start()
    {
        phase1Group.SetActive(true);
        phase2Group.SetActive(false);
        if (introFade != null) introFade.alpha = 1f;
        StartCoroutine(Sequence());
    }

    private IEnumerator Sequence()
    {
        // Fade de entrada: preto -> cena
        if (introFade != null)
        {
            yield return new WaitForSeconds(introHold);
            yield return FadeGroup(introFade, 1f, 0f, introFadeTime);
        }

        yield return new WaitForSeconds(phase1Duration);

        // Os dois fades acontecem ao mesmo tempo
        Coroutine leftFade = StartCoroutine(FadeImage(leftImage, 1f, 0f, fadeDuration));
        yield return StartCoroutine(SwapRightSprite());
        yield return leftFade;

        yield return new WaitForSeconds(holdAfterFade);

        // Escurece, troca de fase no preto e clareia
        if (introFade != null)
        {
            yield return FadeGroup(introFade, 0f, 1f, phaseFadeTime);
            phase1Group.SetActive(false);
            phase2Group.SetActive(true);     // ativa primeiro, para o canvas existir
            PrepareScroll();                 // posiciona o conteúdo ainda no preto
            yield return null;
            yield return new WaitForSeconds(phaseHold);
            StartCoroutine(FadeGroup(introFade, 1f, 0f, phaseFadeTime));
        }
        else
        {
            phase1Group.SetActive(false);
            phase2Group.SetActive(true);
            PrepareScroll();
        }

        yield return ScrollContent();

        if (!string.IsNullOrEmpty(sceneAfter))
        {
            yield return new WaitForSeconds(waitBeforeLoad);
            SceneManager.LoadScene(sceneAfter);
        }
    }

    private IEnumerator FadeGroup(CanvasGroup g, float from, float to, float duration)
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            g.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        g.alpha = to;
    }

    private IEnumerator SwapRightSprite()
    {
        if (rightNewSprite == null) yield break;

        Image overlay = Instantiate(rightImage, rightImage.transform.parent, false);
        overlay.name = "RightReveal_Temp";
        overlay.transform.SetSiblingIndex(rightImage.transform.GetSiblingIndex() + 1);
        overlay.sprite = rightNewSprite;

        Color startColor = rightImage.color;
        Color targetColor = rightNewColor;

        float t = 0f;
        while (t < revealDuration)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / revealDuration);

            Color c = Color.Lerp(startColor, targetColor, k);
            c.a = k;
            overlay.color = c;

            yield return null;
        }

        rightImage.sprite = rightNewSprite;
        rightImage.color = rightNewColor;
        Destroy(overlay.gameObject);
    }

    private IEnumerator FadeImage(Image img, float from, float to, float duration)
    {
        Color c = img.color;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(from, to, t / duration);
            img.color = c;
            yield return null;
        }

        c.a = to;
        img.color = c;
    }

    private RectTransform CanvasRect()
    {
        Canvas c = scrollContent.GetComponentInParent<Canvas>();
        if (c != null) c = c.rootCanvas;
        return c != null ? (RectTransform)c.transform : null;
    }

    // Posiciona o container perto da borda da tela, com startGap já visível
    private void PrepareScroll()
    {
        if (scrollContent == null)
        {
            Debug.LogError("FinalScene: Scroll Content não está ligado no Inspector.");
            return;
        }
        RectTransform canvasRect = CanvasRect();
        if (canvasRect == null)
        {
            Debug.LogError("FinalScene: o Scroll Content não está dentro de um Canvas.");
            return;
        }

        scrollContent.anchorMin = scrollContent.anchorMax = new Vector2(0.5f, 0.5f);
        scrollContent.pivot = new Vector2(0.5f, 0.5f);

        LayoutRebuilder.ForceRebuildLayoutImmediate(scrollContent);
        float h = scrollContent.rect.height;

        float screenHalf = canvasRect.rect.height / 2f;
        float halfContent = h / 2f;
        float startY = scrollDown
            ? screenHalf + halfContent - startGap     // base do conteúdo logo acima da borda superior
            : -screenHalf - halfContent + startGap;   // topo do conteúdo logo abaixo da borda inferior
        scrollContent.anchoredPosition = new Vector2(0f, startY);
    }

    private IEnumerator ScrollContent()
    {
        if (scrollContent == null) yield break;
        RectTransform canvasRect = CanvasRect();
        if (canvasRect == null) yield break;

        float h = scrollContent.rect.height;
        float limit = canvasRect.rect.height / 2f + h / 2f;
        float endY = scrollDown ? -limit : limit;
        float dir = scrollDown ? -1f : 1f;
        float y = scrollContent.anchoredPosition.y;

        while ((scrollDown && y > endY) || (!scrollDown && y < endY))
        {
            y += dir * scrollSpeed * Time.deltaTime;
            scrollContent.anchoredPosition = new Vector2(0f, y);
            yield return null;
        }
    }
}