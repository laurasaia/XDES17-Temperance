using UnityEngine;

public class MusicTrigger : MonoBehaviour
{
    [SerializeField] private AudioClip track;
    [SerializeField] private float fadeOut = 1.5f;
    [SerializeField] private float silence = 3f;
    [SerializeField] private float fadeIn = 2f;

    private bool triggered;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (triggered || other.isTrigger) return;
        if (other.GetComponentInParent<PlayerInventory>() == null) return;

        triggered = true;
        if (MusicManager.Instance != null)
            MusicManager.Instance.PlayTrack(track, fadeOut, silence, fadeIn);
    }
}