using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[RequireComponent(typeof(AudioSource))]
public class MenuCard : MonoBehaviour
{
    [SerializeField] private Sprite frontSprite;
    [SerializeField] private string cardName;
    [SerializeField] private float selectedScaleMultiplier = 1.3f;
    [SerializeField] private bool disableOtherCards = true;
    [SerializeField] private GameObject playButton;

    [Header("Som")]
    [SerializeField] private AudioClip clickSound;
    [SerializeField, Range(0f, 1f)] private float clickVolume = 1f;

    private Image image;
    private Button button;
    private CardHover hover;
    private AudioSource audioSource;
    private bool revealed;

    public bool IsRevealed => revealed;

    void Awake()
    {
        image = GetComponent<Image>();
        button = GetComponent<Button>();
        hover = GetComponent<CardHover>();

        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;

        button.onClick.AddListener(OnClick);
    }

    void OnClick()
    {
        if (revealed) return;
        revealed = true;

        if (clickSound != null)
            audioSource.PlayOneShot(clickSound, clickVolume);

        image.sprite = frontSprite;

        if (hover != null) hover.enabled = false;

        transform.SetAsLastSibling();

        RectTransform rect = (RectTransform)transform;
        rect.localScale = rect.localScale * selectedScaleMultiplier;

        if (disableOtherCards) DisableOtherCards();

        if (playButton != null)
        {
            playButton.SetActive(true);
            Button playBtn = playButton.GetComponentInChildren<Button>();
            if (playBtn != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(playBtn.gameObject);
        }

        Debug.Log("Carta revelada: " + cardName);
    }

    // Espera um frame para o botão já estar ativo antes de selecioná-lo
    private IEnumerator SelectNextFrame(GameObject target)
    {
        yield return null;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(target);
    }

    private void DisableOtherCards()
    {
        foreach (Transform sibling in transform.parent)
        {
            if (sibling == transform) continue;

            Button otherButton = sibling.GetComponent<Button>();
            if (otherButton != null) otherButton.interactable = false;

            CardHover otherHover = sibling.GetComponent<CardHover>();
            if (otherHover != null) otherHover.enabled = false;
        }
    }
}