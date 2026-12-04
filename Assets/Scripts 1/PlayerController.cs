using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// RUN FOR YOUR DOOM - personagem feita de quadrados, parkour em vista lateral.
///
/// CONTROLOS (WASD)
///  - A / D (ou setas): andar.            ("Auto Run" no Inspector = corre sozinho)
///  - W, Espaço ou seta para cima: saltar (salto variável, coyote time e buffer).
///  - S, seta para baixo, Shift ou Ctrl: deslizar (passa por baixo de obstáculos baixos).
///  - Manter E (ou botão esquerdo do rato) no ar perto de um gancho: agarra e balança.
///    A/D empurram o balanço. Largar E (ou Saltar) solta com impulso.
///  - Parkour automático: a andar contra um obstáculo, salta-o (vault) se for baixo
///    ou trepa-o (climb) se for mais alto. Paredes demasiado altas: salta primeiro.
///  - Cair abaixo de "Fall Death Y" mata o jogador.
///
/// O corpo é feito de partes (cabeça, tronco, 2 braços, 2 pernas) animadas uma a uma por código.
/// A animação mexe apenas no objeto visual, nunca na física.
///
/// A vida, os corações e o ecrã "YOU DIED" continuam neste script (não precisa de Health.cs).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movimento (WASD)")]
    [Tooltip("Desligado (normal) = A/D ou setas para andar. Ligado = corre sozinho para a frente.")]
    [SerializeField] private bool autoRun = false;
    [Tooltip("1 = começa virado para a direita, -1 = para a esquerda.")]
    [SerializeField] private int startDirection = 1;
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float groundAcceleration = 45f;
    [SerializeField] private float airAcceleration = 25f;
    [Tooltip("No ar, sem carregar em A/D, a velocidade só diminui devagar (mantém o impulso do balanço).")]
    [SerializeField] private float airDrag = 4f;
    [Tooltip("Segundos parado no início do nível antes de começar a correr (deixa o fade acabar).")]
    [SerializeField] private float startDelay = 0.6f;

    [Header("Física")]
    [SerializeField] private float gravityScale = 3f;
    [Tooltip("A cair, a gravidade é multiplicada por isto (salto mais 'seco').")]
    [SerializeField] private float fallGravityMultiplier = 1.6f;
    [SerializeField] private float maxFallSpeed = 22f;
    [Tooltip("Abaixo desta altura o jogador morre (caiu para o abismo).")]
    [SerializeField] private float fallDeathY = -15f;

    [Header("Salto")]
    [SerializeField] private float jumpForce = 13f;
    [Tooltip("Ao largar o botão cedo, o salto fica mais curto.")]
    [SerializeField, Range(0.1f, 1f)] private float jumpCutMultiplier = 0.5f;
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private float jumpBuffer = 0.12f;

    [Header("Deslizar")]
    [SerializeField] private float slideDuration = 0.55f;
    [SerializeField] private float slideSpeedMultiplier = 1.3f;
    [Tooltip("Altura do collider durante o deslize (fração da altura normal).")]
    [SerializeField, Range(0.3f, 0.9f)] private float slideHeightFactor = 0.5f;

    [Header("Parkour (saltar/trepar obstáculos)")]
    [Tooltip("Obstáculos até esta altura (em unidades) são saltados rapidamente.")]
    [SerializeField] private float vaultMaxHeight = 1.1f;
    [Tooltip("Obstáculos até esta altura são trepados. Mais altos = parede.")]
    [SerializeField] private float climbMaxHeight = 2.4f;
    [SerializeField] private float vaultDuration = 0.2f;
    [SerializeField] private float climbDuration = 0.38f;
    [Tooltip("Velocidade máxima a escorregar encostado a uma parede.")]
    [SerializeField] private float wallSlideSpeed = 3f;

    [Header("Balanço (corda nos SwingPoints)")]
    [Tooltip("Manter carregada para agarrar o gancho e balançar; largar = soltar com impulso.")]
    [SerializeField] private KeyCode grabKey = KeyCode.E;
    [Tooltip("Também agarra com o botão esquerdo do rato.")]
    [SerializeField] private bool grabWithMouse = true;
    [Tooltip("Corda mais curta permitida ao agarrar.")]
    [SerializeField] private float swingMinRope = 2f;
    [Tooltip("Força que empurra o balanço para a frente.")]
    [SerializeField] private float swingPumpForce = 14f;
    [SerializeField] private float maxSwingSpeed = 15f;
    [Tooltip("Impulso extra para cima ao largar a corda.")]
    [SerializeField] private float swingReleaseBoost = 4f;
    [SerializeField] private float swingRegrabDelay = 0.35f;
    [SerializeField] private Color ropeColor = new Color(0.55f, 0.4f, 0.25f, 1f);
    [SerializeField] private float ropeWidth = 0.06f;

    [Header("Chão")]
    [Tooltip("Vazio = tudo exceto a layer do próprio jogador.")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float groundCheckDepth = 0.08f;

    [Header("Animações (troca aqui)")]
    [Tooltip("Todas as poses e tempos das animações. Vazio = valores por defeito.")]
    [SerializeField] private CharacterAnimationSet animationSet;
    [Tooltip("Ligado = as animações vêm de um Animator do Unity (clips teus) em vez das poses por código.")]
    [SerializeField] private bool useAnimator;
    [Tooltip("Animator a usar (normalmente no objeto Body). Parâmetros enviados, se existirem: " +
             "Speed, VerticalSpeed (float); Grounded, IsSliding, IsSwinging, IsMantling, IsDead (bool); Jump, Slide, Die (trigger).")]
    [SerializeField] private Animator bodyAnimator;

    [Header("Corpo")]
    [Tooltip("Raiz visual (objeto Body). Se vazio, procura 'Body'.")]
    [SerializeField] private Transform visual;
    [Header("Partes do corpo (se vazias, procura filhos com estes nomes)")]
    [SerializeField] private Transform torso;     // "Torso"  (pivot na anca)
    [SerializeField] private Transform head;      // "Head"   (pivot no pescoço)
    [SerializeField] private Transform armFront;  // "ArmFront" (pivot no ombro)
    [SerializeField] private Transform armBack;   // "ArmBack"
    [SerializeField] private Transform legFront;  // "LegFront" (pivot na anca)
    [SerializeField] private Transform legBack;   // "LegBack"
    [Tooltip("Ao morrer, a personagem desfaz-se nas suas partes.")]
    [SerializeField] private bool collapseOnDeath = true;

    [Header("Vida")]
    [SerializeField] private int maxHealth = 100;
    [Tooltip("Segundos de invencibilidade depois de levar dano (0 = sem invencibilidade).")]
    [SerializeField] private float invincibilityTime = 0.5f;

    [Header("Corações no ecrã")]
    [Tooltip("Quantos pontos de vida vale cada coração (100 de vida / 20 = 5 corações).")]
    [SerializeField] private int healthPerHeart = 20;
    [SerializeField] private float heartSize = 64f;
    [SerializeField] private float heartSpacing = 8f;
    [SerializeField] private Vector2 heartsOffset = new Vector2(20f, -20f);
    [Header("Sprites dos corações (opcional - se vazio, usa a pasta Resources)")]
    [SerializeField] private Sprite fullHeart;
    [SerializeField] private Sprite halfHeart;
    [SerializeField] private Sprite emptyHeart;

    [Header("Efeitos ao levar dano")]
    [Tooltip("Segundos que o jogador pisca depois de levar dano.")]
    [SerializeField] private float blinkDuration = 0.6f;
    [Tooltip("Velocidade do piscar (menor = mais rápido).")]
    [SerializeField] private float blinkInterval = 0.08f;
    [Tooltip("Segundos que os corações tremem.")]
    [SerializeField] private float heartShakeDuration = 0.35f;
    [Tooltip("Força do tremer dos corações (em pixels).")]
    [SerializeField] private float heartShakeStrength = 10f;

    [Header("Ecrã de morte")]
    [SerializeField] private string deathMessage = "YOU DIED";
    [SerializeField] private int deathFontSize = 130;
    [SerializeField] private Color deathTextColor = new Color(0.7f, 0.05f, 0.05f, 1f);
    [Tooltip("Segundos que demora a aparecer.")]
    [SerializeField] private float deathFadeTime = 2f;

    // ---- Vida (igual ao antigo Health, para outros scripts continuarem a funcionar) ----
    public UnityEvent<int, int> OnHealthChanged = new UnityEvent<int, int>(); // (atual, máxima)
    public UnityEvent OnDamaged = new UnityEvent();
    public UnityEvent OnDied = new UnityEvent();

    public int Current { get; private set; }
    public int Max => maxHealth;
    public bool IsDead { get; private set; }

    public bool CanMove { get; set; } = true;
    public bool IsGrounded { get; private set; }
    public bool IsSliding { get; private set; }
    public bool IsMantling { get; private set; }
    public bool IsSwinging { get; private set; }
    public int FacingDirection { get; private set; } = 1; // 1 = direita, -1 = esquerda

    private Rigidbody2D rb;
    private Collider2D col;
    private Animator anim;
    private float inputX;
    private float lastGroundedTime = -10f;
    private float lastJumpPressedTime = -10f;
    private float lastHitTime = -999f;
    private bool wasGrounded;
    private bool touchingWall;
    private ContactFilter2D solidFilter;
    private readonly RaycastHit2D[] castHits = new RaycastHit2D[8];
    private readonly Collider2D[] overlapHits = new Collider2D[8];

    // Deslize
    private float slideTimer;
    private Vector2 standSize;
    private Vector2 standOffset;

    // Parkour
    private bool mantleIsVault;
    private float mantleProgress;

    // Balanço
    private SwingPoint currentSwing;
    private SwingPoint lastSwing;
    private DistanceJoint2D swingJoint;
    private LineRenderer rope;
    private float swingReleaseTime = -10f;
    private float armLength = 0.8f;

    // Partes do corpo
    private SpriteRenderer[] renderers = new SpriteRenderer[0];
    private bool collapsed;

    // Animação procedural
    private Vector3 visualBasePos;
    private Vector3 visualBaseScale = Vector3.one;
    private float visualHalfHeight = 1f;
    private float runPhase;
    private float landTimer;
    private CharacterAnimationSet Anim
    {
        get
        {
            if (animationSet != null) return animationSet;
            if (defaultAnimationSet == null) defaultAnimationSet = ScriptableObject.CreateInstance<CharacterAnimationSet>();
            return defaultAnimationSet;
        }
    }
    private CharacterAnimationSet defaultAnimationSet;
    private readonly HashSet<string> animatorParams = new HashSet<string>();

    private readonly List<Image> hearts = new List<Image>();
    private Transform heartsContainer;
    private CanvasGroup deathScreen;
    private SpriteRenderer spriteRenderer;
    private RectTransform heartsRect;
    private float lastDamageTime = -999f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        anim = bodyAnimator != null ? bodyAnimator : GetComponentInChildren<Animator>();
        if (anim != null)
            foreach (AnimatorControllerParameter p in anim.parameters) animatorParams.Add(p.name);
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (visual == null) visual = transform.Find("Body");
        if (visual == null) visual = transform.Find("Skeleton");
        if (visual == null && spriteRenderer != null) visual = spriteRenderer.transform;
        if (visual != null)
        {
            renderers = visual.GetComponentsInChildren<SpriteRenderer>();
            if (torso == null) torso = FindPart("Torso");
            if (head == null) head = FindPart("Head");
            if (armFront == null) armFront = FindPart("ArmFront");
            if (armBack == null) armBack = FindPart("ArmBack");
            if (legFront == null) legFront = FindPart("LegFront");
            if (legBack == null) legBack = FindPart("LegBack");

            // Comprimento do braço (para a mão agarrar a corda)
            // (o braço pode ser o próprio sprite com pivot no ombro, ou um filho "Shape" pendurado)
            SpriteRenderer armSr = armFront != null ? armFront.GetComponentInChildren<SpriteRenderer>() : null;
            if (armSr != null && armSr.sprite != null)
            {
                if (armSr.transform == armFront)
                    armLength = armSr.sprite.pivot.y / armSr.sprite.pixelsPerUnit;
                else
                    armLength = Mathf.Abs(armSr.transform.localPosition.y) + armSr.transform.localScale.y * 0.5f;
            }
        }

        // Corda (só aparece durante o balanço)
        rope = gameObject.AddComponent<LineRenderer>();
        rope.positionCount = 2;
        rope.useWorldSpace = true;
        rope.startWidth = rope.endWidth = ropeWidth;
        rope.startColor = rope.endColor = ropeColor;
        if (spriteRenderer != null) rope.sharedMaterial = spriteRenderer.sharedMaterial;
        rope.sortingOrder = 2;
        rope.enabled = false;

        // Física da vista lateral
        rb.gravityScale = gravityScale;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        if (col != null)
        {
            // Sem atrito: não fica "colado" às paredes nem trava nos cantos.
            col.sharedMaterial = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };
            if (col is CapsuleCollider2D cap) { standSize = cap.size; standOffset = cap.offset; }
            else if (col is BoxCollider2D box) { standSize = box.size; standOffset = box.offset; }
        }

        int mask = groundLayer.value != 0 ? groundLayer.value : (Physics2D.AllLayers & ~(1 << gameObject.layer));
        solidFilter = new ContactFilter2D();
        solidFilter.SetLayerMask(mask);
        solidFilter.useTriggers = false;

        FacingDirection = startDirection >= 0 ? 1 : -1;
        Current = maxHealth;
    }

    private void Start()
    {
        BuildHeartsUI();
        RefreshHearts();

        if (spriteRenderer == null || spriteRenderer.sprite == null)
            Debug.LogWarning("[PlayerController] O jogador não tem sprite visível (falta o SpriteRenderer com o esqueleto).", this);

        if (visual != null)
        {
            visualBasePos = visual.localPosition;
            visualBaseScale = new Vector3(Mathf.Abs(visual.localScale.x), visual.localScale.y, visual.localScale.z);
            if (renderers.Length > 0)
            {
                Bounds all = renderers[0].bounds;
                foreach (SpriteRenderer r in renderers) all.Encapsulate(r.bounds);
                visualHalfHeight = Mathf.Max(0.1f, all.extents.y);
            }
        }
    }

    private Transform FindPart(string partName)
    {
        foreach (Transform t in visual.GetComponentsInChildren<Transform>(true))
            if (t.name == partName) return t;
        return null;
    }

    private void Update()
    {
        // Aparece o "YOU DIED" aos poucos (funciona mesmo com o jogo em pausa)
        if (deathScreen != null && deathScreen.alpha < 1f)
            deathScreen.alpha = Mathf.Min(1f, deathScreen.alpha + Time.unscaledDeltaTime / Mathf.Max(0.01f, deathFadeTime));

        UpdateDamageEffects();

        // Em pausa não se lê input (senão um Espaço na pausa saltava ao continuar).
        if (Time.timeScale <= 0f) return;

        if (!IsDead && transform.position.y < fallDeathY)
        {
            lastHitTime = -999f; // ignora a invencibilidade: cair é morte certa
            TakeDamage(maxHealth);
        }

        bool active = !IsDead && CanMove && !IsMantling;
        float keys = Input.GetAxisRaw("Horizontal");                          // A/D ou setas
        if (Mathf.Abs(keys) < 0.01f) keys = externalMove;                     // botões de ecrã / testes
        inputX = (active && !autoRun) ? Mathf.Clamp(keys, -1f, 1f) : 0f;

        // Gancho: manter E (ou o botão do rato) carregado para agarrar e balançar.
        grabHeld = active && (Input.GetKey(grabKey) || (grabWithMouse && Input.GetMouseButton(0)) || externalGrab);
        if (IsSwinging && !grabHeld) ReleaseSwing(true);                     // largou a tecla: solta com impulso
        UpdateHookHighlight();

        if (!autoRun)
        {
            if (inputX > 0.01f) SetFacing(1);
            else if (inputX < -0.01f) SetFacing(-1);
        }

        CheckGround();
        if (IsGrounded && !wasGrounded && !IsMantling) landTimer = Anim.landTime;
        wasGrounded = IsGrounded;

        if (active)
        {
            // --- Salto
            if (Input.GetButtonDown("Jump") || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
                RequestJump();

            bool wantsJump = Time.time - lastJumpPressedTime <= jumpBuffer;
            bool canJump = Time.time - lastGroundedTime <= coyoteTime;
            if (IsSwinging)
            {
                // A balançar: Saltar larga a corda com impulso.
                if (wantsJump) { lastJumpPressedTime = -10f; ReleaseSwing(true); }
            }
            else if (wantsJump && canJump && (!IsSliding || CanStand()))
            {
                if (IsSliding) EndSlide();
                SetVelocityY(jumpForce);
                lastJumpPressedTime = -10f;
                lastGroundedTime = -10f;
                AnimTrigger("Jump");
            }

            // Salto variável: largar o botão a subir corta a subida.
            bool jumpHeld = Input.GetButton("Jump") || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
            if (!jumpHeld && !holdJumpExternally && !IsSwinging && GetVelocityY() > 0f)
                SetVelocityY(GetVelocityY() * jumpCutMultiplier);
            if (GetVelocityY() <= 0f) holdJumpExternally = false;

            // --- Deslizar
            bool slidePressed = Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow) ||
                                Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.LeftControl);
            if (slidePressed) RequestSlide();
        }

        if (IsSliding)
        {
            slideTimer += Time.deltaTime;
            bool done = slideTimer >= slideDuration || IsDead || (!IsGrounded && slideTimer > 0.1f);
            if (done && CanStand()) EndSlide(); // por baixo de um teto continua a deslizar
        }

        if (anim != null)
        {
            AnimFloat("Speed", Mathf.Abs(GetVelocityX()));
            AnimFloat("VerticalSpeed", GetVelocityY());
            AnimBool("Grounded", IsGrounded);
            AnimBool("IsSliding", IsSliding);
            AnimBool("IsSwinging", IsSwinging);
            AnimBool("IsMantling", IsMantling);
            AnimBool("IsDead", IsDead);
        }

        UpdateVisual();
    }

    private void FixedUpdate()
    {
        if (IsMantling) return;

        if (IsSwinging)
        {
            SwingStep();
            return;
        }

        if (IsGrounded) lastSwing = null; // no chão pode voltar a agarrar qualquer gancho
        if (grabHeld && !IsGrounded && !IsDead && CanMove && !IsSliding) TryGrabSwing();
        if (IsSwinging) return;

        float dt = Time.fixedDeltaTime;
        float vx = GetVelocityX();
        float vy = GetVelocityY();

        // --- Velocidade horizontal (a velocidade máxima e a aceleração dependem do tier, se houver SpeedTiers)
        float maxSpeed = CurrentMaxSpeed;
        float target;
        if (IsDead || !CanMove) target = 0f;
        else if (IsSliding)
        {
            float k = Mathf.Clamp01(slideTimer / Mathf.Max(0.01f, slideDuration));
            target = FacingDirection * maxSpeed * Mathf.Lerp(slideSpeedMultiplier, 0.6f, k);
        }
        else if (autoRun) target = Time.timeSinceLevelLoad >= startDelay ? FacingDirection * maxSpeed : 0f;
        else target = inputX * maxSpeed;

        float accel = IsGrounded ? CurrentAcceleration : airAcceleration;
        if (IsSliding) accel *= 2f;
        if (!IsGrounded && !IsSliding && !autoRun && !IsDead)
        {
            // No ar o impulso mantém-se: sem tecla, ou já mais rápido do que a corrida na mesma direção,
            // a velocidade só cai devagar (o salto de um balanço vai longe).
            bool noInput = Mathf.Abs(inputX) < 0.01f;
            bool fasterSameDir = Mathf.Sign(inputX) == Mathf.Sign(vx) && Mathf.Abs(vx) > maxSpeed;
            if (noInput) { target = 0f; accel = airDrag; }
            else if (fasterSameDir) { target = Mathf.Sign(vx) * maxSpeed; accel = airDrag; }
        }
        vx = Mathf.MoveTowards(vx, target, accel * dt);

        // --- Gravidade e paredes
        rb.gravityScale = vy < 0f ? gravityScale * fallGravityMultiplier : gravityScale;

        bool movingIntoWall = Mathf.Abs(target) > 0.1f;
        touchingWall = movingIntoWall && WallAhead(0.05f, out _);
        if (!IsGrounded && touchingWall && vy < -wallSlideSpeed) vy = -wallSlideSpeed;
        vy = Mathf.Max(vy, -maxFallSpeed);

        SetVelocity(new Vector2(vx, vy));

        // --- Parkour: obstáculo à frente? salta-o ou trepa-o.
        if (movingIntoWall && !IsDead && CanMove && !IsSliding && !IsSwinging)
            TryStartMantle(Mathf.Abs(vx) * dt + 0.08f);
    }

    // =====================================================================
    //  AÇÕES PÚBLICAS (teclado, botões de ecrã tátil, swipe...)
    // =====================================================================

    private bool holdJumpExternally;
    private bool grabHeld;

    // ---- Tiers de velocidade (SpeedTiers no mesmo objeto; sem ele usa Move Speed / Ground Acceleration)
    private SpeedTiers speedTiers;
    private bool speedTiersLooked;
    private SpeedTiers Tiers
    {
        get
        {
            if (!speedTiersLooked) { speedTiers = GetComponent<SpeedTiers>(); speedTiersLooked = true; }
            return speedTiers;
        }
    }
    public float CurrentMaxSpeed => Tiers != null ? Tiers.MaxSpeed : moveSpeed;
    public float CurrentAcceleration => Tiers != null ? Tiers.Acceleration : groundAcceleration;
    /// <summary>Velocidade base (tier 1). Usada pelas animações.</summary>
    public float BaseSpeed => moveSpeed;
    /// <summary>Input horizontal atual (-1..1).</summary>
    public float MoveInput => inputX;

    /// <summary>True se o jogador está a carregar para o lado em que já se move (ou em auto-run).</summary>
    public bool IsPushingForward
    {
        get
        {
            if (IsDead || !CanMove) return false;
            if (autoRun) return true;
            if (Mathf.Abs(inputX) < 0.1f) return false;
            float vx = rb.linearVelocity.x;
            return Mathf.Abs(vx) < 0.1f || Mathf.Sign(vx) == Mathf.Sign(inputX);
        }
    }
    private float externalMove;
    private bool externalGrab;

    /// <summary>Movimento horizontal vindo de fora (botões de ecrã tátil, testes): -1..1. Teclado tem prioridade.</summary>
    public void SetExternalMove(float x) { externalMove = Mathf.Clamp(x, -1f, 1f); }

    /// <summary>Agarrar o gancho vindo de fora (botão de ecrã tátil, testes).</summary>
    public void SetExternalGrab(bool held) { externalGrab = held; }

    /// <summary>Pede um salto (com buffer). fullJump = salto completo sem precisar de manter a tecla.</summary>
    public void RequestJump(bool fullJump = false)
    {
        lastJumpPressedTime = Time.time;
        if (fullJump) holdJumpExternally = true;
    }

    /// <summary>
    /// Impulso para cima vindo de fora (ex.: saltar em cima de um inimigo).
    /// Não é cortado pelo salto variável e não conta como estar no chão.
    /// </summary>
    public void Bounce(float upVelocity)
    {
        if (IsDead || IsSwinging) return;
        if (IsSliding) EndSlide();
        SetVelocityY(upVelocity);
        holdJumpExternally = true;
        lastGroundedTime = -10f;
        lastJumpPressedTime = -10f;
        AnimTrigger("Jump");
    }

    /// <summary>Medidor de tiers de velocidade (pode ser null).</summary>
    public SpeedTiers SpeedTiers => Tiers;

    /// <summary>Começa a deslizar (só no chão e a correr).</summary>
    public void RequestSlide()
    {
        // Com auto-run pode deslizar mesmo parado contra um obstáculo (senão ficava preso).
        // Também desliza parado contra um obstáculo se estiver a carregar numa direção (senão ficava preso).
        if (!IsDead && CanMove && !IsMantling && IsGrounded && !IsSliding &&
            (autoRun || Mathf.Abs(GetVelocityX()) > 1f || Mathf.Abs(inputX) > 0.1f))
            StartSlide();
    }

    // =====================================================================
    //  BALANÇO (corda)
    // =====================================================================

    private void TryGrabSwing()
    {
        if (Time.time - swingReleaseTime < swingRegrabDelay) return;
        SwingPoint best = FindHookInReach(out float dist);
        if (best != null) AttachSwing(best, dist);
    }

    // Gancho mais perto que está por cima e ao alcance da corda (ou null).
    private SwingPoint FindHookInReach(out float bestDist)
    {
        SwingPoint best = null;
        bestDist = float.MaxValue;
        if (rb == null) return null;
        foreach (SwingPoint sp in SwingPoint.All)
        {
            Vector2 d = sp.Position - rb.position;
            if (d.y < 0.5f) continue;                          // o gancho tem de estar por cima
            float dist = d.magnitude;
            if (dist > sp.RopeLength || dist >= bestDist) continue;
            best = sp;
            bestDist = dist;
        }
        return best;
    }

    // O gancho ao alcance acende-se, para o jogador saber quando carregar em E.
    private SwingPoint highlightedHook;
    private void UpdateHookHighlight()
    {
        SwingPoint target = IsSwinging ? currentSwing : (IsDead ? null : FindHookInReach(out _));
        if (target == highlightedHook) return;
        if (highlightedHook != null) highlightedHook.SetHighlighted(false);
        highlightedHook = target;
        if (highlightedHook != null) highlightedHook.SetHighlighted(true);
    }

    private void AttachSwing(SwingPoint sp, float dist)
    {
        if (swingJoint == null)
        {
            swingJoint = gameObject.AddComponent<DistanceJoint2D>();
            swingJoint.autoConfigureDistance = false;
            swingJoint.autoConfigureConnectedAnchor = false;
            swingJoint.enableCollision = true;
            swingJoint.maxDistanceOnly = false;
        }
        swingJoint.connectedBody = null;
        swingJoint.anchor = Vector2.zero;
        swingJoint.connectedAnchor = sp.Position;
        swingJoint.distance = Mathf.Max(swingMinRope, dist);
        swingJoint.enabled = true;

        currentSwing = sp;
        IsSwinging = true;
        rb.gravityScale = gravityScale;
        rope.enabled = true;
        lastJumpPressedTime = -10f;
    }

    private void SwingStep()
    {
        if (currentSwing == null || IsDead || !CanMove) { ReleaseSwing(false); return; }
        if (IsGrounded && GetVelocityY() <= 0.1f) { ReleaseSwing(false); return; } // corda tocou no chão

        // Empurra ao longo do arco (tangente) na direção em que corre, só na metade de baixo.
        Vector2 r = rb.position - currentSwing.Position;
        Vector2 tangent = new Vector2(-r.y, r.x).normalized;
        float dir = autoRun ? FacingDirection : Mathf.Sign(inputX);
        if (Vector2.Dot(tangent, Vector2.right * dir) < 0f) tangent = -tangent;
        if (r.y < 0f && (autoRun || Mathf.Abs(inputX) > 0.1f))
            rb.AddForce(tangent * swingPumpForce * rb.mass);

        if (rb.linearVelocity.magnitude > maxSwingSpeed)
            rb.linearVelocity = rb.linearVelocity.normalized * maxSwingSpeed;
    }

    private void ReleaseSwing(bool boost)
    {
        if (!IsSwinging) return;
        IsSwinging = false;
        if (swingJoint != null) swingJoint.enabled = false;
        rope.enabled = false;
        lastSwing = currentSwing;
        currentSwing = null;
        swingReleaseTime = Time.time;

        if (boost)
        {
            Vector2 v = rb.linearVelocity;
            // Mantém a direção do balanço (não atira sempre para a frente).
            float dirX = Mathf.Abs(v.x) > 0.5f ? Mathf.Sign(v.x) : FacingDirection;
            v.x = dirX * Mathf.Max(Mathf.Abs(v.x), moveSpeed * 0.75f);
            v.y = Mathf.Max(v.y, 0f) + swingReleaseBoost;
            rb.linearVelocity = v;
            holdJumpExternally = true; // o impulso de largar não é cortado pelo salto variável
            AnimTrigger("Jump");
        }
    }

    private void LateUpdate()
    {
        if (!IsSwinging || currentSwing == null) return;
        rope.SetPosition(0, HandPosition());
        rope.SetPosition(1, currentSwing.Position);
    }

    private Vector3 HandPosition()
    {
        Transform arm = armFront != null ? armFront : visual;
        if (arm == null) return transform.position;
        return arm.TransformPoint(new Vector3(0f, -armLength, 0f));
    }

    // =====================================================================
    //  PARKOUR
    // =====================================================================

    // Há uma parede (superfície vertical, sem ser um inimigo) logo à frente?
    private bool WallAhead(float distance, out RaycastHit2D wallHit)
    {
        wallHit = default;
        if (col == null) return false;

        int n = col.Cast(Vector2.right * FacingDirection, solidFilter, castHits, distance);
        for (int i = 0; i < n; i++)
        {
            RaycastHit2D h = castHits[i];
            if (h.collider == col || Mathf.Abs(h.normal.x) < 0.7f) continue;
            // Inimigos e objetos que se mexem não se trepam: salta-os.
            if (h.rigidbody != null && h.rigidbody.bodyType == RigidbodyType2D.Dynamic) continue;
            wallHit = h;
            return true;
        }
        return false;
    }

    private bool TryStartMantle(float distance)
    {
        if (IsMantling || !WallAhead(distance, out RaycastHit2D wall)) return false;

        Bounds b = col.bounds;
        float dir = FacingDirection;
        float feet = b.min.y;

        // Procura o topo do obstáculo, de cima para baixo, logo a seguir à face da parede.
        Vector2 probe = new Vector2(wall.point.x + dir * 0.08f, feet + climbMaxHeight + 0.05f);
        int n = Physics2D.Raycast(probe, Vector2.down, solidFilter, castHits, climbMaxHeight + 0.05f);
        RaycastHit2D top = default;
        for (int i = 0; i < n; i++)
        {
            if (castHits[i].collider == col) continue;
            top = castHits[i];
            break;
        }
        if (top.collider == null || top.distance <= 0.001f || top.normal.y < 0.7f) return false; // demasiado alto

        float ledge = top.point.y - feet;
        if (ledge < 0.05f || ledge > climbMaxHeight) return false;

        // Há espaço para o corpo em cima do obstáculo (e por cima de nós a subir)?
        Vector2 offset = rb.position - (Vector2)b.center;
        float targetCenterY = top.point.y + b.extents.y + 0.02f;
        Vector2 targetCenter = new Vector2(wall.point.x + dir * (b.extents.x + 0.1f), targetCenterY);
        Vector2 liftCenter = new Vector2(b.center.x, targetCenterY);
        if (Blocked(targetCenter, b.size) || Blocked(liftCenter, b.size)) return false;

        StartCoroutine(Mantle(targetCenter + offset, ledge <= vaultMaxHeight));
        return true;
    }

    private bool Blocked(Vector2 center, Vector2 size)
    {
        int n = Physics2D.OverlapBox(center, size * 0.92f, 0f, solidFilter, overlapHits);
        for (int i = 0; i < n; i++)
            if (overlapHits[i] != col) return true;
        return false;
    }

    private IEnumerator Mantle(Vector2 target, bool vault)
    {
        IsMantling = true;
        mantleIsVault = vault;
        lastJumpPressedTime = -10f;

        Vector2 start = rb.position;
        float duration = Mathf.Max(0.05f, vault ? vaultDuration : climbDuration);
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;

        float t = 0f;
        while (t < 1f)
        {
            t = Mathf.Min(1f, t + Time.fixedDeltaTime / duration);
            mantleProgress = t;
            // Primeiro sobe, depois avança (não atravessa o canto do obstáculo).
            float up = EaseOutQuad(Mathf.Clamp01(t / 0.6f));
            float fwd = EaseInOutQuad(Mathf.Clamp01((t - 0.3f) / 0.7f));
            rb.MovePosition(new Vector2(Mathf.Lerp(start.x, target.x, fwd), Mathf.Lerp(start.y, target.y, up)));
            yield return new WaitForFixedUpdate();
        }

        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.position = target;
        rb.linearVelocity = new Vector2(FacingDirection * CurrentMaxSpeed * (vault ? 1f : 0.75f), 0f); // mantém o tier
        lastGroundedTime = Time.time;
        IsMantling = false;
    }

    // =====================================================================
    //  DESLIZAR
    // =====================================================================

    private void StartSlide()
    {
        IsSliding = true;
        slideTimer = 0f;
        SetColliderHeight(slideHeightFactor);
        AnimTrigger("Slide");
    }

    private void EndSlide()
    {
        IsSliding = false;
        SetColliderHeight(1f);
    }

    private void SetColliderHeight(float factor)
    {
        Vector2 size = new Vector2(standSize.x, standSize.y * factor);
        Vector2 offset = new Vector2(standOffset.x, standOffset.y - standSize.y * (1f - factor) * 0.5f); // os pés ficam no chão
        if (col is CapsuleCollider2D cap) { cap.size = size; cap.offset = offset; }
        else if (col is BoxCollider2D box) { box.size = size; box.offset = offset; }
    }

    // Há espaço para ficar de pé (sem teto por cima)?
    private bool CanStand()
    {
        if (standSize == Vector2.zero) return true;
        Vector2 center = transform.TransformPoint(standOffset);
        Vector3 s = transform.lossyScale;
        Vector2 size = new Vector2(standSize.x * Mathf.Abs(s.x), standSize.y * Mathf.Abs(s.y));
        center.y += 0.06f;   // ignora o chão onde está apoiado
        size.y -= 0.12f;
        return !Blocked(center, size);
    }

    // =====================================================================
    //  ANIMAÇÃO PROCEDURAL (só o visual; a física não é afetada)
    // =====================================================================

    private void UpdateVisual()
    {
        if (visual == null || collapsed) return;

        float dt = Time.deltaTime;
        float face = FacingDirection;

        // Animações feitas no Animator: o código só vira a personagem para o lado certo.
        if (useAnimator && anim != null)
        {
            Vector3 s0 = visual.localScale;
            s0.x = Mathf.Abs(s0.x) * face;
            visual.localScale = s0;
            return;
        }

        CharacterAnimationSet a = Anim;
        float speed = Mathf.Abs(GetVelocityX());
        float speedNorm = Mathf.Clamp01(speed / Mathf.Max(0.01f, moveSpeed));
        float vy = GetVelocityY();

        Vector3 pos = visualBasePos;
        float rot = 0f;
        Vector2 sc = Vector2.one;
        CharacterAnimationSet.Pose pose;

        if (IsDead)
        {
            pose = a.dead;
            rot = a.deadBodyAngle * face;                 // cai de costas (se não se desfizer em peças)
            pos.y -= visualHalfHeight * a.deadDrop;
        }
        else if (IsSwinging && currentSwing != null)
        {
            // Corpo alinhado com a corda; pernas atrasadas pela velocidade do balanço.
            Vector2 d = currentSwing.Position - rb.position;
            rot = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f;
            pose = a.swing;
            float trail = Mathf.Clamp(-GetVelocityX() * face * a.swingLegTrail, -a.swingTrailMax, a.swingTrailMax);
            pose.legFront += trail; pose.legBack += trail * 0.7f;
        }
        else if (IsMantling)
        {
            sc = mantleIsVault ? new Vector2(1.05f, 0.95f) : new Vector2(0.94f, 1.06f);
            if (mantleIsVault)
            {
                pose = a.vault;
                rot = a.vaultBodyAngle * face;
            }
            else
            {
                float c = Mathf.Sin(mantleProgress * Mathf.PI * a.climbCycles); // trepa mão-ante-mão
                pose = new CharacterAnimationSet.Pose
                {
                    armFront = a.climbArmBase + a.climbArmAmount * c,
                    armBack = a.climbArmBase - a.climbArmAmount * c,
                    legFront = a.climbLegAmount * c,
                    legBack = -a.climbLegAmount * c,
                };
                rot = a.climbBodyAngle * face;
            }
        }
        else if (IsSliding)
        {
            pose = a.slide;
            rot = a.slideBodyAngle * face;
            pos.y -= visualHalfHeight * a.slideDrop;
        }
        else if (!IsGrounded)
        {
            float s = Mathf.Clamp(vy * a.airStretch, -0.12f, 0.15f);
            sc = new Vector2(1f - s * 0.6f, 1f + s);
            rot = (-a.airTilt * speedNorm + Mathf.Clamp(-vy * 0.6f, -8f, 8f)) * face;
            if (vy > 0f) pose = a.jumpRise;
            else
            {
                pose = a.fall;
                float flail = Mathf.Sin(Time.time * a.flailSpeed) * a.flailAmount; // agita os braços a cair
                pose.armFront += flail; pose.armBack -= flail;
            }
        }
        else
        {
            runPhase += speed * dt * a.stepRate;
            pos.y += Mathf.Abs(Mathf.Sin(runPhase * Mathf.PI)) * a.bobHeight * speedNorm;
            rot = -a.runLean * speedNorm * face;
            float squash = Mathf.Sin(runPhase * Mathf.PI * 2f) * a.runSquash * speedNorm;
            sc = new Vector2(1f - squash, 1f + squash);

            if (speedNorm < 0.1f) // parado: respira
            {
                pose = a.idle;
                float breathe = Mathf.Sin(Time.time * a.breatheSpeed);
                pose.armFront += a.breatheAmount * breathe;
                pose.armBack -= a.breatheAmount * breathe;
                pose.head += a.breatheAmount * 0.5f * breathe;
            }
            else
            {
                // Ciclo de corrida: pernas e braços opostos.
                float step = Mathf.Sin(runPhase * Mathf.PI);
                pose = new CharacterAnimationSet.Pose
                {
                    legFront = a.legSwing * step * speedNorm,
                    legBack = -a.legSwing * step * speedNorm,
                    armFront = -a.armSwing * step * speedNorm,
                    armBack = a.armSwing * step * speedNorm,
                    head = a.headBob * Mathf.Sin(runPhase * Mathf.PI * 2f) * speedNorm,
                };
            }
        }

        // Partes do corpo (cada uma roda à volta da sua articulação)
        float limbK = 1f - Mathf.Exp(-a.limbSmoothing * dt);
        SetLimb(torso, pose.torso, limbK);
        SetLimb(head, pose.head, limbK);
        SetLimb(armFront, pose.armFront, limbK);
        SetLimb(armBack, pose.armBack, limbK);
        SetLimb(legFront, pose.legFront, limbK);
        SetLimb(legBack, pose.legBack, limbK);

        // Aterragem: encolhe e alarga um instante.
        if (landTimer > 0f)
        {
            landTimer -= dt;
            float k = Mathf.Clamp01(landTimer / Mathf.Max(0.01f, a.landTime)) * a.landSquash;
            sc.x *= 1f + k;
            sc.y *= 1f - k;
        }

        // Mantém os pés no chão quando o corpo encolhe/estica (o pivot é o centro).
        if (!IsDead && !IsSliding && !IsSwinging) pos.y += (sc.y - 1f) * visualHalfHeight;

        float follow = 1f - Mathf.Exp(-a.bodySmoothing * dt);
        visual.localPosition = Vector3.Lerp(visual.localPosition, pos, follow);
        visual.localRotation = Quaternion.Euler(0f, 0f,
            Mathf.LerpAngle(visual.localEulerAngles.z, rot, 1f - Mathf.Exp(-a.bodyRotationSmoothing * dt)));

        // Virar para a esquerda = espelhar a raiz (as partes acompanham).
        Vector3 targetScale = new Vector3(visualBaseScale.x * sc.x * face, visualBaseScale.y * sc.y, visualBaseScale.z);
        Vector3 cur = visual.localScale;
        if (Mathf.Sign(cur.x) != Mathf.Sign(targetScale.x)) cur.x = -cur.x; // vira logo, sem "achatar"
        visual.localScale = Vector3.Lerp(cur, targetScale, follow);
    }

    // Parâmetros do Animator: só são enviados se existirem (sem avisos na Consola).
    private void AnimTrigger(string p) { if (anim != null && animatorParams.Contains(p)) anim.SetTrigger(p); }
    private void AnimFloat(string p, float v) { if (anim != null && animatorParams.Contains(p)) anim.SetFloat(p, v); }
    private void AnimBool(string p, bool v) { if (anim != null && animatorParams.Contains(p)) anim.SetBool(p, v); }

    private static void SetLimb(Transform part, float angle, float k)
    {
        if (part == null) return;
        float z = Mathf.LerpAngle(part.localEulerAngles.z, angle, k);
        part.localRotation = Quaternion.Euler(0f, 0f, z);
    }

    // Ao morrer: cada osso ganha física própria e o esqueleto desfaz-se.
    private void CollapseSkeleton()
    {
        if (collapsed || visual == null || renderers.Length == 0) return;
        collapsed = true;

        Vector2 baseVel = rb != null ? rb.linearVelocity * 0.5f : Vector2.zero;
        foreach (SpriteRenderer r in renderers)
        {
            Transform part = r.transform;
            part.SetParent(null, true);
            part.gameObject.layer = 2; // Ignore Raycast: não conta como chão para ninguém

            BoxCollider2D bc = part.gameObject.AddComponent<BoxCollider2D>();
            if (col != null) Physics2D.IgnoreCollision(bc, col);
            Rigidbody2D prb = part.gameObject.AddComponent<Rigidbody2D>();
            prb.gravityScale = gravityScale;
            prb.linearVelocity = baseVel + new Vector2(Random.Range(-2f, 2f), Random.Range(1f, 4f));
            prb.angularVelocity = Random.Range(-360f, 360f);
        }
        // Os ossos não podem colidir uns com os outros logo no início (estão sobrepostos).
        for (int i = 0; i < renderers.Length; i++)
            for (int j = i + 1; j < renderers.Length; j++)
                Physics2D.IgnoreCollision(renderers[i].GetComponent<Collider2D>(), renderers[j].GetComponent<Collider2D>());
    }

    // =====================================================================
    //  VIDA
    // =====================================================================

    public void TakeDamage(int amount)
    {
        if (IsDead) return;
        if (Time.time - lastHitTime < invincibilityTime) return;

        lastHitTime = Time.time;
        lastDamageTime = Time.time;
        Current = Mathf.Max(0, Current - amount);
        OnHealthChanged.Invoke(Current, maxHealth);
        OnDamaged.Invoke();
        RefreshHearts();

        if (Current == 0)
        {
            IsDead = true;
            OnDied.Invoke();
            Die();
        }
    }

    public void Heal(int amount)
    {
        if (IsDead) return;
        Current = Mathf.Min(maxHealth, Current + amount);
        OnHealthChanged.Invoke(Current, maxHealth);
        RefreshHearts();
    }

    // =====================================================================
    //  CORAÇÕES NO ECRÃ (criados por código)
    // =====================================================================

    private void BuildHeartsUI()
    {
        // Sprites: usa os do Inspector, ou procura na pasta Resources
        if (fullHeart == null) fullHeart = Resources.Load<Sprite>("heart_full");
        if (halfHeart == null) halfHeart = Resources.Load<Sprite>("heart_half");
        if (emptyHeart == null) emptyHeart = Resources.Load<Sprite>("heart_empty");

        if (fullHeart == null || halfHeart == null || emptyHeart == null)
        {
            Debug.LogWarning("PlayerController: faltam imagens dos corações. " +
                             "Mete heart_full, heart_half e heart_empty na pasta Assets/Resources " +
                             "(Texture Type = Sprite) ou arrasta os sprites para o Inspector.");
        }

        // Canvas
        GameObject canvasGo = new GameObject("HeartsCanvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // Contentor dos corações (canto superior esquerdo)
        GameObject container = new GameObject("Hearts", typeof(RectTransform));
        container.transform.SetParent(canvasGo.transform, false);
        RectTransform rt = container.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = heartsOffset;
        rt.sizeDelta = new Vector2(heartSize * 10f, heartSize);

        HorizontalLayoutGroup layout = container.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = heartSpacing;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        heartsContainer = container.transform;
        heartsRect = rt;
    }

    /// <summary>
    /// Jogador a piscar e corações a tremer depois de levar dano.
    /// </summary>
    private void UpdateDamageEffects()
    {
        float sinceHit = Time.time - lastDamageTime;

        // Piscar o jogador (todas as partes do corpo)
        bool visible = IsDead || sinceHit >= blinkDuration || Mathf.FloorToInt(Time.time / blinkInterval) % 2 == 0;
        foreach (SpriteRenderer r in renderers)
            if (r != null) r.enabled = visible;

        // Tremer os corações (a força diminui com o tempo)
        if (heartsRect != null)
        {
            if (sinceHit < heartShakeDuration)
            {
                float fade = 1f - sinceHit / heartShakeDuration;
                Vector2 shake = Random.insideUnitCircle * heartShakeStrength * fade;
                heartsRect.anchoredPosition = heartsOffset + shake;
            }
            else
            {
                heartsRect.anchoredPosition = heartsOffset;
            }
        }
    }

    private void RefreshHearts()
    {
        if (heartsContainer == null) return;

        int heartCount = Mathf.CeilToInt((float)maxHealth / healthPerHeart);

        while (hearts.Count < heartCount)
        {
            GameObject go = new GameObject("Heart", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(heartsContainer, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(heartSize, heartSize);
            Image img = go.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            hearts.Add(img);
        }

        for (int i = 0; i < hearts.Count; i++)
            hearts[i].gameObject.SetActive(i < heartCount);

        // Cada coração tem 2 metades
        float healthPerHalf = healthPerHeart / 2f;
        int halvesLeft = Mathf.CeilToInt(Current / healthPerHalf);

        for (int i = 0; i < heartCount; i++)
        {
            if (halvesLeft >= 2) hearts[i].sprite = fullHeart;
            else if (halvesLeft == 1) hearts[i].sprite = halfHeart;
            else hearts[i].sprite = emptyHeart;

            halvesLeft -= 2;
        }
    }

    // =====================================================================
    //  ECRÃ "YOU DIED" (criado por código quando o jogador morre)
    // =====================================================================

    private void ShowDeathScreen()
    {
        if (deathScreen != null) return;

        GameObject canvasGo = new GameObject("DeathCanvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        deathScreen = canvasGo.AddComponent<CanvasGroup>();
        deathScreen.alpha = 0f;
        deathScreen.interactable = false;
        deathScreen.blocksRaycasts = false;

        // Fundo escuro avermelhado em todo o ecrã
        CreateRect(canvasGo.transform, "Fundo", new Color(0.1f, 0f, 0f, 0.55f), Vector2.zero, Vector2.one, Vector2.zero);

        // Faixa preta no meio
        GameObject band = CreateRect(canvasGo.transform, "Faixa", new Color(0f, 0f, 0f, 0.85f),
                                     new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 260f));

        // Texto
        GameObject textGo = new GameObject("Texto", typeof(RectTransform), typeof(Text));
        textGo.transform.SetParent(band.transform, false);
        RectTransform trt = textGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        Text txt = textGo.GetComponent<Text>();
#if UNITY_2022_2_OR_NEWER
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
        txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
        txt.text = deathMessage;
        txt.fontSize = deathFontSize;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = deathTextColor;
        txt.horizontalOverflow = HorizontalWrapMode.Overflow;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        txt.raycastTarget = false;
    }

    private GameObject CreateRect(Transform parent, string objName, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 sizeDelta)
    {
        GameObject go = new GameObject(objName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        if (sizeDelta != Vector2.zero)
        {
            // Faixa com altura fixa, centrada na vertical
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = sizeDelta;
            rt.anchoredPosition = Vector2.zero;
        }
        Image img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return go;
    }

    // =====================================================================
    //  FÍSICA / AUXILIARES
    // =====================================================================

    private void CheckGround()
    {
        if (col == null) return;
        Bounds b = col.bounds;
        Vector2 center = new Vector2(b.center.x, b.min.y - groundCheckDepth * 0.5f);
        Vector2 size = new Vector2(b.size.x * 0.9f, groundCheckDepth);

        bool hit = false;
        int n = Physics2D.OverlapBox(center, size, 0f, solidFilter, overlapHits);
        for (int i = 0; i < n; i++)
            if (overlapHits[i] != col) { hit = true; break; }

        IsGrounded = hit && GetVelocityY() <= 0.01f;
        if (IsGrounded) lastGroundedTime = Time.time;
    }

    private void SetFacing(int dir)
    {
        FacingDirection = dir; // o sprite é virado em UpdateVisual (flipX)
    }

    private static float EaseOutQuad(float x) { return 1f - (1f - x) * (1f - x); }
    private static float EaseInOutQuad(float x) { return x < 0.5f ? 2f * x * x : 1f - Mathf.Pow(-2f * x + 2f, 2f) / 2f; }

    private float GetVelocityX() { return rb.linearVelocity.x; }
    private float GetVelocityY() { return rb.linearVelocity.y; }
    private void SetVelocity(Vector2 v) { if (rb.bodyType == RigidbodyType2D.Dynamic) rb.linearVelocity = v; }
    private void SetVelocityX(float x) { SetVelocity(new Vector2(x, rb.linearVelocity.y)); }
    private void SetVelocityY(float y) { SetVelocity(new Vector2(rb.linearVelocity.x, y)); }

    private void Die()
    {
        inputX = 0f;
        ReleaseSwing(false);
        if (collapseOnDeath) CollapseSkeleton();
        SetVelocityX(0f);
        AnimTrigger("Die");
        ShowDeathScreen();
        if (GameManager.Instance != null) GameManager.Instance.GameOver();
    }
}
