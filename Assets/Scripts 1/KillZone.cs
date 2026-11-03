using UnityEngine;

/// <summary>
/// Zona de queda: quem cair para um buraco morre. O LevelBuilder cria-a automaticamente por baixo do mapa.
/// Precisa de um Collider2D com Is Trigger.
/// </summary>
public class KillZone : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        Health h = other.GetComponentInParent<Health>();
        if (h != null && !h.IsDead) h.TakeDamage(int.MaxValue / 2);
    }
}
