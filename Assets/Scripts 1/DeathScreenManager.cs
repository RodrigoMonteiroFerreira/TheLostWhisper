using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class DeathScreenManager : MonoBehaviour
{
    public static DeathScreenManager Instance;

    [Header("UI References")]
    public GameObject deathScreenPanel;
    public Button reloadButton;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        if (deathScreenPanel != null)
            deathScreenPanel.SetActive(false);

        if (reloadButton != null)
            reloadButton.onClick.AddListener(ReloadGame);
    }

    public void ShowDeathScreen()
    {
        if (deathScreenPanel != null)
            deathScreenPanel.SetActive(true);

        // Pause the game time when dead
        Time.timeScale = 0f;
    }

    public void ReloadGame()
    {
        // Resume time before reloading the scene
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}