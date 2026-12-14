using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PauseMenu : MonoBehaviour
{
    [Header("Painel")]
    [SerializeField] private GameObject menuPanel;

    [Header("Itens do menu (arraste na ordem que aparecem)")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button checkpointButton;
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private Button quitButton;

    private const string VolumeKey = "MasterVolume";
    private bool paused;

    void Start()
    {
        float volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
        AudioListener.volume = volume;

        if (volumeSlider != null)
        {
            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            volumeSlider.SetValueWithoutNotify(volume);
            volumeSlider.onValueChanged.AddListener(SetVolume);
        }

        if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
        if (checkpointButton != null) checkpointButton.onClick.AddListener(BackToCheckpoint);
        if (quitButton != null) quitButton.onClick.AddListener(Quit);

        SetupNavigation();

        menuPanel.SetActive(false);
        Time.timeScale = 1f;
    }

    void Update()
    {
        if (PausePressed())
        {
            if (paused) Resume();
            else Pause();
            return;
        }

        if (!paused) return;

        // B / círculo fecha o menu
        if (BackPressed())
        {
            Resume();
            return;
        }

        // Se o foco se perdeu (clique no vazio, por exemplo), recupera ao usar controle/teclado
        if (EventSystem.current != null &&
            EventSystem.current.currentSelectedGameObject == null &&
            NavigationInputUsed())
        {
            SelectFirst();
        }
    }

    // ---------- Entrada ----------

    private bool PausePressed()
    {
#if ENABLE_INPUT_SYSTEM
        bool esc = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        bool start = Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame;
        return esc || start;
#else
        return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton7);
#endif
    }

    private bool BackPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.JoystickButton1);
#endif
    }

    private bool NavigationInputUsed()
    {
#if ENABLE_INPUT_SYSTEM
        Gamepad g = Gamepad.current;
        if (g != null &&
            (g.dpad.ReadValue().sqrMagnitude > 0.1f ||
             g.leftStick.ReadValue().sqrMagnitude > 0.25f))
            return true;

        Keyboard k = Keyboard.current;
        return k != null &&
               (k.upArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame ||
                k.leftArrowKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame ||
                k.wKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame);
#else
        return Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.5f ||
               Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.5f;
#endif
    }

    // ---------- Navegação por controle ----------

    // Liga os itens em ordem vertical (com volta ao topo/fim).
    // No slider, esquerda/direita continuam ajustando o valor.
    private void SetupNavigation()
    {
        System.Collections.Generic.List<Selectable> items = new System.Collections.Generic.List<Selectable>();
        if (resumeButton != null) items.Add(resumeButton);
        if (checkpointButton != null) items.Add(checkpointButton);
        if (volumeSlider != null) items.Add(volumeSlider);
        if (quitButton != null) items.Add(quitButton);

        for (int i = 0; i < items.Count; i++)
        {
            Navigation nav = new Navigation();
            nav.mode = Navigation.Mode.Explicit;
            nav.selectOnUp = items[(i - 1 + items.Count) % items.Count];
            nav.selectOnDown = items[(i + 1) % items.Count];
            items[i].navigation = nav;
        }
    }

    private void SelectFirst()
    {
        if (EventSystem.current == null) return;

        Selectable first = resumeButton != null ? resumeButton : (Selectable)volumeSlider;
        if (first != null)
            EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    // ---------- Ações ----------

    public void Pause()
    {
        paused = true;
        menuPanel.SetActive(true);
        Time.timeScale = 0f;

        // Limpa e seleciona o primeiro item para o controle já funcionar
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        SelectFirst();
    }

    public void Resume()
    {
        paused = false;
        menuPanel.SetActive(false);
        Time.timeScale = 1f;

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void BackToCheckpoint()
    {
        Resume(); // fecha o menu e volta o Time.timeScale para 1

        var player = FindAnyObjectByType<PlayerInventory>();
        if (player == null) return;

        // Sem checkpoint ativo: usa o ponto de entrada da cena (spawn padrão)
        Vector3? target = null;
        if (Checkpoint.HasCheckpoint) target = Checkpoint.Current;
        else
        {
            foreach (var sp in FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None))
                if (sp.isDefault) { target = sp.transform.position; break; }
        }

        if (!target.HasValue)
        {
            Debug.LogWarning("PauseMenu: sem checkpoint nem SpawnPoint padrão nesta cena.");
            return;
        }

        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero;
        player.transform.position = target.Value;
    }

    private void SetVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(VolumeKey, value);
    }

    public void Quit()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}