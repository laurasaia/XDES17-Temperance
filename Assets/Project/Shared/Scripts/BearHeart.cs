using System.Collections;
using UnityEngine;

public class BearHeart : MonoBehaviour
{
    [SerializeField] private Sprite heartSprite;
    [SerializeField] private Vector3 spawnOffset = new Vector3(0f, 1.2f, 0f);
    [SerializeField] private float riseTime = 0.5f;
    [SerializeField] private float flyTime = 0.9f;
    [SerializeField] private float scale = 1f;

    private static bool given;   // um coração por sessão

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() => given = false;

    public void Give()
    {
        if (given) return;
        given = true;
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        var hp = FindAnyObjectByType<PlayerHealth>();
        var hud = HealthHud.Instance;
        Camera cam = Camera.main;
        if (hp == null) yield break;

        // HUD segura o máximo antigo até o coração chegar
        if (hud != null) hud.HoldCurrentMax();

        // Sprite do coração no mundo
        var go = new GameObject("FlyingHeart");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = heartSprite;
        sr.sortingLayerName = "UI";
        sr.sortingOrder = 200;
        go.transform.position = transform.position + spawnOffset;
        go.transform.localScale = Vector3.one * scale;

        // Sobe um pouco
        Vector3 start = go.transform.position;
        Vector3 up = start + Vector3.up * 0.6f;
        for (float t = 0; t < riseTime; t += Time.deltaTime)
        {
            go.transform.position = Vector3.Lerp(start, up, t / riseTime);
            yield return null;
        }

        // Voa até o próximo coração da HUD
        Vector3 from = go.transform.position;
        for (float t = 0; t < flyTime; t += Time.deltaTime)
        {
            float k = t / flyTime;
            k = k * k * (3f - 2f * k);

            Vector3 target = from;
            if (hud != null && cam != null)
            {
                Vector3 screen = hud.NextHeartScreenPosition();
                screen.z = Mathf.Abs(cam.transform.position.z - from.z);
                target = cam.ScreenToWorldPoint(screen);
            }

            go.transform.position = Vector3.Lerp(from, target, k);
            go.transform.localScale = Vector3.one * Mathf.Lerp(scale, scale * 0.6f, k);
            yield return null;
        }

        Destroy(go);

        // Chegou: aumenta o máximo, cura tudo e libera a HUD
        hp.AddHeart();
        if (hud != null) hud.ReleaseMax();
        if (CameraShake.Instance != null) CameraShake.Instance.ShakeLight();
    }
}