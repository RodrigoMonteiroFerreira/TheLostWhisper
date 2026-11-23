using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cada peça visual dos níveis tem um "slot" no tema do nível.
/// IMPORTANTE: slots novos acrescentam-se SEMPRE NO FIM (os existentes são guardados por número).
/// </summary>
public enum LevelSlot
{
    GroundFill, GroundTop, Stone, StoneTop, Spikes, HookRing, ExitDoor, ExitGlow,
    BgMoon, BgMoonGlow, BgHillsFar, BgGraves, BgFog, BgAbyss,
    SpeedTrail, CameraBackground,
}

/// <summary>
/// TEMA DOS NÍVEIS — o único sítio onde se trocam as imagens e cores do jogo em si.
///
/// Como trocar: seleciona Assets/Resources/LevelTheme.asset, procura o slot
/// (ex.: GroundFill = terra, GroundTop = relva por cima, Stone = blocos de pedra, Spikes = espinhos)
/// e arrasta o teu sprite / muda a cor. Os níveis atualizam logo.
/// Sprites que se repetem (chão, pedra, relva...) devem usar Draw Mode = Tiled e, no import,
/// Mesh Type = Full Rect e Wrap Mode = Repeat.
/// </summary>
[CreateAssetMenu(menuName = "Run For Your Doom/Level Theme", fileName = "LevelTheme")]
public class LevelTheme : ScriptableObject
{
    [Serializable]
    public class SlotStyle
    {
        public LevelSlot slot;
        public Sprite sprite;
        public Color color = Color.white;
        [Tooltip("Simple = um sprite. Tiled = repetido (chão, pedra). Sliced = esticado (porta).")]
        public SpriteDrawMode drawMode = SpriteDrawMode.Simple;
    }

    public List<SlotStyle> slots = new List<SlotStyle>();

    public static event Action Changed;

    private static LevelTheme active;
    public static LevelTheme Active
    {
        get
        {
            if (active == null) active = Resources.Load<LevelTheme>("LevelTheme");
            return active;
        }
    }

    private Dictionary<LevelSlot, SlotStyle> map;

    public SlotStyle Get(LevelSlot slot)
    {
        if (map == null) { map = new Dictionary<LevelSlot, SlotStyle>(); foreach (var s in slots) map[s.slot] = s; }
        map.TryGetValue(slot, out var r);
        return r;
    }

    public void EnsureAllEntries()
    {
        foreach (LevelSlot s in Enum.GetValues(typeof(LevelSlot)))
            if (!slots.Exists(x => x.slot == s)) slots.Add(new SlotStyle { slot = s });
        map = null;
    }

    public void Invalidate() { map = null; }
    public static void RaiseChanged() { Changed?.Invoke(); }

    private void OnEnable() { map = null; }

    private void OnValidate()
    {
        map = null;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall += RaiseChanged;
#else
        RaiseChanged();
#endif
    }
}
