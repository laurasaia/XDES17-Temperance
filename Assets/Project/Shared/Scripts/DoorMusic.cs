using UnityEngine;

public class DoorMusic : MonoBehaviour
{
    [SerializeField] private AudioClip track;        // vazio = silêncio
    [SerializeField] private float delay = 0f;
    [SerializeField] private float fadeIn = 2f;
    [SerializeField] private float fadeOut = 1.5f;

    void Start()
    {
        if (MusicManager.Instance == null) return;
        MusicManager.Instance.PlayTrack(track, fadeOut, delay, fadeIn);
    }
}