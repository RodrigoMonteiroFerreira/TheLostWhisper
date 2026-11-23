using TMPro;
using UnityEngine;

/// <summary>
/// Liga um texto TextMeshPro a um estilo do UITheme (fonte, material, cor, estilo, espaçamento).
/// O tamanho e o conteúdo do texto continuam a ser editados no próprio texto.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(TMP_Text))]
public class ThemedText : MonoBehaviour
{
    public UITextStyle style;
    [Tooltip("Mantém o negrito/itálico deste texto em vez do estilo do tema.")]
    public bool keepFontStyle;
    [Tooltip("Opcional: usa outro tema só neste texto.")]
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
        UITheme.TextStyleDef s = theme.Get(style);
        if (s == null) return;

        TMP_Text t = GetComponent<TMP_Text>();
        if (s.font != null) t.font = s.font;
        if (s.material != null) t.fontSharedMaterial = s.material;
        else if (t.font != null) t.fontSharedMaterial = t.font.material;
        t.color = s.color;
        if (!keepFontStyle) t.fontStyle = s.fontStyle;
        t.characterSpacing = s.characterSpacing;
    }
}
