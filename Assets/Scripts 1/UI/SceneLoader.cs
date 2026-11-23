using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Carregamento de cenas com transição (fade para preto e de volta).
/// Cria-se sozinho na primeira utilização e sobrevive às mudanças de cena.
/// Não precisas de o pôr em nenhuma cena.
///
/// Uso: SceneLoader.Load("Jogo"), SceneLoader.ReloadCurrent(), SceneLoader.LoadNextLevel(),
///      SceneLoader.LoadMainMenu(), SceneLoader.Quit().
/// </summary>
public class SceneLoader : MonoBehaviour
{
    public const string MainMenuScene = "Main Menu";
    public const string FirstLevelScene = "Jogo";
    private const string UnlockedLevelKey = "UnlockedLevel";

    private const float FadeDuration = 0.35f;

    private static SceneLoader instance;
    private CanvasGroup fader;
    private bool busy;

    /// <summary>True enquanto uma transição está a decorrer (ignora cliques repetidos).</summary>
    public static bool IsLoading => instance != null && instance.busy;

    private static SceneLoader Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("[SceneLoader]");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<SceneLoader>();
                instance.BuildFader();
            }
            return instance;
        }
    }

    // ---------------------------------------------------------------- API

    public static void Load(string sceneName)
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning("[SceneLoader] A cena '" + sceneName + "' não existe ou não está nas Build Settings.");
            return;
        }
        Instance.StartTransition(sceneName, -1);
    }

    public static void Load(int buildIndex)
    {
        if (buildIndex < 0 || buildIndex >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.LogWarning("[SceneLoader] Índice de cena inválido: " + buildIndex);
            return;
        }
        Instance.StartTransition(null, buildIndex);
    }

    public static void ReloadCurrent()
    {
        Scene s = SceneManager.GetActiveScene();
        if (s.buildIndex >= 0) Load(s.buildIndex);
        else Load(s.name);
    }

    public static void LoadMainMenu() => Load(MainMenuScene);

    /// <summary>Carrega o nível seguinte nas Build Settings (ou volta ao menu se for o último) e guarda o progresso.</summary>
    public static void LoadNextLevel()
    {
        int next = SceneManager.GetActiveScene().buildIndex + 1;
        if (next <= 0 || next >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.Log("[SceneLoader] Não há mais níveis: a voltar ao menu principal.");
            LoadMainMenu();
            return;
        }
        UnlockLevel(next);
        Load(next);
    }

    public static void UnlockLevel(int buildIndex)
    {
        if (buildIndex > PlayerPrefs.GetInt(UnlockedLevelKey, 1))
        {
            PlayerPrefs.SetInt(UnlockedLevelKey, buildIndex);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Índice (Build Settings) do nível mais avançado desbloqueado.</summary>
    public static int UnlockedLevel => PlayerPrefs.GetInt(UnlockedLevelKey, 1);

    public static void Quit()
    {
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------------------------------------------------------------- Transição

    private void StartTransition(string sceneName, int buildIndex)
    {
        if (busy) return;
        StartCoroutine(Transition(sceneName, buildIndex));
    }

    private IEnumerator Transition(string sceneName, int buildIndex)
    {
        busy = true;
        fader.blocksRaycasts = true;

        yield return Fade(1f);

        // Garante que nada fica parado/silenciado na cena seguinte.
        Time.timeScale = 1f;
        AudioListener.pause = false;

        AsyncOperation op = sceneName != null
            ? SceneManager.LoadSceneAsync(sceneName)
            : SceneManager.LoadSceneAsync(buildIndex);
        while (op != null && !op.isDone) yield return null;

        // Progressão: entrar num nível desbloqueia-o (o menu principal não conta).
        Scene loaded = SceneManager.GetActiveScene();
        if (loaded.name != MainMenuScene && loaded.buildIndex > 0) UnlockLevel(loaded.buildIndex);

        yield return Fade(0f);

        fader.blocksRaycasts = false;
        busy = false;
    }

    private IEnumerator Fade(float target)
    {
        float start = fader.alpha;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / FadeDuration;
            fader.alpha = Mathf.Lerp(start, target, Mathf.Clamp01(t));
            yield return null;
        }
        fader.alpha = target;
    }

    // Camada de fade: só um ecrã preto por cima de tudo, não é nenhum ecrã do jogo.
    private void BuildFader()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        gameObject.AddComponent<GraphicRaycaster>();

        fader = gameObject.AddComponent<CanvasGroup>();
        fader.alpha = 0f;
        fader.blocksRaycasts = false;
        fader.interactable = false;

        var img = new GameObject("Fade", typeof(RectTransform), typeof(Image));
        img.transform.SetParent(transform, false);
        var rt = (RectTransform)img.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        img.GetComponent<Image>().color = Color.black;
    }
}
