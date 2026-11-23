using UnityEngine;

/// <summary>
/// Perigo (ex.: espinhos). Tocar-lhe tira vida e atira o jogador para cima.
/// Precisa de um Collider2D com "Is Trigger" ligado.
/// A invencibilidade do jogador depois de levar dano impede dano em todos os frames.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Hazard : MonoBehaviour
{
    [SerializeField] private int damage = 25;
    [Tooltip("Velocidade para cima com que o jogador é atirado ao tocar (0 = sem empurrão).")]
    [SerializeField] private float knockUp = 9f;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other) { Hit(other); }
    private void OnTriggerStay2D(Collider2D other) { Hit(other); }

    private void Hit(Collider2D other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null || player.IsDead) return;

        int before = player.Current;
        player.TakeDamage(damage);
        if (player.Current == before || player.IsDead) return; // estava invencível, ou morreu

        Rigidbody2D body = other.attachedRigidbody;
        if (body != null && knockUp > 0f && body.bodyType == RigidbodyType2D.Dynamic)
            body.linearVelocity = new Vector2(body.linearVelocity.x, knockUp);
    }
}
