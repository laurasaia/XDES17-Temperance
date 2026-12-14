using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Checkpoint : MonoBehaviour
{
    // Um checkpoint comum por cena: sair e voltar não perde o da outra cena
    private static readonly Dictionary<string, Vector2> byScene = new Dictionary<string, Vector2>();

    public static bool HasCheckpoint => byScene.ContainsKey(SceneManager.GetActiveScene().name);
    public static Vector2 Current =>
        byScene.TryGetValue(SceneManager.GetActiveScene().name, out var p) ? p : Vector2.zero;

    // Checkpoint "forte": vale também depois da morte (um por cena também)
    private static readonly Dictionary<string, Vector2> persistentByScene = new Dictionary<string, Vector2>();

    public static bool PersistentValidHere => persistentByScene.ContainsKey(SceneManager.GetActiveScene().name);
    public static Vector2 Persistent =>
        persistentByScene.TryGetValue(SceneManager.GetActiveScene().name, out var p) ? p : Vector2.zero;

    [SerializeField] private bool setOnStart = false;
    [SerializeField] private bool persistAfterDeath = false;
    [SerializeField] private Vector2 respawnOffset = Vector2.zero;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic()
    {
        byScene.Clear();
        persistentByScene.Clear();
    }

    // Usado pelo espelho: grava checkpoint comum e forte na cena atual
    public static void SetPersistent(Vector2 pos)
    {
        string scene = SceneManager.GetActiveScene().name;
        byScene[scene] = pos;
        persistentByScene[scene] = pos;
    }

    void Start()
    {
        if (setOnStart) Set();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.isTrigger) return;
        if (other.GetComponentInParent<PlayerInventory>() != null) Set();
    }

    private void Set()
    {
        string scene = SceneManager.GetActiveScene().name;
        Vector2 pos = (Vector2)transform.position + respawnOffset;
        byScene[scene] = pos;
        if (persistAfterDeath) persistentByScene[scene] = pos;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = persistAfterDeath ? Color.yellow : Color.green;
        Gizmos.DrawWireSphere((Vector2)transform.position + respawnOffset, 0.3f);
    }
}