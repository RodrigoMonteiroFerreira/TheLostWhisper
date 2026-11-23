using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Liga uma Image (ou outro Graphic) a um slot do UITheme: sprite, cor, tipo de imagem.
/// Para trocar o visual, muda o slot no tema (Assets/Resources/UITheme.asset), não aqui.
/// "Alpha Multiplier" permite variações (estrelas mais fracas, nevoeiro mais leve...).
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(Graphic))]
public class ThemedGraphic : MonoBehaviour
{
    public UISlot slot;
    [Range(0f, 1f)] public float alphaMultiplier = 1f;
    [Tooltip("Opcional: usa outro tema só neste elemento.")]
    public UITheme themeOverride;

    private void OnEnable()
    {
        UITheme.Changed += Apply;
        Apply();
    }

    private void OnDisable() { UITheme.Changed -= Apply; }

    public void Apply()
    {
        if (this == null) return;
        UITheme theme = themeOverride != null ? themeOverride : UITheme.Active;
        if (theme == null) return;
        UITheme.SlotStyle s = theme.Get(slot);
        if (s == null) return;

        Graphic g = GetComponent<Graphic>();
        if (g is Image img)
        {
            img.sprite = s.sprite;
            img.type = s.imageType;
            img.preserveAspect = s.preserveAspect;
        }
        Color c = s.color;
        c.a *= alphaMultiplier;
        g.color = c;
    }
}
