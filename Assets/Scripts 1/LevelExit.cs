using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Saída do nível. Só abre quando o jogador tem as vozes todas.
/// O prefab precisa de um Collider2D com "Is Trigger" ligado.
/// </summary>
public class LevelExit : MonoBehaviour
{
    [SerializeField] private string nextScene = "Level2";

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        if (GameManager.Instance != null && !GameManager.Instance.HasAllVoices)
        {
            Debug.Log("Ainda faltam vozes para abrir a saída.");
            return;
        }
        SceneManager.LoadScene(nextScene);
    }
}
