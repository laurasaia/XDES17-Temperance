using UnityEngine;
using UnityEngine.SceneManagement;

public class Checkpoint : MonoBehaviour
{
    public static Vector2 Current { get; private set; }
    public static bool HasCheckpoint { get; private set; }

    // Checkpoint "forte": vale também depois da morte
    public static Vector2 Persistent { get; private set; }
    public static bool HasPersistent { get; private set; }
    private static string persistentScene;

    public static bool PersistentValidHere =>
        HasPersistent && persistentScene == SceneManager.GetActiveScene().name;

    [SerializeField] private bool setOnStart = false;
    [SerializeField] private bool persistAfterDeath = false;
    [SerializeField] private Vector2 respawnOffset = Vector2.zero;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic()
    {
        HasCheckpoint = false;
        HasPersistent = false;
        persistentScene = null;
    }

    // Usado pelo espelho: grava checkpoint comum e forte
    public static void SetPersistent(Vector2 pos)
    {
        Current = pos;
        HasCheckpoint = true;
        Persistent = pos;
        HasPersistent = true;
        persistentScene = SceneManager.GetActiveScene().name;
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
        Current = (Vector2)transform.position + respawnOffset;
        HasCheckpoint = true;

        if (persistAfterDeath)
        {
            Persistent = Current;
            HasPersistent = true;
            persistentScene = SceneManager.GetActiveScene().name;
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.color = persistAfterDeath ? Color.yellow : Color.green;
        Gizmos.DrawWireSphere((Vector2)transform.position + respawnOffset, 0.3f);
    }
}