using UnityEngine;

public class CheckpointManager : MonoBehaviour
{
    public static CheckpointManager Instance { get; private set; }

    [SerializeField] private Transform player;
    [SerializeField] private Transform startPoint;

    private Vector3 lastCheckpoint;

    void Awake()
    {
        Instance = this;
        lastCheckpoint = startPoint != null ? startPoint.position : player.position;
    }

    // Chamado pelo Checkpoint quando o jogador encosta nele
    public void SetCheckpoint(Vector3 position)
    {
        lastCheckpoint = position;
    }

    // Chamado pelo botão do menu
    public void RespawnAtCheckpoint()
    {
        player.position = lastCheckpoint;

        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero; // em Unity antiga: rb.velocity
    }
}