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

        float speed = Mathf.Abs(rb.linearVelocity.x);
        bool busy = !player.IsGrounded || player.IsSwinging || player.IsMantling; // no ar o tier mantém-se
        SpeedTierSet s = Set;

        // Perder: travar / virar para trás
        if (s.resetOnTurnAround && !busy && speed > 1f && Mathf.Abs(player.MoveInput) > 0.1f &&
            Mathf.Sign(player.MoveInput) != Mathf.Sign(rb.linearVelocity.x))
        {
            SetTier(0);
            buildTimer = 0f;
        }

        // Perder: parado / bateu numa parede
        if (!busy && !player.IsSliding && speed < s.loseTierBelowSpeed)
        {
            slowTimer += dt;
            if (slowTimer >= s.loseTierGrace) { SetTier(0); buildTimer = 0f; }
        }
        else slowTimer = 0f;

        // Subir: no máximo do tier, a empurrar para a frente
        if (!busy && !IsMaxTier)
        {
            bool atTop = speed >= Current.maxSpeed * s.buildThreshold;
            if (player.IsPushingForward && atTop)
            {
                buildTimer += dt;
                if (buildTimer >= Mathf.Max(0.01f, Current.timeToNextTier))
                {
                    buildTimer = 0f;
                    SetTier(Tier + 1);
                }
            }
            else if (!player.IsPushingForward)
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
