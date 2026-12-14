using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class MenuNavigator : MonoBehaviour
{
    [SerializeField] private Selectable firstSelected;   // a primeira carta (da esquerda)

    void Start() => Select();

    void Update()
    {
        if (EventSystem.current == null) return;
        if (EventSystem.current.currentSelectedGameObject != null) return;
        if (NavInput()) Select();
    }

    private void Select()
    {
        if (EventSystem.current == null) return;
        Selectable target = firstSelected;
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