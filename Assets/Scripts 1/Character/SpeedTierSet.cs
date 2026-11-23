using System;
using UnityEngine;

/// <summary>
/// NÍVEIS DE VELOCIDADE (tiers) — afinar aqui, sem mexer em código.
///
/// Como funciona: a correr no máximo do tier atual (e a carregar na direção em que vais),
/// enche-se a barra; ao encher, sobes de tier (mais velocidade máxima). Parar / bater numa parede
/// volta ao primeiro tier; levar dano tira tiers. No ar, a balançar ou a trepar o tier mantém-se.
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
        new Tier { name = "JOG",      maxSpeed = 8f,    acceleration = 45f, timeToNextTier = 1.0f, color = new Color(0.90f, 0.86f, 0.76f) },
        new Tier { name = "RUN",      maxSpeed = 10f,   acceleration = 35f, timeToNextTier = 1.4f, color = new Color(0.60f, 0.95f, 0.70f) },
        new Tier { name = "SPRINT",   maxSpeed = 12f,   acceleration = 28f, timeToNextTier = 1.8f, color = new Color(0.49f, 1.00f, 0.70f) },
        new Tier { name = "DOOM RUN", maxSpeed = 14.5f, acceleration = 22f, timeToNextTier = 0f,   color = new Color(0.95f, 0.35f, 0.30f) },
    };

    [Header("Subir de tier")]
    [Tooltip("Fração da velocidade máxima do tier a partir da qual a barra enche.")]
    [Range(0.5f, 1f)] public float buildThreshold = 0.92f;
    [Tooltip("Sem carregar para a frente, a barra esvazia a esta velocidade (por segundo).")]
    public float buildDecay = 1f;

    [Header("Perder tier")]
    [Tooltip("Abaixo desta velocidade (no chão) volta ao primeiro tier.")]
    public float loseTierBelowSpeed = 3f;
    [Tooltip("Segundos abaixo dessa velocidade antes de perder o tier (tolerância).")]
    public float loseTierGrace = 0.2f;
    [Tooltip("Tiers perdidos ao levar dano.")]
    public int tiersLostOnHit = 1;
    [Tooltip("Travar / virar para o lado contrário (no chão) volta ao primeiro tier.")]
    public bool resetOnTurnAround = true;

    [Header("Efeitos")]
    [Tooltip("A partir deste tier aparece o rasto fantasma (0 = sempre).")]
    public int trailFromTier = 2;
}
