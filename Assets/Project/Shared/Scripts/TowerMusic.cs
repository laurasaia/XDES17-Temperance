using UnityEngine;

public class TowerMusic : MonoBehaviour
{
    [SerializeField] private AudioClip track;
    [SerializeField] private float delay = 0f;
    [SerializeField] private float fadeIn = 2f;

    void Start()
    {
        if (MusicManager.Instance != null && track != null)
            MusicManager.Instance.PlayTrack(track, 1f, delay, fadeIn);
    }
}