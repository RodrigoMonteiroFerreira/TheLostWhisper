using UnityEngine;

/// <summary>
/// Inimigo "investida": patrulha, quando vê o jogador prepara-se (aviso visual)
/// e carrega em linha reta a alta velocidade. Se bater numa parede fica atordoado
/// (janela para o jogador o atacar). Pára à beira de precipícios.
/// Estados: Patrol → Windup → Charge → (Stunned | Recover) → Patrol/Windup … → Dead
/// Requer Rigidbody2D (Freeze Rotation Z), Collider2D e Health.
/// O jogador tem de ter a Tag "Player" e o script PlayerController.
/// Parâmetros do Animator (opcionais): float "Speed", triggers "Windup", "Charge", "Stunned", "Hurt", "Die".
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Health))]
public class ChargerEnemy : MonoBehaviour
{
    public enum State { Patrol, Windup, Charge, Stunned, Recover, Dead }

    [Header("Patrulha")]
    [SerializeField] private float patrolSpeed = 1.2f;
    [SerializeField] private float patrolDistance = 3f;

    [Header("Deteção")]
    [SerializeField] private float detectionRange = 7f;
    [SerializeField] private float maxHeightDifference = 1.5f;
    [Tooltip("Se ativo, só deteta o jogador se não houver parede no meio.")]
    [SerializeField] private bool requireLineOfSight = true;

    [Header("Investida")]
    [Tooltip("Tempo de aviso antes de carregar (o jogador deve ter tempo de reagir).")]
    [SerializeField] private float windupTime = 0.6f;
    [SerializeField] private float chargeSpeed = 9f;
    [SerializeField] private float maxChargeDistance = 10f;
    [SerializeField] private float maxChargeTime = 2f;
    [SerializeField] private int chargeDamage = 20;
    [SerializeField] private Vector2 knockback = new Vector2(8f, 5f);

    [Header("Depois da investida")]
    [Tooltip("Atordoado ao bater numa parede.")]
    [SerializeField] private float stunTime = 1.5f;
    [Tooltip("Pausa depois de uma investida normal (sem bater).")]
    [SerializeField] private float recoverTime = 0.8f;
    [SerializeField] private float chargeCooldown = 1.5f;

    [Header("Dano por contacto (fora da investida)")]
    [SerializeField] private float contactRange = 0.9f;
    [SerializeField] private int contactDamage = 5;
    [SerializeField] private float contactInterval = 0.8f;

    [Header("Salto em cima (stomp)")]
    [Tooltip("Velocidade para cima dada ao jogador ao saltar na cabeça (o salto normal é 13).")]
    [SerializeField] private float stompBounce = 16f;
    [Tooltip("Multiplicador se o jogador estiver a carregar no botão de saltar.")]
    [SerializeField] private float stompHoldMultiplier = 1.25f;
    [Tooltip("Medidor de tier ganho (em tiers: 0.5 = meia barra).")]
    [SerializeField] private float stompMeterGain = 0.5f;
    [Tooltip("Multiplicador do medidor se o inimigo estiver a meio da investida (mais arriscado).")]
    [SerializeField] private float chargingMeterMultiplier = 2f;
    [Tooltip("Segundos até o mesmo inimigo voltar a dar medidor (evita ganhar infinito a saltitar).")]
    [SerializeField] private float meterCooldown = 2f;
    [SerializeField] private float stompStunTime = 0.8f;
    [SerializeField] private int stompDamage = 0;
    [Tooltip("Quanto abaixo do topo da cabeça os pés ainda contam como 'em cima'.")]
    [SerializeField] private float stompTolerance = 0.6f;
    [Tooltip("Quanto acima do topo da cabeça os pés já contam (apanha quedas rápidas).")]
    [SerializeField] private float stompAboveAllowance = 0.35f;
    [Tooltip("Margem extra para os lados da cabeça.")]
    [SerializeField] private float stompWidthMargin = 0.35f;

    [Header("Stomp durante a investida (caixa maior)")]
    [SerializeField] private float chargingStompTolerance = 1.0f;
    [SerializeField] private float chargingStompAboveAllowance = 0.7f;
    [SerializeField] private float chargingStompWidthMargin = 0.8f;
    [Tooltip("Durante a investida também conta se o jogador ainda estiver a subir devagar (perto do topo do salto).")]
    [SerializeField] private float chargingMaxRiseSpeed = 3f;

    [Header("Sensores")]
    [Tooltip("Layers que contam como chão/parede.")]
    [SerializeField] private LayerMask groundLayers = 1; // Default
    [SerializeField] private float wallCheckDistance = 0.15f;
    [SerializeField] private float ledgeCheckDepth = 0.6f;

    [Header("Aviso visual")]
    [SerializeField] private Color windupColor = new Color(1f, 0.35f, 0.35f);
    [SerializeField] private float shakeAmount = 0.05f;

    [Header("Morte")]
    [SerializeField] private float destroyDelay = 2f;

    public State CurrentState => state;

    private Rigidbody2D rb;
    private Animator anim;
    private Health health;
    private Collider2D col;
    private SpriteRenderer sprite;
    private Color baseColor = Color.white;

    private Transform player;
    private PlayerController playerCtrl;
    private Rigidbody2D playerRb;
    private Collider2D playerCol;

    private State state = State.Patrol;
    private float stateTimer;
    private float startX;
    private int facing = 1;
    private int chargeDir = 1;
    private float chargeStartX;
    private bool hitPlayerThisCharge;
    private float nextChargeTime;
    private float nextContactTime;
    private Vector3 spriteBaseLocalPos;
    private Vector3 spriteBaseScale;
    private float currentStunTime;
    private float nextStompTime;
    private float nextMeterTime;
    private float squashTimer;
    private const float SquashDuration = 0.18f;

    private readonly RaycastHit2D[] hitBuffer = new RaycastHit2D[8];

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        health = GetComponent<Health>();
        col = GetComponent<Collider2D>();
        if (col == null) col = GetComponentInChildren<Collider2D>(); // nos prefabs o collider está num filho
        sprite = GetComponentInChildren<SpriteRenderer>();
        if (sprite != null)
        {
            baseColor = sprite.color;
            spriteBaseLocalPos = sprite.transform.localPosition;
            spriteBaseScale = sprite.transform.localScale;
        }

        rb.freezeRotation = true;
        health.OnDied.AddListener(Die);
        health.OnDamaged.AddListener(OnHurt);
    }

    private void Start()
    {
        startX = transform.position.x;
        facing = transform.localScale.x >= 0 ? 1 : -1;

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            playerCtrl = p.GetComponent<PlayerController>();
            if (playerCtrl == null) playerCtrl = p.GetComponentInParent<PlayerController>();
            playerRb = playerCtrl != null ? playerCtrl.GetComponent<Rigidbody2D>() : null;
            playerCol = playerCtrl != null ? playerCtrl.GetComponent<Collider2D>() : null;
        }

        if (playerCtrl == null)
            Debug.LogWarning("ChargerEnemy: não encontrei o PlayerController no objeto com a Tag 'Player'.", this);
    }

    // ---------- Máquina de estados ----------

    private void ChangeState(State next)
    {
        ExitState(state);
        state = next;
        stateTimer = 0f;
        EnterState(next);
    }

    private void EnterState(State s)
    {
        switch (s)
        {
            case State.Windup:
                SetVelocityX(0f);
                if (player != null) Face(player.position.x > transform.position.x ? 1 : -1);
                if (anim != null) anim.SetTrigger("Windup");
                break;

            case State.Charge:
                chargeDir = facing;
                chargeStartX = transform.position.x;
                hitPlayerThisCharge = false;
                SetPassThroughPlayer(true); // atravessa o jogador em vez de o esmagar contra a parede
                if (anim != null) anim.SetTrigger("Charge");
                break;

            case State.Stunned:
                SetVelocityX(0f);
                if (anim != null) anim.SetTrigger("Stunned");
                break;

            case State.Recover:
                SetVelocityX(0f);
                break;
        }
    }

    private void ExitState(State s)
    {
        switch (s)
        {
            case State.Windup:
                ResetVisuals();
                break;

            case State.Charge:
                SetPassThroughPlayer(false);
                nextChargeTime = Time.time + chargeCooldown;
                startX = transform.position.x; // patrulha à volta de onde parou
                break;
        }
    }

    private void Update()
    {
        if (state == State.Dead) return;

        stateTimer += Time.deltaTime;

        switch (state)
        {
            case State.Patrol:
                if (CanSeePlayer() && Time.time >= nextChargeTime) ChangeState(State.Windup);
                break;

            case State.Windup:
                AnimateWindup();
                if (stateTimer >= windupTime) ChangeState(State.Charge);
                break;

            case State.Stunned:
                if (stateTimer >= currentStunTime) ChangeState(State.Recover);
                break;

            case State.Recover:
                if (stateTimer >= recoverTime) ChangeState(State.Patrol);
                break;
        }

        if (state != State.Charge) TryContactDamage();
        AnimateSquash();

        if (anim != null) anim.SetFloat("Speed", Mathf.Abs(rb.linearVelocity.x));
    }

    private void FixedUpdate()
    {
        if (state == State.Dead) return;
        if (TryStomp()) return;

        switch (state)
        {
            case State.Patrol:
                FixedPatrol();
                break;

            case State.Charge:
                FixedCharge();
                break;

            default:
                SetVelocityX(0f);
                break;
        }
    }

    private void FixedPatrol()
    {
        float x = transform.position.x;
        if (x >= startX + patrolDistance) Face(-1);
        else if (x <= startX - patrolDistance) Face(1);

        // Vira-se em paredes e precipícios
        if (WallAhead(facing) || !GroundAhead(facing)) Face(-facing);

        SetVelocityX(facing * patrolSpeed);
    }

    private void FixedCharge()
    {
        if (WallAhead(chargeDir))
        {
            currentStunTime = stunTime;
            ChangeState(State.Stunned); // bateu na parede → vulnerável
            return;
        }

        bool tooFar = Mathf.Abs(transform.position.x - chargeStartX) >= maxChargeDistance;
        if (!GroundAhead(chargeDir) || tooFar || stateTimer >= maxChargeTime)
        {
            ChangeState(State.Recover);
            return;
        }

        SetVelocityX(chargeDir * chargeSpeed);
        TryChargeHit();
    }

    // ---------- Combate ----------

    private bool PlayerValid() => player != null && playerCtrl != null && !playerCtrl.IsDead;

    private bool CanSeePlayer()
    {
        if (!PlayerValid()) return false;

        Vector2 toPlayer = player.position - transform.position;
        if (Mathf.Abs(toPlayer.y) > maxHeightDifference) return false;
        if (Mathf.Abs(toPlayer.x) > detectionRange) return false;

        if (requireLineOfSight && CastIgnoringSelf(transform.position, toPlayer.normalized, toPlayer.magnitude))
            return false;

        return true;
    }

    private void TryChargeHit()
    {
        if (hitPlayerThisCharge || !PlayerValid()) return;
        if (Vector2.Distance(transform.position, player.position) > contactRange) return;

        hitPlayerThisCharge = true;
        playerCtrl.TakeDamage(chargeDamage);

        if (playerRb != null && playerRb.bodyType == RigidbodyType2D.Dynamic)
            playerRb.linearVelocity = new Vector2(chargeDir * knockback.x, knockback.y);

        // Atravessa o jogador e continua a investida (como um touro)
    }

    /// <summary>
    /// O jogador caiu em cima da cabeça: impulso para cima + medidor de tier + atordoa o inimigo.
    /// </summary>
    private bool TryStomp()
    {
        if (!PlayerValid() || playerCol == null || playerRb == null || col == null) return false;
        if (Time.time < nextStompTime) return false;

        // Durante a investida a caixa é maior (o inimigo passa rápido por baixo do jogador)
        bool wasCharging = state == State.Charge || state == State.Windup;
        float width = wasCharging ? chargingStompWidthMargin : stompWidthMargin;
        float below = wasCharging ? chargingStompTolerance : stompTolerance;
        float above = wasCharging ? chargingStompAboveAllowance : stompAboveAllowance;
        float maxRise = wasCharging ? chargingMaxRiseSpeed : 0.5f;

        if (playerRb.linearVelocity.y > maxRise) return false; // a cair, pousado ou perto do topo do salto

        Bounds pb = playerCol.bounds;
        Bounds eb = col.bounds;

        bool overlapX = pb.max.x > eb.min.x - width && pb.min.x < eb.max.x + width;
        float feet = pb.min.y;
        bool onHead = feet <= eb.max.y + above
                   && feet >= eb.max.y - below
                   && feet > eb.center.y; // nunca conta um toque de lado/por baixo
        if (!overlapX || !onHead) return false;

        wasCharging = state == State.Charge;
        nextStompTime = Time.time + 0.25f;

        bool jumpHeld = Input.GetButton("Jump") || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
        playerCtrl.Bounce(stompBounce * (jumpHeld ? stompHoldMultiplier : 1f));

        if (Time.time >= nextMeterTime && playerCtrl.SpeedTiers != null)
        {
            playerCtrl.SpeedTiers.AddProgress(stompMeterGain * (wasCharging ? chargingMeterMultiplier : 1f));
            nextMeterTime = Time.time + meterCooldown;
        }

        squashTimer = SquashDuration;
        if (stompDamage > 0) health.TakeDamage(stompDamage);
        if (state == State.Dead) return true;

        currentStunTime = stompStunTime;
        ChangeState(State.Stunned);
        return true;
    }

    private void TryContactDamage()
    {
        if (!PlayerValid() || Time.time < nextContactTime) return;
        if (Vector2.Distance(transform.position, player.position) > contactRange) return;

        playerCtrl.TakeDamage(contactDamage);
        nextContactTime = Time.time + contactInterval;
    }

    private void OnHurt()
    {
        if (anim != null && !health.IsDead) anim.SetTrigger("Hurt");
    }

    private void Die()
    {
        ChangeState(State.Dead);
        ResetVisuals();
        SetVelocityX(0f);
        if (anim != null) anim.SetTrigger("Die");
        if (col != null) col.enabled = false;
        rb.bodyType = RigidbodyType2D.Static;
        Destroy(gameObject, destroyDelay);
    }

    private void SetPassThroughPlayer(bool ignore)
    {
        if (col != null && playerCol != null) Physics2D.IgnoreCollision(col, playerCol, ignore);
    }

    // ---------- Sensores ----------

    private bool WallAhead(int dir)
    {
        Bounds b = col.bounds;
        Vector2 origin = new Vector2(b.center.x + dir * b.extents.x, b.center.y);
        return CastIgnoringSelf(origin, Vector2.right * dir, wallCheckDistance + 0.02f);
    }

    private bool GroundAhead(int dir)
    {
        Bounds b = col.bounds;
        Vector2 origin = new Vector2(b.center.x + dir * (b.extents.x + 0.1f), b.min.y + 0.05f);
        return CastIgnoringSelf(origin, Vector2.down, ledgeCheckDepth);
    }

    private bool CastIgnoringSelf(Vector2 origin, Vector2 direction, float distance)
    {
        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(groundLayers);
        filter.useTriggers = false;

        int count = Physics2D.Raycast(origin, direction, filter, hitBuffer, distance);
        for (int i = 0; i < count; i++)
        {
            Collider2D c = hitBuffer[i].collider;
            if (c == col || c.attachedRigidbody == rb) continue;
            if (c.CompareTag("Player")) continue;
            return true;
        }
        return false;
    }

    // ---------- Visual ----------

    private void AnimateWindup()
    {
        if (sprite == null) return;

        float t = Mathf.PingPong(stateTimer * 8f, 1f);
        sprite.color = Color.Lerp(baseColor, windupColor, t);
        // Só treme se o sprite estiver num objeto filho (senão moveria o corpo físico)
        if (sprite.transform != transform)
            sprite.transform.localPosition = spriteBaseLocalPos + (Vector3)(Random.insideUnitCircle * shakeAmount);
    }

    // Achata o sprite por um instante quando é pisado
    private void AnimateSquash()
    {
        if (sprite == null || sprite.transform == transform || squashTimer <= 0f) return;

        squashTimer -= Time.deltaTime;
        float t = Mathf.Clamp01(squashTimer / SquashDuration);
        sprite.transform.localScale = new Vector3(
            spriteBaseScale.x * (1f + 0.3f * t),
            spriteBaseScale.y * (1f - 0.4f * t),
            spriteBaseScale.z);
        if (squashTimer <= 0f) sprite.transform.localScale = spriteBaseScale;
    }

    private void ResetVisuals()
    {
        if (sprite == null) return;
        sprite.color = baseColor;
        if (sprite.transform != transform) sprite.transform.localPosition = spriteBaseLocalPos;
    }

    private void Face(int d)
    {
        facing = d;
        Vector3 s = transform.localScale;
        s.x = Mathf.Abs(s.x) * d;
        transform.localScale = s;
    }

    private void SetVelocityX(float x)
    {
        if (rb.bodyType == RigidbodyType2D.Static) return;
        rb.linearVelocity = new Vector2(x, rb.linearVelocity.y);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position, new Vector3(detectionRange * 2f, maxHeightDifference * 2f, 0f));
        Gizmos.color = Color.red;
        Vector3 dir = Vector3.right * (transform.localScale.x >= 0 ? 1 : -1);
        Gizmos.DrawLine(transform.position, transform.position + dir * maxChargeDistance);
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, contactRange);
    }
}
