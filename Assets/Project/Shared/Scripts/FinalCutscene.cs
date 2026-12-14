using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public class FinalCutscene : MonoBehaviour
{
    [Header("Lua")]
    [SerializeField] private SpriteRenderer moonRed;      // lua vermelha sobreposta (Alpha 0)
    [SerializeField] private float moonFadeTime = 6f;

    [Header("Luzes (Global + Spots)")]
    [SerializeField] private Light2D[] lights;
    [SerializeField] private Color redLightColor = new Color(1f, 0.15f, 0.1f);

    [Header("Tremor e saída")]
    [SerializeField] private float timeToLeave = 17f;
    [SerializeField] private string nextScene = "Intro Diabo";

    [Header("Tremor pela música")]
    [SerializeField] private Unity.Cinemachine.CinemachineImpulseSource impulse; // o do Player
    [SerializeField] private float minForce = 0.03f;
    [SerializeField] private float maxForce = 0.6f;
    [SerializeField] private float loudnessScale = 6f;   // sensibilidade
    [SerializeField] private float shakeInterval = 0.08f; // tremor frequente
    [SerializeField, Range(0f, 1f)] private float verticalAmount = 0.25f; // 0 = só horizontal

    [Header("Vibração do controle")]
    [SerializeField] private bool rumbleEnabled = true;
    [SerializeField] private float rumbleScale = 1.2f;   // multiplica a força do tremor

    void OnEnable()  => MusicManager.OnSequenceFinalStarted += Begin;
    void OnDisable() => MusicManager.OnSequenceFinalStarted -= Begin;

    private void Begin()
    {
        StartCoroutine(MoonTransition());
        StartCoroutine(Run());
    }

    // Lua branca -> vermelha e todas as luzes acompanhando
    private IEnumerator MoonTransition()
    {
        Color[] startColors = new Color[lights.Length];
        for (int i = 0; i < lights.Length; i++)
            startColors[i] = lights[i] != null ? lights[i].color : Color.white;

        for (float t = 0; t < moonFadeTime; t += Time.deltaTime)
        {
            float k = t / moonFadeTime;

            if (moonRed != null)
            {
                Color c = moonRed.color; c.a = k; moonRed.color = c;
            }
            for (int i = 0; i < lights.Length; i++)
                if (lights[i] != null)
                    lights[i].color = Color.Lerp(startColors[i], redLightColor, k);

            yield return null;
        }

        if (moonRed != null) { Color c = moonRed.color; c.a = 1f; moonRed.color = c; }
        for (int i = 0; i < lights.Length; i++)
            if (lights[i] != null) lights[i].color = redLightColor;
    }

    private IEnumerator Run()
    {
        float t = 0f, nextShake = 0f;
        while (t < timeToLeave)
        {
            float progress = t / timeToLeave;                       // 0 -> 1
            float loud = MusicManager.Instance != null ? MusicManager.Instance.CurrentLoudness : 0f;
            float intensity = Mathf.Clamp01(loud * loudnessScale);
            // cresce com o tempo e com a música
            float force = Mathf.Lerp(minForce, maxForce, Mathf.Clamp01(intensity * 0.7f + progress * 0.5f));

            if (Time.time >= nextShake)
            {
                if (impulse != null)
                {
                    float dirX = Random.value < 0.5f ? -1f : 1f;
                    Vector3 v = new Vector3(dirX, Random.Range(-1f, 1f) * verticalAmount, 0f) * force;
                    impulse.GenerateImpulse(v);
                }

                // Controle vibra junto, na mesma força
                if (rumbleEnabled && Rumble.Instance != null)
                {
                    float k = Mathf.Clamp01(Mathf.InverseLerp(minForce, maxForce, force) * rumbleScale);
                    Rumble.Instance.Play(k * 0.8f, k, shakeInterval * 1.5f);
                }

                nextShake = Time.time + shakeInterval;
            }
            t += Time.deltaTime;
            yield return null;
        }

        if (Rumble.Instance != null) Rumble.Instance.Stop();
        SpawnState.NextSpawnId = "";
        SceneManager.LoadScene(nextScene);
    }
}