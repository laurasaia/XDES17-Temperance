using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StarCardPickup : MonoBehaviour
{
    [SerializeField] private float pickupRange = 1.5f;
    [SerializeField] private float flyTime = 0.8f;
    [SerializeField] private InteractPrompt prompt;
    [SerializeField] private float holdAfterPickup = 1f;
    [SerializeField] private bool healOnPickup = false;

    [Header("Flutuar")]
    [SerializeField] private float bobHeight = 0.1f;
    [SerializeField] private float bobSpeed = 2f;

    [Header("Bloqueio")]
    [SerializeField] private GameObject gateToOpen;

    [Header("Efeitos ao pegar")]
    [SerializeField] private bool playActIntro = true;      // desmarque na carta final
    [SerializeField] private AudioClip firstTrack;          // toca até o fim
    [SerializeField] private AudioClip finalTrack;          // música definitiva depois
    [SerializeField] private float musicSilence = 1f;       // pausa antes da faixa da carta

    [Header("Fim the devil")]
    [SerializeField] private string nextScene = "";         // vazio = não troca de cena
    [SerializeField] private float musicFadeOut = 3f;
    [SerializeField] private float waitBeforeScene = 3f;

    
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

            if (gateToOpen != null) gateToOpen.SetActive(false);

            transform.position = Vector3.Lerp(start, target, k);
            transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.5f, k);
            yield return null;
        }

        if (CardHud.Instance != null) CardHud.Instance.Show();
        if (healOnPickup)
        {
            var hp = FindAnyObjectByType<PlayerHealth>();
            if (hp != null) hp.FullHeal();
        }
        if (CameraShake.Instance != null) CameraShake.Instance.ShakeLight();
        GetComponent<SpriteRenderer>().enabled = false;

        // Música: primeira faixa até o fim, depois a definitiva
        if (MusicManager.Instance != null && firstTrack != null)
            MusicManager.Instance.PlaySequence(firstTrack, finalTrack, 1.5f, musicSilence, 2f);

        yield return new WaitForSeconds(holdAfterPickup);

        if (playActIntro && ActIntroOverlay.Instance != null)
            yield return ActIntroOverlay.Instance.Play();

        // Fim de fase: música some com fade e carrega a próxima cena
        if (!string.IsNullOrEmpty(nextScene))
        {
            if (MusicManager.Instance != null) MusicManager.Instance.PlayTrack(null, musicFadeOut);
            yield return new WaitForSeconds(waitBeforeScene);
            SceneManager.LoadScene(nextScene);
            yield break;
        }

        gameObject.SetActive(false);
    }
}