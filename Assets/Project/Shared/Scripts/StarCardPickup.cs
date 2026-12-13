using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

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
    [SerializeField] private bool healOnPickup = false;
    [SerializeField] private AudioClip firstTrack;
    [SerializeField] private AudioClip finalTrack;
    [SerializeField] private float musicSilence = 1f;
    [SerializeField] private float firstTrackMaxTime = 10f; // 0 = toca a faixa inteira

    [Header("Bloqueio")]
    [SerializeField] private GameObject gateToOpen;         // parede que some depois do ActIntro

    [Header("Paredes da ilha")]
    [SerializeField] private GameObject[] wallsToClose;     // ativadas ao pegar a carta

    [Header("Fim de fase")]
    [SerializeField] private string nextScene = "";         // vazio = não troca de cena
    [SerializeField] private float musicFadeOut = 3f;
    [SerializeField] private float waitBeforeScene = 3f;

    [Header("Persistência")]
    [SerializeField] private string cardId = "";            // ex.: "moon1" (vazio = não persiste)

    private static readonly HashSet<string> collectedIds = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() => collectedIds.Clear();

    private PlayerInventory player;
    private bool collected;
    private Vector3 basePos;

    void Start()
    {
        // Já coletada nesta sessão: não reaparece, portão aberto, sem ActIntro
        if (!string.IsNullOrEmpty(cardId) && collectedIds.Contains(cardId))
        {
            if (gateToOpen != null) gateToOpen.SetActive(false);
            gameObject.SetActive(false);
            return;
        }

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
        if (!string.IsNullOrEmpty(cardId)) collectedIds.Add(cardId);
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

        // Fecha a ilha: o player não consegue voltar ao parkour
        if (wallsToClose != null)
            foreach (var w in wallsToClose)
                if (w != null) w.SetActive(true);
                
        if (healOnPickup)
        {
            var hp = FindAnyObjectByType<PlayerHealth>();
            if (hp != null) hp.FullHeal();
        }

        // Música: primeira faixa (limitada por firstTrackMaxTime), depois a definitiva
        if (MusicManager.Instance != null && firstTrack != null)
            MusicManager.Instance.PlaySequence(firstTrack, finalTrack, 1.5f, musicSilence, 2f, firstTrackMaxTime);

        yield return new WaitForSeconds(holdAfterPickup);

        if (playActIntro && ActIntroOverlay.Instance != null)
            yield return ActIntroOverlay.Instance.Play();

        // Portão só abre depois do ActIntro
        if (gateToOpen != null) gateToOpen.SetActive(false);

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