using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Vida no fundo do cemitério: estrelas a piscar, nevoeiro a deslizar, brilho da lua a pulsar.
/// Usa tempo real (funciona no menu e na pausa).
/// </summary>
public class GraveyardAmbience : MonoBehaviour
{
    public Graphic[] stars;
    public RectTransform[] fog;
    public float fogDrift = 40f;
    public Graphic moonGlow;

    private float[] starAlpha;
    private float[] starPhase;
    private Vector2[] fogBase;
    private float glowAlpha;

    // Start (e não Awake): os ThemedGraphic já aplicaram as cores do tema.
    private void Start()
    {
        starAlpha = new float[stars.Length];
        starPhase = new float[stars.Length];
        for (int i = 0; i < stars.Length; i++)
        {
            starAlpha[i] = stars[i] != null ? stars[i].color.a : 1f;
            starPhase[i] = i * 1.7f;
        }
        fogBase = new Vector2[fog.Length];
        for (int i = 0; i < fog.Length; i++)
            if (fog[i] != null) fogBase[i] = fog[i].anchoredPosition;
        if (moonGlow != null) glowAlpha = moonGlow.color.a;
    }

    private void Update()
    {
        if (starAlpha == null) return;
        float t = Time.unscaledTime;
        for (int i = 0; i < stars.Length; i++)
        {
            if (stars[i] == null) continue;
            Color c = stars[i].color;
            c.a = starAlpha[i] * (0.55f + 0.45f * Mathf.Sin(t * (1.2f + i % 5 * 0.35f) + starPhase[i]));
            stars[i].color = c;
        }
        for (int i = 0; i < fog.Length; i++)
        {
            if (fog[i] == null) continue;
            float dir = i % 2 == 0 ? 1f : -1f;
            fog[i].anchoredPosition = fogBase[i] + new Vector2(Mathf.Sin(t * 0.15f + i) * fogDrift * dir, 0f);
        }
        if (moonGlow != null)
        {
            Color c = moonGlow.color;
            c.a = glowAlpha * (0.8f + 0.2f * Mathf.Sin(t * 0.8f));
            moonGlow.color = c;
        }
    }
}
