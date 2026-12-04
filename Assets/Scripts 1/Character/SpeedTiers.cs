using System;
using UnityEngine;

/// <summary>
/// Sistema de tiers de velocidade do jogador (valores em SpeedTierSet).
/// O PlayerController usa MaxSpeed e Acceleration daqui. Também liga o rasto fantasma.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class SpeedTiers : MonoBehaviour
{
    public SpeedTierSet set;
    [Tooltip("Rasto mostrado nos tiers altos (opcional).")]
    public TrailRenderer trail;

    public int Tier { get; private set; }
    /// <summary>0..1: quanto falta para o próximo tier.</summary>
    public float Progress { get; private set; }
    public int TierCount => Set.tiers.Length;
    public SpeedTierSet.Tier Current => Set.tiers[Mathf.Clamp(Tier, 0, Set.tiers.Length - 1)];
    public float MaxSpeed => Current.maxSpeed;
    public float Acceleration => Current.acceleration;
    public bool IsMaxTier => Tier >= TierCount - 1;

    /// <summary>(tier antigo, tier novo)</summary>
    public event Action<int, int> TierChanged;

    private PlayerController player;
    private Rigidbody2D rb;
    private float buildTimer;
    private float slowTimer;
    private float protectUntil;
    private float dropTimer;
    private bool wasBraking;
    private SpeedTierSet fallback;

    private SpeedTierSet Set
    {
        get
        {
            if (set != null && set.tiers != null && set.tiers.Length > 0) return set;
            if (fallback == null) fallback = ScriptableObject.CreateInstance<SpeedTierSet>();
            return fallback;
        }
    }

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        rb = GetComponent<Rigidbody2D>();
        player.OnDamaged.AddListener(OnDamaged);
        if (trail != null) trail.emitting = false;
    }

    private void OnDestroy()
    {
        if (player != null) player.OnDamaged.RemoveListener(OnDamaged);
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (player.IsDead) { SetTier(0); return; }

        bool airborne = !player.IsGrounded || player.IsSwinging || player.IsMantling;
        bool protectedNow = Time.time < protectUntil; // bónus recente (ex.: salto num inimigo)
        SpeedTierSet s = Set;

        // A balançar conta a velocidade toda (o balanço é momento); no resto só a horizontal
        float speed = player.IsSwinging ? rb.linearVelocity.magnitude : Mathf.Abs(rb.linearVelocity.x);
        bool braking = !airborne && speed > 1f && Mathf.Abs(player.MoveInput) > 0.1f &&
                       Mathf.Sign(player.MoveInput) != Mathf.Sign(rb.linearVelocity.x);

        // Perder: travar / virar para trás → desce UM tier (uma vez por travagem)
        if (s.resetOnTurnAround && braking && !wasBraking && !protectedNow) DropTier(s);
        wasBraking = braking;

        // Perder: parado a sério (no chão) → volta ao primeiro tier
        if (!airborne && !protectedNow && !player.IsSliding && speed < s.loseTierBelowSpeed)
        {
            slowTimer += dt;
            if (slowTimer >= s.loseTierGrace) { SetTier(0); buildTimer = 0f; }
        }
        else slowTimer = 0f;

        // Perder: bem abaixo da velocidade do tier de baixo durante um bocado → desce UM tier
        if (Tier > 0 && !protectedNow && (!airborne || s.fillInAir))
        {
            float floor = Set.tiers[Tier - 1].maxSpeed * s.tierDropSpeedFraction;
            if (speed < floor)
            {
                dropTimer += dt;
                if (dropTimer >= s.tierDropGrace) DropTier(s);
            }
            else dropTimer = 0f;
        }
        else dropTimer = 0f;

        // Subir: enche conforme a velocidade (momento), no chão e — se ativo — no ar
        if (!IsMaxTier && (!airborne || s.fillInAir))
        {
            float need = Mathf.Max(0.01f, Current.timeToNextTier);
            float ratio = speed / Mathf.Max(0.01f, Current.maxSpeed);
            float start = Mathf.Min(s.buildThreshold, 0.99f);
            float rate = Mathf.Clamp((ratio - start) / (1f - start), 0f, Mathf.Max(1f, s.overspeedBonusMax));

            if (rate > 0f && !braking)
            {
                buildTimer += rate * dt;
                if (buildTimer >= need)
                {
                    buildTimer -= need;           // o excesso passa para o próximo tier
                    SetTier(Tier + 1);
                    buildTimer = Mathf.Min(buildTimer, Mathf.Max(0.01f, Current.timeToNextTier) * 0.5f);
                }
            }
            else if (!protectedNow)
                buildTimer = Mathf.Max(0f, buildTimer - s.buildDecay * dt);
        }

        Progress = IsMaxTier ? 1f : Mathf.Clamp01(buildTimer / Mathf.Max(0.01f, Current.timeToNextTier));
    }

    private void Update()
    {
        if (trail == null) return;
        bool on = !player.IsDead && Tier >= Set.trailFromTier;
        trail.emitting = on;
        if (on)
        {
            Color c = Current.color;
            Color themed = LevelTheme.Active != null && LevelTheme.Active.Get(LevelSlot.SpeedTrail) != null
                ? LevelTheme.Active.Get(LevelSlot.SpeedTrail).color : new Color(1, 1, 1, 0.6f);
            c.a = themed.a;
            trail.startColor = c;
            trail.endColor = new Color(c.r, c.g, c.b, 0f);
        }
    }

    /// <summary>
    /// Enche o medidor vindo de fora (ex.: saltar em cima de um inimigo).
    /// amount em tiers: 0.5 = meia barra, 1 = um tier inteiro (o excesso passa para o tier seguinte).
    /// protectTime: segundos em que não se perde o tier por estar devagar (para dar tempo de aterrar e correr).
    /// </summary>
    public void AddProgress(float amount, float protectTime = 0.75f)
    {
        if (player == null || player.IsDead || amount <= 0f) return;

        protectUntil = Mathf.Max(protectUntil, Time.time + protectTime);
        slowTimer = 0f;

        while (amount > 0f && !IsMaxTier)
        {
            float need = Mathf.Max(0.01f, Current.timeToNextTier);
            float fraction = buildTimer / need;
            float add = Mathf.Min(amount, 1f - fraction);
            buildTimer += add * need;
            amount -= add;

            if (buildTimer >= need - 0.0001f)
            {
                buildTimer = 0f;
                SetTier(Tier + 1);
            }
            else break;
        }

        Progress = IsMaxTier ? 1f : Mathf.Clamp01(buildTimer / Mathf.Max(0.01f, Current.timeToNextTier));
    }

    private void DropTier(SpeedTierSet s)
    {
        dropTimer = 0f;
        if (Tier == 0) { buildTimer = 0f; return; }
        SetTier(Tier - 1);
        buildTimer = Mathf.Max(0.01f, Current.timeToNextTier) * s.progressAfterDrop;
    }

    private void OnDamaged()
    {
        SetTier(Mathf.Max(0, Tier - Set.tiersLostOnHit));
        buildTimer = 0f;
    }

    private void SetTier(int t)
    {
        t = Mathf.Clamp(t, 0, TierCount - 1);
        if (t == Tier) return;
        int old = Tier;
        Tier = t;
        TierChanged?.Invoke(old, t);
    }
}
