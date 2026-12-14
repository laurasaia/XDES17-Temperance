using UnityEngine;

public class MirrorCheckpoint : MonoBehaviour
{
    [SerializeField] private Transform respawnPoint;   // onde o player renasce (vazio = o próprio espelho)

    public void Activate()
    {
        Checkpoint.SetPersistent((respawnPoint != null ? respawnPoint : transform).position);
        if (CameraShake.Instance != null) CameraShake.Instance.ShakeLight();
    }
}