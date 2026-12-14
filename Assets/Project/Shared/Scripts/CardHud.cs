using UnityEngine;
using UnityEngine.UI;

public class CardHud : MonoBehaviour
{
    public static CardHud Instance { get; private set; }

    [SerializeField] private Image cardIcon;
    [SerializeField] private Sprite[] stages;        // [0] = 1/3, [1] = 2/3, [2] = 3/3
    [SerializeField] private Vector2[] stageSizes;   // mesmo tamanho de Stages; (0,0) = usa o tamanho padrão

    private static int collected;                    // sobrevive à troca de cena
    private Vector2 defaultSize;

    // Centro do retângulo do ícone, independente do pivô
    public Vector3 IconScreenPosition
    {
        get
        {
            Vector3[] c = new Vector3[4];
            cardIcon.rectTransform.GetWorldCorners(c);
            return (c[0] + c[2]) * 0.5f;
        }
    }

    public static int Collected => collected;

    void Awake()
    {
        Instance = this;
        defaultSize = cardIcon.rectTransform.sizeDelta;
        Apply();
    }

    // Chamado quando a carta chega na HUD
    public void Show()
    {
        collected++;
        Apply();
    }

    // Esconde só o ícone (a contagem continua), ex.: enquanto a carta voa para fora da HUD
    public void Hide()
    {
        cardIcon.enabled = false;
    }

    // Entrega definitiva: zera a contagem e some da HUD
    public void Consume()
    {
        collected = 0;
        cardIcon.enabled = false;
    }

    private void Apply()
    {
        cardIcon.enabled = collected > 0;
        if (collected <= 0 || stages == null || stages.Length == 0) return;

        int i = Mathf.Clamp(collected - 1, 0, stages.Length - 1);
        cardIcon.sprite = stages[i];

        Vector2 size = (stageSizes != null && i < stageSizes.Length && stageSizes[i] != Vector2.zero)
            ? stageSizes[i] : defaultSize;
        cardIcon.rectTransform.sizeDelta = size;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() => collected = 0;
}