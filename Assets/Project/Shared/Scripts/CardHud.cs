using UnityEngine;
using UnityEngine.UI;

public class CardHud : MonoBehaviour
{
    public static CardHud Instance { get; private set; }

    [SerializeField] private Image cardIcon;
    [SerializeField] private Sprite[] stages;   // [0] = 1/3, [1] = 2/3, [2] = 3/3 (opcional)

    private static int collected;               // sobrevive à troca de cena

    public Vector3 IconScreenPosition => cardIcon.transform.position;

    void Awake()
    {
        Instance = this;
        Apply();                                // mostra o estágio atual ao entrar na cena
    }

    // Chamado quando a carta chega na HUD
    public void Show()
    {
        collected++;
        Apply();
    }

    private void Apply()
    {
        cardIcon.enabled = collected > 0;
        if (collected > 0 && stages != null && stages.Length > 0)
            cardIcon.sprite = stages[Mathf.Clamp(collected - 1, 0, stages.Length - 1)];
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() => collected = 0;
}