using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class MenuNavigator : MonoBehaviour
{
    [SerializeField] private Selectable firstSelected;   // a primeira carta (da esquerda)
    [SerializeField] private Selectable[] cards;         // as cartas, na ordem visual da esquerda para a direita

    void Start()
    {
        SetupNavigation();
        Select();
    }

    void Update()
    {
        if (EventSystem.current == null) return;
        if (EventSystem.current.currentSelectedGameObject != null) return;
        if (NavInput()) Select();
    }

    // Esquerda/direita andam uma carta por vez, com volta ao início/fim
    private void SetupNavigation()
    {
        if (cards == null || cards.Length == 0) return;

        for (int i = 0; i < cards.Length; i++)
        {
            if (cards[i] == null) continue;

            Navigation nav = new Navigation { mode = Navigation.Mode.Explicit };
            nav.selectOnLeft  = cards[i > 0 ? i - 1 : cards.Length - 1];
            nav.selectOnRight = cards[i < cards.Length - 1 ? i + 1 : 0];
            cards[i].navigation = nav;
        }
    }

    private void Select()
    {
        if (EventSystem.current == null) return;

        Selectable target = firstSelected;
        if (target == null && cards != null && cards.Length > 0) target = cards[0];
        if (target == null || !target.IsInteractable()) return;

        EventSystem.current.SetSelectedGameObject(target.gameObject);
    }

    private bool NavInput()
    {
#if ENABLE_INPUT_SYSTEM
        Gamepad g = Gamepad.current;
        if (g != null && (g.dpad.ReadValue().sqrMagnitude > 0.1f || g.leftStick.ReadValue().sqrMagnitude > 0.25f))
            return true;
        Keyboard k = Keyboard.current;
        return k != null && (k.leftArrowKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame ||
                             k.upArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame ||
                             k.aKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame);
#else
        return Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.5f || Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.5f;
#endif
    }
}