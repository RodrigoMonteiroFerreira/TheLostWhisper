using System;
using UnityEngine;

/// <summary>
/// ASPETO DA PERSONAGEM — um sprite e uma cor por parte do corpo.
///
/// Como trocar: seleciona Assets/Characters/PlayerSkin.asset e arrasta o teu sprite para a parte
/// (ex.: "Head"). O sprite é encaixado automaticamente no tamanho dessa parte (a física não muda).
/// Para um desenho que não é branco, põe a cor a branco para não o tingir.
/// Podes criar vários (Create > Run For Your Doom > Character Skin) e trocar no componente
/// "Character Skin Applier" do objeto Player/Body.
/// </summary>
[CreateAssetMenu(menuName = "Run For Your Doom/Character Skin", fileName = "PlayerSkin")]
public class CharacterSkin : ScriptableObject
{
    [Serializable]
    public class Part
    {
        public Sprite sprite;
        public Color color = Color.white;
        [Tooltip("Mantém a proporção do sprite dentro da caixa da parte (em vez de esticar).")]
        public bool preserveAspect;
    }

    public Part head = new Part();
    public Part eye = new Part();
    public Part torso = new Part();
    public Part armFront = new Part();
    public Part armBack = new Part();
    public Part legFront = new Part();
    public Part legBack = new Part();

    public static event Action Changed;

    private void OnValidate()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall += () => Changed?.Invoke();
#else
        Changed?.Invoke();
#endif
    }
}
