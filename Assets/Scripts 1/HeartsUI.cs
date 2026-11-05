using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mostra a vida do jogador como corações (cheio / meio / vazio).
/// Versão simples: encontra o Health do jogador sozinho e cria os corações por código.
/// Basta pôr este script num objeto vazio dentro de um Canvas e arrastar os 3 sprites.
/// </summary>
public class HeartsUI : MonoBehaviour
{
    [Header("Sprites (arrastar do sprite sheet já cortado)")]
    [SerializeField] private Sprite fullHeart;
    [SerializeField] private Sprite halfHeart;
    [SerializeField] private Sprite emptyHeart;

    [Header("Configuração")]
    [Tooltip("Opcional. Se ficar vazio, procura o objeto com a tag 'Player'.")]
    [SerializeField] private Health playerHealth;
    [Tooltip("Quantos pontos de vida vale cada coração.")]
    [SerializeField] private int healthPerHeart = 20;
    [Tooltip("Tamanho de cada coração no ecrã (pixels).")]
    [SerializeField] private float heartSize = 48f;
    [SerializeField] private float spacing = 6f;

    private readonly List<Image> hearts = new List<Image>();

    private void Awake()
    {
        // Garante que os corações ficam alinhados em fila
        var layout = GetComponent<HorizontalLayoutGroup>();
        if (layout == null) layout = gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = spacing;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
    }

    private void Start()
    {
        if (playerHealth == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) playerHealth = player.GetComponent<Health>();
        }

        if (playerHealth == null)
        {
            Debug.LogWarning("HeartsUI: não encontrei o Health do jogador. " +
                             "Põe a tag 'Player' no jogador ou arrasta-o para o campo Player Health.");
            return;
        }

        playerHealth.OnHealthChanged.AddListener(UpdateHearts);
        UpdateHearts(playerHealth.Current, playerHealth.Max);
    }

    private void OnDestroy()
    {
        if (playerHealth != null)
            playerHealth.OnHealthChanged.RemoveListener(UpdateHearts);
    }

    public void UpdateHearts(int current, int max)
    {
        int heartCount = Mathf.CeilToInt((float)max / healthPerHeart);

        // Cria os corações que faltam
        while (hearts.Count < heartCount)
        {
            GameObject go = new GameObject("Heart", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(heartSize, heartSize);
            hearts.Add(go.GetComponent<Image>());
        }

        for (int i = 0; i < hearts.Count; i++)
            hearts[i].gameObject.SetActive(i < heartCount);

        // Cada coração tem 2 metades
        float healthPerHalf = healthPerHeart / 2f;
        int halvesLeft = Mathf.CeilToInt(current / healthPerHalf);

        for (int i = 0; i < heartCount; i++)
        {
            if (halvesLeft >= 2) hearts[i].sprite = fullHeart;
            else if (halvesLeft == 1) hearts[i].sprite = halfHeart;
            else hearts[i].sprite = emptyHeart;

            halvesLeft -= 2;
        }
    }
}