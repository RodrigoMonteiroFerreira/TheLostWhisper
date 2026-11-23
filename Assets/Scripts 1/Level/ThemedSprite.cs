using UnityEngine;

/// <summary>
/// Liga um SpriteRenderer do nível a um slot do LevelTheme (sprite, cor, modo de desenho).
/// O tamanho (para Tiled/Sliced) e a posição ficam como estão: só muda o visual.
/// Para trocar, edita Assets/Resources/LevelTheme.asset — não aqui.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(SpriteRenderer))]
public class ThemedSprite : MonoBehaviour
{
    public LevelSlot slot;
    [Range(0f, 1f)] public float alphaMultiplier = 1f;
    [Tooltip("Opcional: usa outro tema só nesta peça.")]
    public LevelTheme themeOverride;

    private void OnEnable()
    {
        LevelTheme.Changed += Apply;
        Apply();
    }

    private void OnDisable() { LevelTheme.Changed -= Apply; }

    public void Apply()
    {
        if (this == null) return;
        LevelTheme theme = themeOverride != null ? themeOverride : LevelTheme.Active;
        if (theme == null) return;
        LevelTheme.SlotStyle s = theme.Get(slot);
        if (s == null) return;

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        Vector2 size = sr.size;
        Vector3 scale = transform.localScale;   // o Unity mexe na escala ao trocar o draw mode no editor
        if (sr.sprite != s.sprite) sr.sprite = s.sprite;
        if (sr.drawMode != s.drawMode) sr.drawMode = s.drawMode;
        transform.localScale = scale;
        if (s.drawMode != SpriteDrawMode.Simple) sr.size = size;
        Color c = s.color;
        c.a *= alphaMultiplier;
        sr.color = c;
    }
}
