using UnityEngine;

public class PlayerSpawner : MonoBehaviour
{
    void Start()
    {
        var player = FindAnyObjectByType<PlayerInventory>();
        if (player == null) return;

        SpawnPoint target = null;
        foreach (var sp in FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None))
        {
            if (sp.id == SpawnState.NextSpawnId) { target = sp; break; }
            if (sp.isDefault && target == null) target = sp;
        }

        Vector3? pos = null;
        if (target != null) pos = target.transform.position;

        // Checkpoint forte (ilha do boss): vale após a morte, na mesma cena
        if (Checkpoint.PersistentValidHere)
            pos = Checkpoint.Persistent;

        if (pos.HasValue)
        {
            player.transform.position = pos.Value;
            var rb = player.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;
        }

        SpawnState.NextSpawnId = "";
    }
}