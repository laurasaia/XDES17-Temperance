using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CardExit : MonoBehaviour
{
    [Header("Destino")]
    [SerializeField] private string nextScene = "FinalScene";
    [SerializeField] private string spawnIdInNextScene = "";

    [Header("Interação")]
    [SerializeField] private float interactRange = 1.5f;
    [SerializeField] private InteractPrompt prompt;

    [Header("Carta")]
    [SerializeField] private Sprite cardSprite;                       // sprite da carta (3/3)
    [SerializeField] private float cardScale = 1f;
    [SerializeField] private float flyTime = 1.2f;
    [SerializeField] private Vector2 targetOffset = new Vector2(0f, 1f);
    [SerializeField] private float holdAtTarget = 0.6f;
    [SerializeField] private GameObject effect;                       // opcional

    [Header("Som")]
    [SerializeField] private AudioClip whooshSfx;                     // opcional: durante o voo
    [SerializeField] private AudioClip snapSfx;                       // encaixe da carta
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;

    [Header("Saída")]
    [SerializeField] private CanvasGroup fade;                        // opcional, imagem preta
    [SerializeField] private float fadeTime = 1.5f;
    [SerializeField] private bool keepMusic = true;                   // true = a música continua na próxima cena
    [SerializeField] private float musicFadeOut = 2f;                 // só vale se Keep Music estiver desmarcado

    private PlayerInventory player;
    private bool used;

    void Start() => player = FindAnyObjectByType<PlayerInventory>();

    void Update()
    {
        if (used || player == null) return;
        if (Vector2.Distance(player.transform.position, transform.position) > interactRange) return;
        if (GameInput.InteractPressed) StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        used = true;
        if (prompt != null) prompt.Hide();

        Camera cam = Camera.main;
        Vector3 end = transform.position + (Vector3)targetOffset;

        if (cardSprite != null && CardHud.Instance != null && cam != null)
        {
            GameObject c = new GameObject("CardFx");
            var sr = c.AddComponent<SpriteRenderer>();
            sr.sprite = cardSprite;
            sr.sortingLayerName = "Player";
            sr.sortingOrder = 50;

            Vector3 s = CardHud.Instance.IconScreenPosition;
            s.z = Mathf.Abs(cam.transform.position.z - transform.position.z);
            Vector3 start = cam.ScreenToWorldPoint(s);

            CardHud.Instance.Consume();   // o ícone some da HUD e a carta não volta na próxima cena

            if (whooshSfx != null)
                AudioSource.PlayClipAtPoint(whooshSfx, cam.transform.position, sfxVolume);

            for (float t = 0f; t < flyTime; t += Time.deltaTime)
            {
                float k = t / flyTime;
                k = k * k * (3f - 2f * k);
                c.transform.position = Vector3.Lerp(start, end, k);
                c.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, cardScale, k);
                yield return null;
            }
            c.transform.position = end;

            if (snapSfx != null)
                AudioSource.PlayClipAtPoint(snapSfx, cam.transform.position, sfxVolume);
            if (effect != null) Instantiate(effect, end, Quaternion.identity);
            if (CameraShake.Instance != null) CameraShake.Instance.ShakeHeavy();

            yield return new WaitForSeconds(holdAtTarget);
        }

        if (!keepMusic && MusicManager.Instance != null)
            MusicManager.Instance.PlayTrack(null, musicFadeOut);

        if (fade != null)
        {
            for (float t = 0f; t < fadeTime; t += Time.deltaTime)
            {
                fade.alpha = Mathf.Lerp(0f, 1f, t / fadeTime);
                yield return null;
            }
            fade.alpha = 1f;
        }

        SpawnState.NextSpawnId = spawnIdInNextScene;
        SceneManager.LoadScene(nextScene);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactRange);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position + (Vector3)targetOffset, 0.15f);
    }
}