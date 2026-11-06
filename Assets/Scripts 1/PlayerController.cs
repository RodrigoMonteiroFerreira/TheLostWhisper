using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Movimento do jogador. Dois modos (campo "Top Down Mode" no Inspector):
///  - Top Down Mode LIGADO: top view, anda em 4 direções (WASD ou setas), sem gravidade nem salto.
///  - Top Down Mode DESLIGADO: vista lateral, anda (A/D ou setas) e salta (Espaço, W ou seta para cima).
/// Requer Rigidbody2D (Freeze Rotation Z) e um Collider2D.
/// A vida e os corações no ecrã estão incluídos neste script (não precisa de Health.cs).
/// Salto com "coyote time" (saltar logo depois de sair do bordo) e buffer (carregar um pouco antes de aterrar).
/// Os sprites e animações do top view são tratados neste próprio script (listas de sprites no Inspector).
/// Não é preciso Animator no top view: se existir um, o script desativa-o para não sobrepor os sprites.
///
/// CORAÇÕES: o script cria o Canvas e os corações sozinho. As imagens são lidas da pasta
/// Assets/Resources com os nomes: heart_full, heart_half, heart_empty
/// (ou arrasta os sprites para os campos "Sprites dos corações" no Inspector).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Modo")]
    [Tooltip("Ligado = top view (4 direções, sem gravidade nem salto). Desligado = vista lateral com salto.")]
    [SerializeField] private bool topDownMode = true;
    [Tooltip("Gravidade usada na vista lateral (Top Down Mode desligado).")]
    [SerializeField] private float sideViewGravityScale = 3f;

    [Header("Movimento")]
    [SerializeField] private float moveSpeed = 5f;

    [Header("Animação - apenas Top Down")]
    [SerializeField] private float animationSpeed = 0.15f;

    [Header("Sprites parados")]
    [SerializeField] private Sprite idleDown;
    [SerializeField] private Sprite idleUp;
    [SerializeField] private Sprite idleLeft;
    [SerializeField] private Sprite idleRight;

    [Header("Animação - andar para baixo")]
    [SerializeField] private Sprite[] walkDown;
    [Header("Animação - andar para cima")]
    [SerializeField] private Sprite[] walkUp;
    [Header("Animação - andar para a esquerda")]
    [SerializeField] private Sprite[] walkLeft;
    [Header("Animação - andar para a direita")]
    [SerializeField] private Sprite[] walkRight;

    [Header("Salto - só vista lateral (com Gravity Scale 3: sobe ~2.9 blocos e atravessa ~4 de largura)")]
    [SerializeField] private float jumpForce = 13f;
    [Tooltip("Ao largar o botão cedo, o salto fica mais curto.")]
    [SerializeField, Range(0.1f, 1f)] private float jumpCutMultiplier = 0.5f;
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private float jumpBuffer = 0.12f;

    [Header("Chão - só vista lateral")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float groundCheckDepth = 0.08f;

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
    public int FacingDirection { get; private set; } = 1; // 1 = direita, -1 = esquerda

    private Rigidbody2D rb;
    private Collider2D col;
    private Animator anim;
    private float inputX;
    private float inputY;
    private float lastGroundedTime = -10f;
    private float lastJumpPressedTime = -10f;
    private float lastHitTime = -999f;

    private readonly List<Image> hearts = new List<Image>();
    private Transform heartsContainer;
    private CanvasGroup deathScreen;
    private SpriteRenderer spriteRenderer;
    private RectTransform heartsRect;
    private float lastDamageTime = -999f;

    // Estado da animação top-down
    private Vector2 lastMoveDirection = Vector2.down;
    private Sprite[] currentWalkSprites;
    private int currentWalkFrame;
    private float walkAnimationTimer;
    private bool wasMoving;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        anim = topDownMode ? null : GetComponent<Animator>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        // Um Animator ativo sobrepõe o sprite em cada frame e a animação por sprites nunca aparece.
        if (topDownMode)
        {
            foreach (Animator a in GetComponentsInChildren<Animator>())
                a.enabled = false;
        }
        rb.gravityScale = topDownMode ? 0f : sideViewGravityScale;
        Current = maxHealth;
    }

    private void Start()
    {
        BuildHeartsUI();
        RefreshHearts();

        if (topDownMode)
        {
            ValidateTopDownSprites();
            if (spriteRenderer != null) SetIdleSprite();
        }
    }

    // Avisa na Consola se faltar alguma coisa nos sprites (em vez de falhar em silêncio).
    private void ValidateTopDownSprites()
    {
        if (spriteRenderer == null)
        {
            Debug.LogWarning("[PlayerController] Não encontrei nenhum SpriteRenderer no Player (nem nos filhos).", this);
            return;
        }

        CheckWalkArray(walkDown, "Walk Down");
        CheckWalkArray(walkUp, "Walk Up");
        CheckWalkArray(walkLeft, "Walk Left");
        CheckWalkArray(walkRight, "Walk Right");

        if (idleDown == null || idleUp == null || idleLeft == null || idleRight == null)
            Debug.LogWarning("[PlayerController] Faltam sprites parados (Idle Down/Up/Left/Right) no Inspector.", this);
    }

    private void CheckWalkArray(Sprite[] frames, string label)
    {
        if (frames == null || frames.Length == 0)
        {
            Debug.LogWarning("[PlayerController] A lista '" + label + "' está vazia: arrasta os frames para o Inspector.", this);
            return;
        }
        foreach (Sprite f in frames)
        {
            if (f == null)
            {
                Debug.LogWarning("[PlayerController] A lista '" + label + "' tem um elemento vazio (None).", this);
                return;
            }
        }
    }

    private void Update()
    {
        // Aparece o "YOU DIED" aos poucos (funciona mesmo com o jogo em pausa)
        if (deathScreen != null && deathScreen.alpha < 1f)
            deathScreen.alpha = Mathf.Min(1f, deathScreen.alpha + Time.unscaledDeltaTime / Mathf.Max(0.01f, deathFadeTime));

        UpdateDamageEffects();

        bool active = !IsDead && CanMove;
        inputX = active ? Input.GetAxisRaw("Horizontal") : 0f; // A/D ou setas
        inputY = (active && topDownMode) ? Input.GetAxisRaw("Vertical") : 0f; // W/S ou setas (só top view)

        if (topDownMode)
            UpdateTopDownAnimation();

        if (inputX > 0.01f) SetFacing(1);
        else if (inputX < -0.01f) SetFacing(-1);

        CheckGround();

        if (active && !topDownMode)
        {
            if (Input.GetButtonDown("Jump") || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
                lastJumpPressedTime = Time.time;

            bool wantsJump = Time.time - lastJumpPressedTime <= jumpBuffer;
            bool canJump = Time.time - lastGroundedTime <= coyoteTime;
            if (wantsJump && canJump)
            {
                SetVelocityY(jumpForce);
                lastJumpPressedTime = -10f;
                lastGroundedTime = -10f;
                if (anim != null) anim.SetTrigger("Jump");
            }

            // Salto variável: largar o botão a subir corta a subida.
            bool jumpHeld = Input.GetButton("Jump") || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
            if (!jumpHeld && GetVelocityY() > 0f)
                SetVelocityY(GetVelocityY() * jumpCutMultiplier);
        }

        if (anim != null)
        {
            float speed = topDownMode ? Vector2.ClampMagnitude(new Vector2(inputX, inputY), 1f).magnitude : Mathf.Abs(inputX);
            anim.SetFloat("Speed", speed);
            anim.SetBool("Grounded", IsGrounded);
            anim.SetFloat("VerticalSpeed", GetVelocityY());
        }
    }

    private void FixedUpdate()
    {
        if (topDownMode)
        {
            Vector2 move = Vector2.ClampMagnitude(new Vector2(inputX, inputY), 1f) * moveSpeed; // na diagonal não anda mais depressa
            SetVelocity(move);
        }
        else
        {
            SetVelocityX(inputX * moveSpeed);
        }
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

        // Piscar o jogador
        if (spriteRenderer != null)
        {
            if (!IsDead && sinceHit < blinkDuration)
                spriteRenderer.enabled = Mathf.FloorToInt(Time.time / blinkInterval) % 2 == 0;
            else
                spriteRenderer.enabled = true;
        }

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
        // Top view não tem chão: fica sempre "no chão" para outros scripts não darem problemas
        if (topDownMode)
        {
            IsGrounded = true;
            lastGroundedTime = Time.time;
            return;
        }

        Bounds b = col.bounds;
        Vector2 center = new Vector2(b.center.x, b.min.y - groundCheckDepth * 0.5f);
        Vector2 size = new Vector2(b.size.x * 0.9f, groundCheckDepth);
        IsGrounded = Physics2D.OverlapBox(center, size, 0f, groundLayer) != null && GetVelocityY() <= 0.01f;
        if (IsGrounded) lastGroundedTime = Time.time;
    }

    private void SetFacing(int dir)
    {
        // Os sprites de esquerda e direita já são imagens próprias.
        // Por isso, não precisamos de inverter a escala do personagem.
        FacingDirection = dir;
    }

    // =====================================================================
    //  ANIMAÇÃO TOP-DOWN
    // =====================================================================

    private void UpdateTopDownAnimation()
    {
        if (spriteRenderer == null) return;

        Vector2 direction = new Vector2(inputX, inputY);
        bool isMoving = direction.sqrMagnitude > 0.01f;

        if (!isMoving)
        {
            if (wasMoving || spriteRenderer.sprite == null)
                SetIdleSprite();

            currentWalkFrame = 0;
            walkAnimationTimer = 0f;
            wasMoving = false;
            return;
        }

        // Escolhe a direção dominante para evitar misturar animações na diagonal.
        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
            lastMoveDirection = direction.x > 0f ? Vector2.right : Vector2.left;
        else
            lastMoveDirection = direction.y > 0f ? Vector2.up : Vector2.down;

        SelectWalkAnimation();

        if (currentWalkSprites == null || currentWalkSprites.Length == 0)
        {
            wasMoving = true;
            return;
        }

        // Se a lista mudou e é mais curta, evita sair do limite
        if (currentWalkFrame >= currentWalkSprites.Length) currentWalkFrame = 0;

        if (!wasMoving)
        {
            currentWalkFrame = 0;
            walkAnimationTimer = 0f;
            spriteRenderer.sprite = currentWalkSprites[0];
        }
        else
        {
            walkAnimationTimer += Time.deltaTime;

            if (walkAnimationTimer >= Mathf.Max(0.01f, animationSpeed))
            {
                walkAnimationTimer = 0f;
                currentWalkFrame = (currentWalkFrame + 1) % currentWalkSprites.Length;
                spriteRenderer.sprite = currentWalkSprites[currentWalkFrame];
            }
        }

        wasMoving = true;
    }

    private void SelectWalkAnimation()
    {
        if (lastMoveDirection == Vector2.up)
            currentWalkSprites = walkUp;
        else if (lastMoveDirection == Vector2.down)
            currentWalkSprites = walkDown;
        else if (lastMoveDirection == Vector2.left)
            currentWalkSprites = walkLeft;
        else
            currentWalkSprites = walkRight;
    }

    private void SetIdleSprite()
    {
        if (lastMoveDirection == Vector2.up && idleUp != null)
            spriteRenderer.sprite = idleUp;
        else if (lastMoveDirection == Vector2.down && idleDown != null)
            spriteRenderer.sprite = idleDown;
        else if (lastMoveDirection == Vector2.left && idleLeft != null)
            spriteRenderer.sprite = idleLeft;
        else if (lastMoveDirection == Vector2.right && idleRight != null)
            spriteRenderer.sprite = idleRight;
    }

    private float GetVelocityY()
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity.y;
#else
        return rb.velocity.y;
#endif
    }

    private void SetVelocity(Vector2 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }

    private void SetVelocityX(float x)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = new Vector2(x, rb.linearVelocity.y);
#else
        rb.velocity = new Vector2(x, rb.velocity.y);
#endif
    }

    private void SetVelocityY(float y)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, y);
#else
        rb.velocity = new Vector2(rb.velocity.x, y);
#endif
    }

    private void Die()
    {
        inputX = 0f;
        inputY = 0f;
        if (topDownMode) SetVelocity(Vector2.zero);
        else SetVelocityX(0f);
        if (anim != null) anim.SetTrigger("Die");
        ShowDeathScreen();
        if (GameManager.Instance != null) GameManager.Instance.GameOver();
    }
}