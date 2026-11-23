using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Gere o Game Over, as vozes recolhidas e o MENU DE PAUSA (ESC).
/// Colocar um objeto "GameManager" na cena com este script (fora dos painéis de UI, sempre ativo).
///
/// MENU DE PAUSA - no Inspector:
///  - Pause Panel: arrasta o teu painel de pausa.
///  - Resume / Restart / Main Menu / Quit Button: arrasta os teus elementos de UI (botões ou imagens).
///
/// ANIMAÇÃO: o painel cai de cima até ao meio do ecrã e dá uns ressaltos (bounce).
/// Ao clicar numa opção, o painel dá um saltinho para cima e cai para baixo, e só depois
/// a opção é executada (Reiniciar, Menu Principal, Sair). Continuar retoma o jogo logo.
/// O painel é movido a partir da posição em que o deixaste no editor (essa é a posição "do meio").
///
/// Os cliques funcionam de duas maneiras ao mesmo tempo (para não falhar):
///  1) pelo sistema normal de botões do Unity (Button + EventSystem);
///  2) por deteção direta do rato sobre o retângulo do elemento.
/// Se também ligaste ações no OnClick dos botões, não faz mal: o script ignora cliques repetidos.
///
/// Com este script já NÃO precisas de PauseMenu.cs nem de PauseManager.cs: apaga-os do projeto.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Game Over")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private float gameOverDelay = 1.5f;
    [SerializeField] private string mainMenuScene = "MainMenu";

    [Header("Menu de pausa")]
    [SerializeField] private KeyCode pauseKey = KeyCode.Escape;
    [SerializeField] private GameObject pausePanel;
    [Tooltip("Arrasta aqui o elemento de UI do 'Continuar' (botão ou imagem).")]
    [SerializeField] private GameObject resumeButton;
    [SerializeField] private GameObject restartButton;
    [SerializeField] private GameObject mainMenuButton;
    [SerializeField] private GameObject quitButton;

    [Header("Definições na pausa (opcional - o teu ecrã de Definições)")]
    [Tooltip("Botão 'Definições' do menu de pausa (se existir no teu design).")]
    [SerializeField] private GameObject settingsButton;
    [Tooltip("O teu painel de Definições. O botão Voltar dele deve chamar GameManager.CloseSettings().")]
    [SerializeField] private GameObject settingsPanel;
    [Tooltip("Fundo escuro por trás do menu de pausa (opcional; aparece/desaparece com a pausa).")]
    [SerializeField] private GameObject pauseOverlay;

    [Header("Animação do menu de pausa")]
    [Tooltip("Liga/desliga a animação (cai de cima com bounce e sai para baixo).")]
    [SerializeField] private bool animatePausePanel = true;
    [Tooltip("Segundos que o painel demora a cair e ressaltar até ficar parado no meio.")]
    [SerializeField] private float openDuration = 0.9f;
    [Tooltip("Altura do saltinho para cima antes de cair (em unidades do Canvas).")]
    [SerializeField] private float exitHopHeight = 60f;
    [Tooltip("Segundos do saltinho para cima.")]
    [SerializeField] private float exitHopDuration = 0.15f;
    [Tooltip("Segundos que o painel demora a cair para fora do ecrã.")]
    [SerializeField] private float exitFallDuration = 0.35f;

    [Header("Vozes")]
    public UnityEvent<int, int> OnVoicesChanged; // (recolhidas, necessárias) -> ligar a um texto na UI

    public int Voices { get; private set; }
    public int VoicesRequired { get; private set; }
    public bool HasAllVoices => Voices >= VoicesRequired;

    /// <summary>True enquanto o jogo está em pausa.</summary>
    public bool IsPaused { get; private set; }

    private bool isGameOver;
    private bool panelVisible;
    private float lastActionTime = -10f;

    // Animação do painel de pausa (move um ou mais elementos de UI com o mesmo deslocamento)
    private RectTransform[] animTargets;
    private Vector2[] animRestPos;
    private Vector2 currentOffset;
    private Coroutine panelAnim;
    private bool exiting; // true enquanto o painel sai para executar Reiniciar / Menu / Sair

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (pausePanel != null)
        {
            BuildAnimTargets();
            pausePanel.SetActive(false);
        }

        // Método 1: transforma os elementos em botões e liga as ações.
        WireButton(resumeButton, Resume);
        WireButton(restartButton, Restart);
        WireButton(mainMenuButton, GoToMainMenu);
        WireButton(quitButton, QuitGame);
        WireButton(settingsButton, OpenSettings);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (pauseOverlay != null) pauseOverlay.SetActive(false);
    }

    private void Start()
    {
        // Sem EventSystem os cliques normais na UI não funcionam: cria um se faltar.
        if (EventSystem.current == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    private void Update()
    {
        // O fundo escuro da pausa acompanha o estado de pausa.
        if (pauseOverlay != null && pauseOverlay.activeSelf != IsPaused) pauseOverlay.SetActive(IsPaused);

        // Durante a transição de cena não se aceita input.
        if (SceneLoader.IsLoading) return;

        // ESC com as Definições abertas volta ao menu de pausa.
        if (settingsPanel != null && settingsPanel.activeSelf && Input.GetKeyDown(pauseKey))
        {
            CloseSettings();
            return;
        }

        // R reinicia no ecrã de Game Over
        if (panelVisible && Input.GetKeyDown(KeyCode.R))
        {
            Restart();
            return;
        }

        // ESC abre/fecha o menu de pausa (não pausa durante o Game Over)
        if (Input.GetKeyDown(pauseKey))
        {
            if (IsPaused) Resume();
            else if (!isGameOver) Pause();
            return;
        }

        // Método 2: deteção direta do clique sobre os elementos do menu de pausa.
        if (IsPaused && !exiting && Input.GetMouseButtonDown(0))
            HandlePauseClick();
    }

    // =====================================================================
    //  VOZES
    // =====================================================================

    public void SetVoicesRequired(int count)
    {
        VoicesRequired = count;
        OnVoicesChanged?.Invoke(Voices, VoicesRequired);
    }

    public void AddVoice()
    {
        Voices++;
        OnVoicesChanged?.Invoke(Voices, VoicesRequired);
    }

    // =====================================================================
    //  GAME OVER
    // =====================================================================

    public void GameOver()
    {
        if (isGameOver) return;
        isGameOver = true;
        StartCoroutine(ShowGameOver());
    }

    private IEnumerator ShowGameOver()
    {
        yield return new WaitForSecondsRealtime(gameOverDelay); // deixa a animação de morte correr
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        panelVisible = true;
        Time.timeScale = 0f;
    }

    // =====================================================================
    //  PAUSA
    // =====================================================================

    public void Pause()
    {
        if (IsPaused || isGameOver) return;
        Debug.Log("[GameManager] Pausa ativada.");
        IsPaused = true;
        ShowPausePanel();
        Time.timeScale = 0f;
        AudioListener.pause = true;
    }

    public void Resume()
    {
        if (!IsPaused || exiting) return;
        Debug.Log("[GameManager] Continuar.");
        ResetTimeState();   // o jogo retoma logo
        HidePausePanel();   // o painel sai com a animação
    }

    // Reiniciar / Menu Principal / Sair: primeiro o painel sai (animação), depois a ação corre.
    public void QuitGame()
    {
        if (ExitPanelThen(DoQuit)) return;
        DoQuit();
    }

    public void Restart()
    {
        if (ExitPanelThen(DoRestart)) return;
        DoRestart();
    }

    public void GoToMainMenu()
    {
        if (ExitPanelThen(DoGoToMainMenu)) return;
        DoGoToMainMenu();
    }

    private void DoQuit()
    {
        if (IgnoreRepeatedClick()) return;
        Debug.Log("[GameManager] Sair.");
        ResetTimeState();
        SceneLoader.Quit();
    }

    private void DoRestart()
    {
        if (IgnoreRepeatedClick()) return;
        Debug.Log("[GameManager] Reiniciar.");

        int index = SceneManager.GetActiveScene().buildIndex;
        if (index < 0)
        {
            Debug.LogWarning("[GameManager] A cena atual não está nas Build Settings, por isso não dá para reiniciar. " +
                             "Vai a File > Build Settings e clica em 'Add Open Scenes'.", this);
            return;
        }

        // O tempo fica parado durante o fade; o SceneLoader repõe-no ao carregar a cena.
        IsPaused = false;
        SceneLoader.Load(index);
    }

    private void DoGoToMainMenu()
    {
        if (IgnoreRepeatedClick()) return;
        Debug.Log("[GameManager] Menu Principal.");

        if (!Application.CanStreamedLevelBeLoaded(mainMenuScene))
        {
            Debug.LogWarning("[GameManager] A cena '" + mainMenuScene + "' não existe ou não está nas Build Settings. " +
                             "Confirma o nome em 'Main Menu Scene' e adiciona a cena em File > Build Settings.", this);
            return;
        }

        IsPaused = false;
        SceneLoader.Load(mainMenuScene);
    }

    // =====================================================================
    //  DEFINIÇÕES (a partir do menu de pausa)
    // =====================================================================

    public void OpenSettings()
    {
        if (settingsPanel == null)
        {
            Debug.LogWarning("[GameManager] 'Settings Panel' não está atribuído: ainda não existe ecrã de Definições na cena.", this);
            return;
        }
        if (pausePanel != null && pausePanel != settingsPanel.transform.root.gameObject) pausePanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (IsPaused && pausePanel != null) pausePanel.SetActive(true);
    }

    // =====================================================================
    //  ANIMAÇÃO DO MENU DE PAUSA (usa tempo real, por isso funciona com o jogo parado)
    // =====================================================================

    // Painel cai de cima até ao meio e dá bounce.
    private void ShowPausePanel()
    {
        if (pausePanel == null) return;
        if (panelAnim != null) StopCoroutine(panelAnim);
        exiting = false;
        pausePanel.SetActive(true);

        if (!CanAnimate)
        {
            Debug.LogWarning("[GameManager] Sem animação: " + (animatePausePanel
                ? "o 'Pause Panel' não tem nenhum elemento de UI (RectTransform) para mover."
                : "'Animate Pause Panel' está desligado no Inspector."), this);
            ApplyOffset(Vector2.zero);
            return;
        }

        panelAnim = StartCoroutine(OpenRoutine());
    }

    // Painel dá um saltinho e cai para baixo (usado pelo "Continuar").
    private void HidePausePanel()
    {
        if (pausePanel == null) return;
        if (panelAnim != null) StopCoroutine(panelAnim);

        if (!CanAnimate || !pausePanel.activeInHierarchy)
        {
            pausePanel.SetActive(false);
            return;
        }

        panelAnim = StartCoroutine(ExitRoutine(null));
    }

    // Faz a animação de saída e depois executa a ação. Devolve true se tratou do clique.
    private bool ExitPanelThen(System.Action action)
    {
        if (exiting) return true; // já está a sair: ignora cliques extra

        if (!IsPaused || !CanAnimate || pausePanel == null || !pausePanel.activeInHierarchy)
            return false; // sem painel de pausa visível: executa logo

        exiting = true;
        if (panelAnim != null) StopCoroutine(panelAnim);
        panelAnim = StartCoroutine(ExitRoutine(action));
        return true;
    }

    private IEnumerator OpenRoutine()
    {
        float dist = GetSlideDistance();
        Vector2 top = Vector2.up * dist;
        float duration = Mathf.Max(0.01f, openDuration);

        Debug.Log("[GameManager] A animar o painel (" + animTargets.Length + " elemento(s), distância " + dist + ").");
        ApplyOffset(top);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / duration;
            ApplyOffset(Vector2.LerpUnclamped(top, Vector2.zero, EaseOutBounce(Mathf.Clamp01(t))));
            yield return null;
        }

        ApplyOffset(Vector2.zero);
        panelAnim = null;
    }

    private IEnumerator ExitRoutine(System.Action after)
    {
        Vector2 hopTop = Vector2.up * exitHopHeight;
        Vector2 hidden = Vector2.down * GetSlideDistance();
        Vector2 start = currentOffset;

        // 1) saltinho para cima
        float hopTime = Mathf.Max(0.01f, exitHopDuration);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / hopTime;
            ApplyOffset(Vector2.LerpUnclamped(start, hopTop, EaseOutQuad(Mathf.Clamp01(t))));
            yield return null;
        }

        // 2) cai para fora do ecrã (a acelerar, como gravidade)
        float fallTime = Mathf.Max(0.01f, exitFallDuration);
        t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / fallTime;
            ApplyOffset(Vector2.LerpUnclamped(hopTop, hidden, EaseInQuad(Mathf.Clamp01(t))));
            yield return null;
        }

        ApplyOffset(hidden);
        panelAnim = null;

        if (after == null)
        {
            // Continuar: esconde o painel e deixa-o pronto para a próxima vez
            pausePanel.SetActive(false);
            ApplyOffset(Vector2.zero);
            yield break;
        }

        exiting = false;
        after();

        // Se a ação não conseguiu sair (ex.: cena fora das Build Settings), o jogo continua em pausa:
        // volta a mostrar o painel para o jogador não ficar preso.
        if (IsPaused) ShowPausePanel();
    }

    private bool CanAnimate
    {
        get { return animatePausePanel && animTargets != null && animTargets.Length > 0; }
    }

    // Decide o que mover: o próprio painel ou, se o "Pause Panel" for o Canvas, os filhos diretos dele.
    private void BuildAnimTargets()
    {
        var list = new System.Collections.Generic.List<RectTransform>();

        if (pausePanel.GetComponent<Canvas>() != null)
        {
            // Mover o RectTransform de um Canvas não faz nada, por isso animamos o que está lá dentro.
            Debug.LogWarning("[GameManager] O 'Pause Panel' é o próprio Canvas. Vou animar os elementos que estão lá dentro. " +
                             "O ideal é arrastares para 'Pause Panel' o painel (filho do Canvas), não o Canvas.", this);
            foreach (Transform child in pausePanel.transform)
            {
                RectTransform r = child as RectTransform;
                if (r != null) list.Add(r);
            }
        }
        else
        {
            RectTransform r = pausePanel.GetComponent<RectTransform>();
            if (r != null) list.Add(r);
        }

        animTargets = list.ToArray();
        animRestPos = new Vector2[animTargets.Length];

        for (int i = 0; i < animTargets.Length; i++)
        {
            animRestPos[i] = animTargets[i].anchoredPosition; // posição "do meio"

            // Um Animator ativo sobrepõe a posição em cada frame e a animação não se vê.
            Animator a = animTargets[i].GetComponent<Animator>();
            if (a != null)
            {
                Debug.LogWarning("[GameManager] '" + animTargets[i].name + "' tem um Animator que ia anular a animação. Desativei-o.", this);
                a.enabled = false;
            }

            // Um Layout Group no pai repõe a posição do painel e anula a animação.
            Transform parent = animTargets[i].parent;
            if (parent != null && parent.GetComponent<LayoutGroup>() != null)
            {
                Debug.LogWarning("[GameManager] O pai de '" + animTargets[i].name + "' tem um Layout Group, que pode anular a animação. " +
                                 "Tira o painel de dentro desse objeto.", this);
            }
        }
    }

    // Desloca todos os elementos animados em relação à posição de repouso.
    private void ApplyOffset(Vector2 offset)
    {
        currentOffset = offset;
        if (animTargets == null) return;
        for (int i = 0; i < animTargets.Length; i++)
        {
            if (animTargets[i] != null)
                animTargets[i].anchoredPosition = animRestPos[i] + offset;
        }
    }

    // Distância para o painel ficar totalmente fora do ecrã (altura do Canvas).
    private float GetSlideDistance()
    {
        Canvas c = pausePanel.GetComponentInParent<Canvas>();
        if (c != null)
        {
            RectTransform cr = c.rootCanvas.transform as RectTransform;
            if (cr != null) return cr.rect.height;
        }
        return Screen.height;
    }

    private float EaseOutBounce(float x)
    {
        const float n1 = 7.5625f;
        const float d1 = 2.75f;

        if (x < 1f / d1) return n1 * x * x;
        if (x < 2f / d1) { x -= 1.5f / d1; return n1 * x * x + 0.75f; }
        if (x < 2.5f / d1) { x -= 2.25f / d1; return n1 * x * x + 0.9375f; }
        x -= 2.625f / d1;
        return n1 * x * x + 0.984375f;
    }

    private float EaseOutQuad(float x) { return 1f - (1f - x) * (1f - x); }

    private float EaseInQuad(float x) { return x * x; }

    // =====================================================================
    //  AUXILIARES
    // =====================================================================

    private void ResetTimeState()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    // Evita que a mesma ação corra duas vezes (ex.: botão normal + deteção direta + OnClick).
    private bool IgnoreRepeatedClick()
    {
        if (Time.unscaledTime - lastActionTime < 0.5f) return true;
        lastActionTime = Time.unscaledTime;
        return false;
    }

    private void WireButton(GameObject target, UnityAction action)
    {
        if (target == null) return;

        Button btn = target.GetComponent<Button>();
        if (btn == null) btn = target.AddComponent<Button>();

        if (btn.targetGraphic == null)
            btn.targetGraphic = target.GetComponent<Graphic>();

        btn.onClick.AddListener(action);
    }

    private void HandlePauseClick()
    {
        if (IsOver(resumeButton)) Resume();
        else if (IsOver(restartButton)) Restart();
        else if (IsOver(mainMenuButton)) GoToMainMenu();
        else if (IsOver(quitButton)) QuitGame();
        else if (IsOver(settingsButton)) OpenSettings();
    }

    // True se o rato estiver sobre o retângulo do elemento (funciona sem Graphic Raycaster).
    private bool IsOver(GameObject target)
    {
        if (target == null || !target.activeInHierarchy) return false;

        RectTransform rt = target.transform as RectTransform;
        if (rt == null) return false;

        Canvas canvas = target.GetComponentInParent<Canvas>();
        Camera cam = null;
        if (canvas != null)
        {
            canvas = canvas.rootCanvas;
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                cam = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
        }

        return RectTransformUtility.RectangleContainsScreenPoint(rt, Input.mousePosition, cam);
    }
}