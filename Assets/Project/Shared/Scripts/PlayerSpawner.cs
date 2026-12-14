using UnityEngine;

public class PlayerSpawner : MonoBehaviour
{
    void Start()
    {
        var player = FindAnyObjectByType<PlayerInventory>();
        if (player == null) return;

        // Veio de uma porta? (a porta deixou um id)
        bool cameFromDoor = !string.IsNullOrEmpty(SpawnState.NextSpawnId);

        SpawnPoint target = null;
        foreach (var sp in FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None))
        {
            if (sp.id == SpawnState.NextSpawnId) { target = sp; break; }
            if (sp.isDefault && target == null) target = sp;
        }

        Vector3? pos = null;
        if (target != null) pos = target.transform.position;

        // Checkpoint forte (espelho/ilha): só após morte ou início, nunca ao chegar por porta
        if (!cameFromDoor && Checkpoint.PersistentValidHere)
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