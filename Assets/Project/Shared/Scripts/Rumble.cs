using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class Rumble : MonoBehaviour
{
    public static Rumble Instance { get; private set; }

    [SerializeField] private bool enabledRumble = true;
    private Coroutine routine;

    // Cria o Rumble sozinho em qualquer cena, sem precisar de objeto na Hierarchy
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (Instance != null) return;
        var go = new GameObject("Rumble");
        go.AddComponent<Rumble>();   // o Awake cuida do DontDestroyOnLoad
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void Play(float low, float high, float duration)
    {
        if (!enabledRumble || Gamepad.current == null) return;
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Run(low, high, duration));
    }

    private IEnumerator Run(float low, float high, float duration)
    {
        Gamepad.current.SetMotorSpeeds(low, high);
        yield return new WaitForSecondsRealtime(duration);
        Stop();
    }

    public void Stop()
    {
        Gamepad.current?.SetMotorSpeeds(0f, 0f);
        routine = null;
    }

    void OnDisable() => Stop();
    void OnApplicationQuit() => Stop();
}