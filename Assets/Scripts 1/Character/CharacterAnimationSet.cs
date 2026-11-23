using System;
using UnityEngine;

/// <summary>
/// ANIMAÇÕES DA PERSONAGEM — todas as poses e tempos, num só ficheiro.
/// Ângulos em graus, para a personagem virada para a direita. Positivo = membro roda para a frente
/// (sentido contrário aos ponteiros do relógio). O tronco e a cabeça: positivo = inclina para trás.
///
/// Como trocar: seleciona Assets/Characters/PlayerAnimations.asset e muda os números (funciona
/// em Play Mode, vês logo o resultado). Para animações feitas à mão no Unity (Animator / sprites),
/// liga "Use Animator" no PlayerController e arrasta o teu Animator para "Body Animator".
/// </summary>
[CreateAssetMenu(menuName = "Run For Your Doom/Character Animation Set", fileName = "PlayerAnimations")]
public class CharacterAnimationSet : ScriptableObject
{
    [Serializable]
    public struct Pose
    {
        public float torso, head, armFront, armBack, legFront, legBack;
    }

    [Header("Parado")]
    public Pose idle;
    public float breatheAmount = 4f;
    public float breatheSpeed = 2f;

    [Header("Correr (ciclo)")]
    [Tooltip("Graus que as pernas abrem para a frente/trás.")]
    public float legSwing = 38f;
    public float armSwing = 32f;
    public float headBob = 4f;
    [Tooltip("Graus que o corpo inclina para a frente a correr.")]
    public float runLean = 10f;
    public float bobHeight = 0.07f;
    [Tooltip("Passadas por unidade percorrida (maior = pernas mais rápidas).")]
    public float stepRate = 0.55f;
    public float runSquash = 0.04f;

    [Header("Salto - a subir")]
    public Pose jumpRise = new Pose { armFront = 150f, armBack = 120f, legFront = 50f, legBack = -25f };
    public float airStretch = 0.012f;
    public float airTilt = 6f;

    [Header("A cair")]
    public Pose fall = new Pose { armFront = 75f, armBack = 55f, legFront = 22f, legBack = -12f };
    public float flailAmount = 10f;
    public float flailSpeed = 22f;

    [Header("Aterrar")]
    public float landSquash = 0.22f;
    public float landTime = 0.12f;

    [Header("Deslizar")]
    public Pose slide = new Pose { head = -25f, armFront = 150f, armBack = 130f, legFront = 12f, legBack = -6f };
    public float slideBodyAngle = 72f;
    [Tooltip("Quanto o corpo desce (fração de meia altura).")]
    public float slideDrop = 0.62f;

    [Header("Saltar obstáculo (vault)")]
    public Pose vault = new Pose { armFront = 80f, armBack = 70f, legFront = 70f, legBack = 50f };
    public float vaultBodyAngle = -35f;

    [Header("Trepar")]
    public float climbArmBase = 150f;
    public float climbArmAmount = 30f;
    public float climbLegAmount = 35f;
    [Tooltip("Meias-voltas do ciclo de trepar durante a subida.")]
    public float climbCycles = 3f;
    public float climbBodyAngle = -12f;

    [Header("Balançar na corda")]
    public Pose swing = new Pose { head = -10f, armFront = 180f, armBack = 170f, legFront = 15f, legBack = -10f };
    [Tooltip("Quanto as pernas ficam para trás com a velocidade do balanço.")]
    public float swingLegTrail = 2.5f;
    public float swingTrailMax = 40f;

    [Header("Morte (se não se desfizer em peças)")]
    public Pose dead = new Pose { armFront = 100f, armBack = 80f, legFront = 20f, legBack = 5f };
    public float deadBodyAngle = 85f;
    public float deadDrop = 0.7f;

    [Header("Suavidade (maior = mais rápido)")]
    public float limbSmoothing = 25f;
    public float bodySmoothing = 20f;
    public float bodyRotationSmoothing = 16f;
}
