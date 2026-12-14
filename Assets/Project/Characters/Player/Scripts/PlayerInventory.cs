using System;
using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    private static bool hasKey;         // tem a chave agora
    private static bool keyCollected;   // já pegou a chave nesta "vida" (continua true depois de usar)

    public bool HasKey => hasKey;
    public static bool KeyCollected => keyCollected;
    public static event Action<bool> OnKeyChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic()
    {
        hasKey = false;
        keyCollected = false;
        OnKeyChanged = null;
    }

    void Start() => OnKeyChanged?.Invoke(hasKey);

    public void GiveKey() { hasKey = true; keyCollected = true; OnKeyChanged?.Invoke(true); }
    public void UseKey()  { hasKey = false; OnKeyChanged?.Invoke(false); }

    // Chamado ao morrer: perde a chave e o mímico revive
    public static void ResetKey()
    {
        hasKey = false;
        keyCollected = false;
        OnKeyChanged?.Invoke(false);
    }
}