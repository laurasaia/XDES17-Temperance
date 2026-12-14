using UnityEngine;
using UnityEngine.Events;

public class Interactable : MonoBehaviour
{
    [SerializeField] private float range = 1.5f;
    [SerializeField] private InteractPrompt prompt;
    [SerializeField] private bool singleUse = false;
    public UnityEvent onInteract;

    private PlayerInventory player;
    private bool used;

    void Start() => player = FindAnyObjectByType<PlayerInventory>();

    void Update()
    {
        if (player == null || (singleUse && used)) return;
        if (Vector2.Distance(player.transform.position, transform.position) > range) return;

        if (GameInput.InteractPressed)
        {
            used = true;
            if (singleUse && prompt != null) prompt.Hide();
            onInteract.Invoke();
        }
    }
}