using System;
using UnityEngine;

/// <summary>
/// NÍVEIS DE VELOCIDADE (tiers) — afinar aqui, sem mexer em código.
///
/// Como funciona (momento): quanto mais depressa vais, mais depressa enche a barra — no chão, no ar
/// ou a balançar. Ao encher, sobes de tier (mais velocidade máxima). Abrandar muito faz descer UM tier
/// de cada vez; parar a sério volta ao primeiro tier; levar dano tira tiers.
/// </summary>
[CreateAssetMenu(menuName = "Run For Your Doom/Speed Tier Set", fileName = "SpeedTiers")]
public class SpeedTierSet : ScriptableObject
{
    [Serializable]
    public class Tier
    {
        public string name = "JOG";
        [Tooltip("Velocidade máxima neste tier (unidades por segundo).")]
        public float maxSpeed = 8f;
        [Tooltip("Aceleração no chão até essa velocidade.")]
        public float acceleration = 45f;
        [Tooltip("Segundos a correr no máximo para subir ao próximo tier.")]
        public float timeToNextTier = 1f;
        [Tooltip("Cor do rasto / do medidor neste tier.")]
        public Color color = Color.white;
    }

    public Tier[] tiers =
    {
        new Tier { name = "JOG",      maxSpeed = 8f,    acceleration = 45f, timeToNextTier = 0.8f, color = new Color(0.90f, 0.86f, 0.76f) },
        new Tier { name = "RUN",      maxSpeed = 10f,   acceleration = 35f, timeToNextTier = 1.1f, color = new Color(0.60f, 0.95f, 0.70f) },
        new Tier { name = "SPRINT",   maxSpeed = 12f,   acceleration = 28f, timeToNextTier = 1.4f, color = new Color(0.49f, 1.00f, 0.70f) },
        new Tier { name = "DOOM RUN", maxSpeed = 14.5f, acceleration = 22f, timeToNextTier = 0f,   color = new Color(0.95f, 0.35f, 0.30f) },
    };

    [Header("Subir de tier (momento)")]
    [Tooltip("Fração da velocidade máxima do tier a partir da qual a barra começa a encher. " +
             "Quanto mais rápido, mais depressa enche (no máximo do tier enche ao ritmo de 'Time To Next Tier').")]
    [Range(0.2f, 1f)] public float buildThreshold = 0.55f;
    [Tooltip("Acima da velocidade máxima (quedas, balanço, stomp) enche até este multiplicador.")]
    public float overspeedBonusMax = 2f;
    [Tooltip("A velocidade no ar / a balançar também enche a barra.")]
    public bool fillInAir = true;
    [Tooltip("Abaixo do limiar, a barra esvazia a esta velocidade (segundos de barra por segundo).")]
    public float buildDecay = 0.5f;

    [Header("Perder tier")]
    [Tooltip("Abaixo desta velocidade (no chão) volta ao primeiro tier — parar a sério.")]
    public float loseTierBelowSpeed = 2f;
    [Tooltip("Segundos parado antes de voltar ao primeiro tier (tolerância).")]
    public float loseTierGrace = 0.4f;
    [Tooltip("Desce UM tier se a velocidade ficar abaixo desta fração da velocidade máxima do tier de baixo.")]
    [Range(0.2f, 1f)] public float tierDropSpeedFraction = 0.75f;
    [Tooltip("Segundos devagar antes de descer um tier.")]
    public float tierDropGrace = 0.5f;
    [Tooltip("Ao descer um tier, a barra do tier de baixo fica com esta fração (não começa do zero).")]
    [Range(0f, 1f)] public float progressAfterDrop = 0.5f;
    [Tooltip("Tiers perdidos ao levar dano.")]
    public int tiersLostOnHit = 1;
    [Tooltip("Travar / virar para o lado contrário (no chão) faz perder um tier.")]
    public bool resetOnTurnAround = true;

    [Header("Efeitos")]
    [Tooltip("A partir deste tier aparece o rasto fantasma (0 = sempre).")]
    public int trailFromTier = 2;
}
