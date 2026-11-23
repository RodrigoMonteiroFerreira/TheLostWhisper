using System;
using UnityEngine;

/// <summary>
/// Aplica um CharacterSkin às partes do corpo (Player/Body). Cada parte tem uma "caixa"
/// (tamanho em unidades) e o sprite escolhido é encaixado nela, por isso qualquer imagem serve
/// e as animações / colisões continuam iguais. Funciona também fora do Play Mode.
/// </summary>
[ExecuteAlways]
public class CharacterSkinApplier : MonoBehaviour
{
    [Serializable]
    public class Slot
    {
        [Tooltip("SpriteRenderer desta parte (o quadrado pendurado na articulação).")]
        public SpriteRenderer renderer;
        [Tooltip("Tamanho da parte em unidades do mundo.")]
        public Vector2 boxSize = Vector2.one;
        [Tooltip("Centro da caixa, relativo à articulação (pescoço, ombro, anca...).")]
        public Vector2 boxCenter;
    }

    public CharacterSkin skin;
    public Slot head = new Slot();
    public Slot eye = new Slot();
    public Slot torso = new Slot();
    public Slot armFront = new Slot();
    public Slot armBack = new Slot();
    public Slot legFront = new Slot();
    public Slot legBack = new Slot();

    private void OnEnable()
    {
        CharacterSkin.Changed += Apply;
        Apply();
    }

    private void OnDisable() { CharacterSkin.Changed -= Apply; }

    private void OnValidate()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall += Apply;
#endif
    }

    public void Apply()
    {
        if (this == null || skin == null) return;
        Fit(head, skin.head);
        Fit(eye, skin.eye);
        Fit(torso, skin.torso);
        Fit(armFront, skin.armFront);
        Fit(armBack, skin.armBack);
        Fit(legFront, skin.legFront);
        Fit(legBack, skin.legBack);
    }

    private static void Fit(Slot slot, CharacterSkin.Part part)
    {
        if (slot == null || slot.renderer == null || part == null) return;
        SpriteRenderer sr = slot.renderer;
        sr.color = part.color;
        sr.enabled = part.sprite != null;   // sem sprite = parte escondida (ex.: sem olho)
        if (part.sprite == null) return;
        sr.sprite = part.sprite;
        sr.drawMode = SpriteDrawMode.Simple;

        // Encaixa o sprite na caixa: escala = tamanho da caixa / tamanho do sprite.
        Vector2 native = part.sprite.bounds.size;
        if (native.x <= 0f || native.y <= 0f) return;
        Vector2 scale = new Vector2(slot.boxSize.x / native.x, slot.boxSize.y / native.y);
        if (part.preserveAspect) scale.x = scale.y = Mathf.Min(scale.x, scale.y);

        // Mantém o sprite centrado na caixa, mesmo que o pivot do sprite não seja o centro.
        Transform t = sr.transform;
        t.localScale = new Vector3(scale.x, scale.y, 1f);
        Vector2 pivotOffset = Vector2.Scale(part.sprite.bounds.center, scale);
        t.localPosition = new Vector3(slot.boxCenter.x - pivotOffset.x, slot.boxCenter.y - pivotOffset.y, t.localPosition.z);
    }
}
