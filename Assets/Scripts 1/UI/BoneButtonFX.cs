using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Visual dos botões em forma de osso / lápide: muda a cor de todas as partes (corpo + pontas do osso),
/// cresce um pouco e mostra as caveiras quando o rato passa por cima ou o botão está selecionado
/// (teclado / comando). Funciona com o jogo em pausa (usa tempo real).
/// </summary>
[RequireComponent(typeof(Selectable))]
public class BoneButtonFX : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler
{
    [Tooltip("Ligado = as cores vêm do UITheme (secção Buttons). Desligado = usa as cores abaixo.")]
    public bool useTheme = true;
    public UIButtonStyle themeStyle = UIButtonStyle.Bone;

    [Tooltip("Partes que mudam de cor (corpo do osso, pontas, lápide...).")]
    public Graphic[] tintTargets;
    public Color baseColor = new Color(0.90f, 0.86f, 0.76f);
    public Color hoverColor = new Color(1f, 0.98f, 0.88f);
    public Color pressedColor = new Color(0.72f, 0.67f, 0.56f);
    public Color disabledColor = new Color(0.40f, 0.38f, 0.42f);

    [Tooltip("Texto do botão (opcional).")]
    public Graphic label;
    public Color labelColor = new Color(0.17f, 0.12f, 0.09f);
    public Color labelHoverColor = new Color(0.08f, 0.35f, 0.18f);

    [Tooltip("Caveiras que aparecem ao lado quando está selecionado (opcional).")]
    public GameObject[] hoverIcons;
    public float hoverScale = 1.06f;

    private Selectable selectable;
    private bool hovered, selected, pressed;
    private Vector3 baseScale;

    private void Awake()
    {
        selectable = GetComponent<Selectable>();
        baseScale = transform.localScale;
        Apply(true);
    }

    private void OnEnable() { hovered = pressed = false; Apply(true); }

    public void OnPointerEnter(PointerEventData e)
    {
        hovered = true;
        // O rato também passa a "selecionar" (assim teclado e rato nunca mostram dois botões acesos).
        if (selectable.IsInteractable() && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }
    public void OnPointerExit(PointerEventData e) { hovered = false; pressed = false; }
    public void OnPointerDown(PointerEventData e) { pressed = true; }
    public void OnPointerUp(PointerEventData e) { pressed = false; }
    public void OnSelect(BaseEventData e) { selected = true; }
    public void OnDeselect(BaseEventData e) { selected = false; }

    private void Update() { Apply(false); }

    private void Apply(bool instant)
    {
        if (useTheme && UITheme.Active != null)
        {
            UITheme.ButtonColors bc = UITheme.Active.Get(themeStyle);
            if (bc != null)
            {
                baseColor = bc.normal; hoverColor = bc.hover; pressedColor = bc.pressed; disabledColor = bc.disabled;
                labelColor = bc.label; labelHoverColor = bc.labelHover; hoverScale = bc.hoverScale;
            }
        }

        bool on = selectable != null && selectable.IsInteractable();
        bool lit = on && (hovered || selected);
        Color c = !on ? disabledColor : pressed ? pressedColor : lit ? hoverColor : baseColor;
        float k = instant ? 1f : 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);

        if (tintTargets != null)
            foreach (Graphic g in tintTargets)
                if (g != null) g.color = Color.Lerp(g.color, c, k);

        if (label != null)
            label.color = Color.Lerp(label.color, on ? (lit ? labelHoverColor : labelColor) : labelColor * 0.7f, k);

        float s = lit ? (pressed ? hoverScale * 0.97f : hoverScale) : 1f;
        transform.localScale = Vector3.Lerp(transform.localScale, baseScale * s, k);

        if (hoverIcons != null)
        {
            float bob = Mathf.Sin(Time.unscaledTime * 6f) * 4f;
            foreach (GameObject icon in hoverIcons)
            {
                if (icon == null) continue;
                if (icon.activeSelf != lit) icon.SetActive(lit);
                if (lit && icon.transform is RectTransform rt)
                    rt.localRotation = Quaternion.Euler(0f, 0f, bob);
            }
        }
    }
}
