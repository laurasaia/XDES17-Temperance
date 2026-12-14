using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayButton : MonoBehaviour
{
    [SerializeField] private string sceneToLoad = "TesteBase";

    [Header("Som")]
    [SerializeField] private AudioClip playSound;
    [SerializeField, Range(0f, 1f)] private float playVolume = 1f;

    [Tooltip("0 = troca de cena na hora. Aumente só se quiser uma pequena pausa.")]
    [SerializeField] private float loadDelay = 0f;

    private bool loading;

    public void Play()
    {
        if (loading) return;
        loading = true;

        if (playSound != null)
            PlayPersistent(playSound, playVolume);

        if (loadDelay <= 0f)
            SceneManager.LoadScene(sceneToLoad);
        else
            StartCoroutine(LoadAfterDelay());
    }

    private IEnumerator LoadAfterDelay()
    {
        yield return new WaitForSecondsRealtime(loadDelay);
        SceneManager.LoadScene(sceneToLoad);
    }

    // Cria um objeto temporário que não é destruído ao trocar de cena,
    // então o som continua tocando na cena nova.
    private void PlayPersistent(AudioClip clip, float volume)
    {
        GameObject go = new GameObject("PlaySound_Temp");
        DontDestroyOnLoad(go);

        AudioSource src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.volume = volume;
        src.spatialBlend = 0f; // som 2D
        src.Play();

        Destroy(go, clip.length + 0.1f);
    }
}