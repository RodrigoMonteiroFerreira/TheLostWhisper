using System.Collections;
using UnityEngine;

/// <summary>
/// Botões do Menu Principal. Está no objeto "MenuManager" da cena "Main Menu".
///  - Start  -> PlayGame()
///  - Sair   -> QuitGame()
///  - (opcional) Definições -> OpenSettings(), Créditos -> OpenCredits(), Voltar -> Back()
///    Só funcionam se arrastares os teus painéis para "Settings Panel" / "Credits Panel".
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class MenuButtons : MonoBehaviour
{
    [Header("Som")]
    public AudioClip clickSound;
    [Range(0f, 1f)] public float volume = 1f;

    [Header("Tempo de espera antes da ação (para o som tocar)")]
    public float delay = 0.3f;

    [Header("Cena do jogo")]
    [Tooltip("Cena carregada pelo botão Start (tem de estar nas Build Settings).")]
    public string gameScene = SceneLoader.FirstLevelScene;

    [Header("Ecrãs opcionais (os teus painéis)")]
    [Tooltip("Elementos do menu principal a esconder quando se abre outro ecrã (pode ficar vazio).")]
    public GameObject mainMenuPanel;
    public GameObject settingsPanel;
    public GameObject creditsPanel;
    public GameObject levelSelectPanel;

    private AudioSource audioSource;
    private GameObject openPanel;
    private bool acting;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;

        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (creditsPanel != null) creditsPanel.SetActive(false);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
    }

    void Update()
    {
        // ESC fecha Definições/Créditos e volta ao menu.
        if (openPanel != null && Input.GetKeyDown(KeyCode.Escape)) Back();
    }

    private void PlayClick()
    {
        if (clickSound != null)
            audioSource.PlayOneShot(clickSound, volume * GameSettings.SfxVolume);
    }

    public void PlayGame()
    {
        if (acting) return;
        acting = true;
        PlayClick();
        StartCoroutine(AfterDelay(() => SceneLoader.Load(gameScene)));
    }

    public void QuitGame()
    {
        if (acting) return;
        acting = true;
        PlayClick();
        StartCoroutine(AfterDelay(SceneLoader.Quit));
    }

    public void OpenSettings() => Open(settingsPanel, "Settings Panel");
    public void OpenCredits() => Open(creditsPanel, "Credits Panel");
    public void OpenLevelSelect() => Open(levelSelectPanel, "Level Select Panel");

    public void Back()
    {
        PlayClick();
        if (openPanel != null) openPanel.SetActive(false);
        openPanel = null;
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
    }

    private void Open(GameObject panel, string fieldName)
    {
        PlayClick();
        if (panel == null)
        {
            Debug.LogWarning("[MenuButtons] '" + fieldName + "' não está atribuído: este ecrã ainda não existe na cena.", this);
            return;
        }
        if (openPanel != null) openPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        panel.SetActive(true);
        openPanel = panel;
    }

    private IEnumerator AfterDelay(System.Action action)
    {
        yield return new WaitForSecondsRealtime(delay);
        action();
        acting = false;
    }
}
