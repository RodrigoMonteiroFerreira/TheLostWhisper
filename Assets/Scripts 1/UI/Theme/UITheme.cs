using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cada peça visual dos menus tem um "slot" no tema.
/// IMPORTANTE: slots novos acrescentam-se SEMPRE NO FIM (os existentes são guardados por número).
/// </summary>
public enum UISlot
{
    // Fundo do cemitério (menu principal)
    Sky, SkyMid, SkyLow, Star, Moon, MoonGlow, MoonHalo, MoonCrater, Bat, HillFar, HillNear,
    DeadTree, Fence, Ground, Grass, Fog, Vignette, Grave, GraveTop, Cross, MenuSkeleton,
    // Botões e decoração
    ButtonBody, ButtonEnd, ButtonIcon, Divider, DividerEnd,
    TombstoneBody, TombstoneTop, Dirt, Crack, Moss,
    // Painéis
    PanelEdge, PanelSlab, PanelIcon, PauseOverlay, PauseSkull,
    // Nível bloqueado
    LockShade, LockShadeTop, Chain, LockBody, LockShackle, LockHole, Keyhole,
    // Controlos das opções
    SliderBackground, SliderFill, SliderHandle, ToggleBackground, ToggleCheck,
    DropdownBackground, DropdownArrow, DropdownList, DropdownItem, DropdownCheck, ScrollbarBackground, ScrollbarHandle,
    // HUD de velocidade (acrescentado depois)
    SpeedPanel, SpeedPip, SpeedPipLit, SpeedBarBack, SpeedBarFill,
}

public enum UITextStyle { Title, ButtonLabel, Engraved, RowLabel, Locked, DropdownText, HUDLabel }
public enum UIButtonStyle { Bone, Tombstone }

/// <summary>
/// TEMA DA INTERFACE — o único sítio onde se trocam imagens, cores e fontes dos menus.
///
/// Como trocar um elemento:
///  1) Seleciona Assets/Resources/UITheme.asset.
///  2) Em "Slots", procura o elemento (ex.: ButtonBody = corpo dos botões, Moon = lua).
///  3) Arrasta o teu sprite para "Sprite" e/ou muda a "Color". Todos os menus atualizam logo.
/// Textos: "Text Styles" (fonte, material, cor). Cores dos botões ao passar o rato: "Buttons".
/// Podes ter vários temas: cria outro (Create > Run For Your Doom > UI Theme), chama-lhe "UITheme"
/// e põe-no numa pasta Resources, ou arrasta-o para o campo "Theme Override" de um elemento.
/// </summary>
[CreateAssetMenu(menuName = "Run For Your Doom/UI Theme", fileName = "UITheme")]
public class UITheme : ScriptableObject
{
    [Serializable]
    public class SlotStyle
    {
        public UISlot slot;
        public Sprite sprite;
        public Color color = Color.white;
        [Tooltip("Simple = imagem esticada. Sliced = 9-slice (precisa de bordas no sprite). Tiled = repetida.")]
        public Image.Type imageType = Image.Type.Simple;
        public bool preserveAspect;
    }

    [Serializable]
    public class TextStyleDef
    {
        public UITextStyle style;
        public TMP_FontAsset font;
        [Tooltip("Material da fonte (contorno, brilho...). Vazio = material normal da fonte.")]
        public Material material;
        public Color color = Color.white;
        public FontStyles fontStyle = FontStyles.Bold;
        public float characterSpacing;
    }

    [Serializable]
    public class ButtonColors
    {
        public UIButtonStyle style;
        public Color normal = Color.white;
        public Color hover = Color.white;
        public Color pressed = Color.gray;
        public Color disabled = Color.gray;
        public Color label = Color.black;
        public Color labelHover = Color.black;
        [Tooltip("Quanto o botão cresce com o rato por cima.")]
        public float hoverScale = 1.06f;
    }

    public List<SlotStyle> slots = new List<SlotStyle>();
    public List<TextStyleDef> textStyles = new List<TextStyleDef>();
    public List<ButtonColors> buttons = new List<ButtonColors>();

    /// <summary>Disparado quando o tema muda (os elementos voltam a aplicar o visual).</summary>
    public static event Action Changed;

    private static UITheme active;
    public static UITheme Active
    {
        get
        {
            if (active == null) active = Resources.Load<UITheme>("UITheme");
            return active;
        }
    }

    private Dictionary<UISlot, SlotStyle> slotMap;
    private Dictionary<UITextStyle, TextStyleDef> textMap;
    private Dictionary<UIButtonStyle, ButtonColors> buttonMap;

    public SlotStyle Get(UISlot slot)
    {
        if (slotMap == null) { slotMap = new Dictionary<UISlot, SlotStyle>(); foreach (var s in slots) slotMap[s.slot] = s; }
        slotMap.TryGetValue(slot, out var r);
        return r;
    }

    public TextStyleDef Get(UITextStyle style)
    {
        if (textMap == null) { textMap = new Dictionary<UITextStyle, TextStyleDef>(); foreach (var s in textStyles) textMap[s.style] = s; }
        textMap.TryGetValue(style, out var r);
        return r;
    }

    public ButtonColors Get(UIButtonStyle style)
    {
        if (buttonMap == null) { buttonMap = new Dictionary<UIButtonStyle, ButtonColors>(); foreach (var s in buttons) buttonMap[s.style] = s; }
        buttonMap.TryGetValue(style, out var r);
        return r;
    }

    /// <summary>Garante que existe uma entrada para cada slot/estilo (útil depois de acrescentar slots novos).</summary>
    public void EnsureAllEntries()
    {
        foreach (UISlot s in Enum.GetValues(typeof(UISlot)))
            if (!slots.Exists(x => x.slot == s)) slots.Add(new SlotStyle { slot = s });
        foreach (UITextStyle s in Enum.GetValues(typeof(UITextStyle)))
            if (!textStyles.Exists(x => x.style == s)) textStyles.Add(new TextStyleDef { style = s });
        foreach (UIButtonStyle s in Enum.GetValues(typeof(UIButtonStyle)))
            if (!buttons.Exists(x => x.style == s)) buttons.Add(new ButtonColors { style = s });
        Invalidate();
    }

    public void Invalidate()
    {
        slotMap = null; textMap = null; buttonMap = null;
    }

    public static void RaiseChanged() { Changed?.Invoke(); }

    private void OnEnable() { Invalidate(); }

    private void OnValidate()
    {
        Invalidate();
#if UNITY_EDITOR
        // Aplicar fora do OnValidate (o Unity não deixa mexer noutros componentes aqui dentro).
        UnityEditor.EditorApplication.delayCall += RaiseChanged;
#else
        RaiseChanged();
#endif
    }
}
