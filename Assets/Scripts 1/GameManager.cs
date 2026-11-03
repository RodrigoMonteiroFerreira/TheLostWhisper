using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

/// <summary>
/// Gere o Game Over e as vozes recolhidas. Colocar um objeto "GameManager" na cena com este script.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private float gameOverDelay = 1.5f;
    [SerializeField] private string mainMenuScene = "MainMenu";

    [Header("Vozes")]
    public UnityEvent<int, int> OnVoicesChanged; // (recolhidas, necessárias) -> ligar a um texto na UI

    public int Voices { get; private set; }
    public int VoicesRequired { get; private set; }
    public bool HasAllVoices => Voices >= VoicesRequired;

    private bool isGameOver;
    private bool panelVisible;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Time.timeScale = 1f;
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
    }

    private void Update()
    {
        if (panelVisible && Input.GetKeyDown(KeyCode.R))
        {
            Restart();
        }
    }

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

    // Ligar a botões da UI
    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuScene);
    }
}
