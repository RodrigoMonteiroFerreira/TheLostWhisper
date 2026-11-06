using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Pausa o jogo com ESC e mostra/esconde o painel de pausa que já tens na cena.
///
/// COMO USAR:
///  1) Põe este script num GameObject da cena (ex.: um objeto vazio "PauseManager").
///     NÃO o ponhas no próprio painel de pausa: o painel é desativado e o script deixava de correr.
///  2) Arrasta o teu painel de pausa para "Pause Panel".
///  3) Arrasta os teus elementos de UI (as imagens/textos que já tens) para os campos
///     "Resume Button", "Restart Button", "Main Menu Button" e "Quit Button".
///     Não precisam de ser botões: o script põe-lhes o componente Button e liga as ações sozinho.
///     O elemento tem de ter um Image ou um Texto (com "Raycast Target" ligado) para receber o clique.
///  4) Escreve o nome da cena do menu principal em "Main Menu Scene" e adiciona as cenas
///     em File > Build Settings.
///
/// Se estiveres a usar o PauseMenu.cs que te enviei antes, tira-o da cena: este script substitui-o.
/// </summary>
public class PauseManager : MonoBehaviour
{
    [Header("Interface (a tua)")]
    [SerializeField] private GameObject pausePanel;
    [Tooltip("Arrasta aqui o elemento de UI do 'Continuar' (não precisa de ser um Button).")]
    [SerializeField] private GameObject resumeButton;
    [SerializeField] private GameObject restartButton;
    [SerializeField] private GameObject mainMenuButton;
    [SerializeField] private GameObject quitButton;

    [Header("Tecla")]
    [SerializeField] private KeyCode pauseKey = KeyCode.Escape;

    [Header("Cenas")]
    [Tooltip("Nome exato da cena do menu principal (tem de estar nas Build Settings).")]
    [SerializeField] private string mainMenuScene = "MainMenu";

    /// <summary>True enquanto o jogo está em pausa.</summary>
    public static bool IsPaused { get; private set; }

    private PlayerController player;

    private void Awake()
    {
        // Garante que nada fica preso em pausa depois de recarregar a cena.
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (pausePanel != null) pausePanel.SetActive(false);
        else Debug.LogWarning("[PauseManager] Falta arrastar o painel de pausa para o campo 'Pause Panel'.", this);

        // Transforma os teus elementos de UI em botões e liga as ações.
        WireButton(resumeButton, Resume);
        WireButton(restartButton, RestartLevel);
        WireButton(mainMenuButton, GoToMainMenu);
        WireButton(quitButton, QuitGame);
    }

    private void WireButton(GameObject target, UnityAction action)
    {
        if (target == null) return;

        Button btn = target.GetComponent<Button>();
        if (btn == null) btn = target.AddComponent<Button>();

        if (btn.targetGraphic == null)
            btn.targetGraphic = target.GetComponent<Graphic>();

        if (btn.targetGraphic == null)
        {
            Debug.LogWarning("[PauseManager] '" + target.name + "' não tem Image nem Texto, por isso não recebe cliques. " +
                             "Adiciona um componente Image (ou usa um elemento que já tenha imagem).", target);
        }

        btn.onClick.AddListener(action);
    }

    private void Start()
    {
        // Sem EventSystem os cliques na UI não funcionam: cria um se faltar.
        if (EventSystem.current == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

#if UNITY_2023_1_OR_NEWER
        player = FindFirstObjectByType<PlayerController>();
#else
        player = FindObjectOfType<PlayerController>();
#endif
    }

    private void Update()
    {
        if (!Input.GetKeyDown(pauseKey)) return;

        if (IsPaused) Resume();
        else if (player == null || !player.IsDead) Pause(); // não pausa com o "YOU DIED" ativo
    }

    private void OnDestroy()
    {
        // Se for destruído (mudança de cena) a meio de uma pausa, repõe o tempo.
        if (IsPaused) ResetTimeState();
    }

    // =====================================================================
    //  Métodos públicos (também podes ligá-los ao OnClick dos botões)
    // =====================================================================

    public void Pause()
    {
        if (IsPaused) return;
        IsPaused = true;
        if (pausePanel != null) pausePanel.SetActive(true);
        Time.timeScale = 0f;
        AudioListener.pause = true;
    }

    public void Resume()
    {
        if (!IsPaused) return;
        if (pausePanel != null) pausePanel.SetActive(false);
        ResetTimeState();
    }

    public void RestartLevel()
    {
        ResetTimeState();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMainMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded(mainMenuScene))
        {
            Debug.LogWarning("[PauseManager] A cena '" + mainMenuScene + "' não existe ou não está nas Build Settings. " +
                             "Confirma o nome em 'Main Menu Scene' e adiciona a cena em File > Build Settings.", this);
            return;
        }

        ResetTimeState();
        SceneManager.LoadScene(mainMenuScene);
    }

    public void QuitGame()
    {
        ResetTimeState();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void ResetTimeState()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
}