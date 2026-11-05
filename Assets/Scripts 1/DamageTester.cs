using UnityEngine;

/// <summary>
/// Script de TESTE: carregar numa tecla dá dano (ou cura) ao jogador.
/// Pôr no jogador (ou em qualquer objeto). Apagar quando o jogo estiver pronto.
/// </summary>
public class DamageTester : MonoBehaviour
{
    [Header("Teclas")]
    [SerializeField] private KeyCode damageKey = KeyCode.H;
    [SerializeField] private KeyCode healKey = KeyCode.J;

    [Header("Quantidade")]
    [SerializeField] private int damageAmount = 10;
    [SerializeField] private int healAmount = 10;

    [Tooltip("Opcional. Se ficar vazio, usa o PlayerController deste objeto ou procura a tag 'Player'.")]
    [SerializeField] private PlayerController player;

    private void Start()
    {
        if (player == null) player = GetComponent<PlayerController>();

        if (player == null)
        {
            GameObject go = GameObject.FindGameObjectWithTag("Player");
            if (go != null) player = go.GetComponent<PlayerController>();
        }

        if (player == null)
            Debug.LogWarning("DamageTester: não encontrei o PlayerController. " +
                             "Põe este script no jogador ou arrasta o jogador para o campo Player.");
    }

    private void Update()
    {
        if (player == null) return;

        if (Input.GetKeyDown(damageKey))
        {
            player.TakeDamage(damageAmount);
            Debug.Log("Dano! Vida: " + player.Current + "/" + player.Max);
        }

        if (Input.GetKeyDown(healKey))
        {
            player.Heal(healAmount);
            Debug.Log("Cura! Vida: " + player.Current + "/" + player.Max);
        }
    }
}
