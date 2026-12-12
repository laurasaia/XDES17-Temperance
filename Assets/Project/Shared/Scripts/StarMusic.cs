using UnityEngine;

public class SceneMusic : MonoBehaviour
{
    [SerializeField] private AudioClip track;
    [SerializeField] private float delay = 1f;     // silêncio antes de começar
    [SerializeField] private float fadeIn = 3f;

    void Start()
    {
        if (MusicManager.Instance != null && track != null)
            MusicManager.Instance.PlayTrack(track, 1f, delay, fadeIn);
    }
}