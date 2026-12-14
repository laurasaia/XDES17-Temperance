using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(AudioSource))]
public class CardHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private float hoverScaleMultiplier = 1.15f;
    [SerializeField] private float hoverLift = 40f;

    [Header("Som")]
    [SerializeField] private AudioClip hoverSound;
    [SerializeField, Range(0f, 1f)] private float hoverVolume = 1f;

    private RectTransform rect;
    private AudioSource audioSource;
    private Vector2 originalPos;
    private Vector3 originalScale;
    private bool hovered;

    void Awake()
    {
        rect = (RectTransform)transform;
        originalPos = rect.anchoredPosition;
        originalScale = rect.localScale;

        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
    }

    // Mouse: assume o foco, então a carta selecionada antes abaixa sozinha
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!enabled) return;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(gameObject);
        HoverOn();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HoverOff();
        if (EventSystem.current != null &&
            EventSystem.current.currentSelectedGameObject == gameObject)
            EventSystem.current.SetSelectedGameObject(null);
    }

    // Controle / teclado
    public void OnSelect(BaseEventData eventData) => HoverOn();
    public void OnDeselect(BaseEventData eventData) => HoverOff();

    private void HoverOn()
    {
        if (!enabled || hovered) return;
        hovered = true;

        if (hoverSound != null)
            audioSource.PlayOneShot(hoverSound, hoverVolume);

        originalPos = rect.anchoredPosition;
        originalScale = rect.localScale;

        rect.localScale = originalScale * Mathf.Max(1f, hoverScaleMultiplier);
        rect.anchoredPosition = originalPos + Vector2.up * hoverLift;
    }

    private void HoverOff()
    {
        if (!enabled || !hovered) return;
        hovered = false;

        rect.localScale = originalScale;
        rect.anchoredPosition = originalPos;
    }
}