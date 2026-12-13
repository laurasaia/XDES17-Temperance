using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance { get; private set; }

    // Disparado no instante em que a faixa final de PlaySequence começa a tocar
    public static event Action OnSequenceFinalStarted;

    [SerializeField] private float defaultVolume = 0.4f;

    private AudioSource source;
    private Coroutine routine;
    private AudioClip finalClipMarker;
    private readonly float[] samples = new float[256];

    // Intensidade instantânea da música (RMS), independente do volume do Audio Source
    public float CurrentLoudness
    {
        get
        {
            if (source == null || !source.isPlaying) return 0f;
            source.GetOutputData(samples, 0);
            float sum = 0f;
            for (int i = 0; i < samples.Length; i++) sum += samples[i] * samples[i];
            return Mathf.Sqrt(sum / samples.Length);
        }
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);   // já existe um (veio da cena anterior)
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        source = GetComponent<AudioSource>();
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Troca a música: fade out, silêncio, fade in. clip = null apenas silencia.
    // Se a mesma faixa já está tocando, não faz nada (não reinicia ao morrer/renascer).
    public void PlayTrack(AudioClip clip, float fadeOut = 1.5f, float silence = 0f,
                          float fadeIn = 2f, float volume = -1f)
    {
        if (clip != null && source != null && source.clip == clip && source.isPlaying) return;

        if (routine != null) StopCoroutine(routine);
        finalClipMarker = null;
        routine = StartCoroutine(Run(Change(clip, fadeOut, silence, fadeIn, volume < 0f ? defaultVolume : volume)));
    }

    // Toca "first" (até o fim, ou até maxFirstDuration segundos) e depois troca para "second"
    public void PlaySequence(AudioClip first, AudioClip second,
                             float fadeOut = 1.5f, float silence = 0f, float fadeIn = 2f,
                             float maxFirstDuration = 0f)
    {
        if (routine != null) StopCoroutine(routine);
        finalClipMarker = second;
        routine = StartCoroutine(Run(Sequence(first, second, fadeOut, silence, fadeIn, maxFirstDuration)));
    }

    private IEnumerator Sequence(AudioClip first, AudioClip second,
                                 float fadeOut, float silence, float fadeIn, float maxFirstDuration)
    {
        yield return Change(first, fadeOut, silence, fadeIn, defaultVolume);

        // Espera a faixa terminar (menos o fade out da troca), limitada pelo tempo máximo
        float wait = first != null ? Mathf.Max(0f, first.length - fadeIn - fadeOut) : 0f;
        if (maxFirstDuration > 0f) wait = Mathf.Min(wait, maxFirstDuration);
        yield return new WaitForSeconds(wait);

        yield return Change(second, fadeOut, silence, fadeIn, defaultVolume);
    }

    private IEnumerator Run(IEnumerator inner)
    {
        yield return inner;
        routine = null;
    }

    private IEnumerator Change(AudioClip clip, float fadeOut, float silence, float fadeIn, float volume)
    {
        // Fade out do que está tocando
        if (source.isPlaying)
        {
            float start = source.volume;
            for (float t = 0; t < fadeOut; t += Time.deltaTime)
            {
                source.volume = Mathf.Lerp(start, 0f, t / fadeOut);
                yield return null;
            }
            source.Stop();
        }

        if (clip == null) yield break;

        if (silence > 0f) yield return new WaitForSeconds(silence);

        // Fade in da nova
        source.clip = clip;
        source.volume = 0f;
        source.Play();
        if (clip == finalClipMarker) OnSequenceFinalStarted?.Invoke();

        for (float t = 0; t < fadeIn; t += Time.deltaTime)
        {
            source.volume = Mathf.Lerp(0f, volume, t / fadeIn);
            yield return null;
        }
        source.volume = volume;
    }
}