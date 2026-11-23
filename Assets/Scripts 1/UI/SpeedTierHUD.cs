using TMPro;
using UnityEngine;

/// <summary>
/// Medidor de velocidade no ecrã: nome do tier, uma caveira por tier (acesa até ao tier atual)
/// e a barra que enche até ao próximo tier. Imagens e cores vêm do UITheme
/// (slots SpeedPanel, SpeedPip, SpeedPipLit, SpeedBarBack, SpeedBarFill).
/// </summary>
public class SpeedTierHUD : MonoBehaviour
{
    public TMP_Text label;
    [Tooltip("Uma imagem por tier (da esquerda para a direita).")]
    public ThemedGraphic[] pips;
    [Tooltip("Barra de progresso: a largura é controlada pelo âncora máxima (0..1).")]
    public RectTransform barFill;
    public float punchScale = 1.25f;

    private SpeedTiers tiers;
    private int shownTier = -1;
    private float punch;
    private Vector3 baseScale;

    private void Awake() { baseScale = transform.localScale; }

    private void Update()
    {
        if (tiers == null)
        {
            tiers = FindAnyObjectByType<SpeedTiers>();
            if (tiers == null) return;
        }

        if (tiers.Tier != shownTier)
        {
            if (shownTier >= 0 && tiers.Tier > shownTier) punch = 1f; // subiu: "salto" no medidor
            shownTier = tiers.Tier;
            if (label != null) label.text = "TIER " + (shownTier + 1) + "  ·  " + tiers.Current.name;
            for (int i = 0; i < pips.Length; i++)
            {
                if (pips[i] == null) continue;
                pips[i].gameObject.SetActive(i < tiers.TierCount);
                pips[i].slot = i <= shownTier ? UISlot.SpeedPipLit : UISlot.SpeedPip;
                pips[i].Apply();
            }
        }

        if (barFill != null)
        {
            Vector2 max = barFill.anchorMax;
            max.x = Mathf.Lerp(max.x, tiers.Progress, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
            barFill.anchorMax = max;
        }

        punch = Mathf.MoveTowards(punch, 0f, Time.unscaledDeltaTime * 4f);
        transform.localScale = baseScale * (1f + (punchScale - 1f) * punch * punch);
    }
}
