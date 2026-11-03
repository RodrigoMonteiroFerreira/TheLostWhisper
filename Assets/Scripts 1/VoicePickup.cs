using UnityEngine;

/// <summary>
/// Voz roubada que o jogador recolhe ao tocar. O prefab precisa de um Collider2D com "Is Trigger" ligado.
/// </summary>
public class VoicePickup : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (GameManager.Instance != null) GameManager.Instance.AddVoice();
        Destroy(gameObject);
    }
}
