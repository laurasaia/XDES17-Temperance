using System.Collections;
using UnityEngine;

public class StarCardPickup : MonoBehaviour
{
    [SerializeField] private float pickupRange = 1.5f;
    [SerializeField] private float flyTime = 0.8f;
    [SerializeField] private InteractPrompt prompt;
    [SerializeField] private float holdAfterPickup = 1f;

    [Header("Flutuar")]
    [SerializeField] private float bobHeight = 0.1f;
    [SerializeField] private float bobSpeed = 2f;

    [Header("Efeitos ao pegar")]
    [SerializeField] private bool playActIntro = true;      // desmarque na carta final
    [SerializeField] private AudioClip firstTrack;          // toca por firstDuration
    [SerializeField] private AudioClip finalTrack;          // música definitiva depois

    [SerializeField] private float musicSilence = 1f;   // pausa antes da faixa da carta

    private PlayerInventory player;
    private bool collected;
    private Vector3 basePos;

    void Start()
    {
        player = FindAnyObjectByType<PlayerInventory>();
        basePos = transform.position;
    }

    void Update()
    {
        if (collected) return;

        transform.position = basePos + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);

        if (player == null) return;
        if (Vector2.Distance(player.transform.position, basePos) > pickupRange) return;

        if (GameInput.InteractPressed)
            StartCoroutine(CollectRoutine());
    }

    private IEnumerator CollectRoutine()
    {
        collected = true;
        if (prompt != null) prompt.Hide();

        Camera cam = Camera.main;
        Vector3 start = transform.position;

        float t = 0f;
        while (t < flyTime)
        {
            t += Time.deltaTime;
            float k = t / flyTime;
            k = k * k * (3f - 2f * k);

            Vector3 target = start;
            if (CardHud.Instance != null && cam != null)
            {
                Vector3 screen = CardHud.Instance.IconScreenPosition;
                screen.z = Mathf.Abs(cam.transform.position.z - start.z);
                target = cam.ScreenToWorldPoint(screen);
            }

            transform.position = Vector3.Lerp(start, target, k);
            transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.5f, k);
            yield return null;
        }

        if (CardHud.Instance != null) CardHud.Instance.Show();
        if (CameraShake.Instance != null) CameraShake.Instance.ShakeLight();
        GetComponent<SpriteRenderer>().enabled = false;

        // Música: primeira faixa até o fim, depois a definitiva
        if (MusicManager.Instance != null && firstTrack != null)
            MusicManager.Instance.PlaySequence(firstTrack, finalTrack, 1.5f, musicSilence, 2f);

        yield return new WaitForSeconds(holdAfterPickup);

        if (playActIntro && ActIntroOverlay.Instance != null)
            yield return ActIntroOverlay.Instance.Play();

        gameObject.SetActive(false);
    }
}