using UnityEngine;

/// <summary>
/// Movimento do jogador em vista lateral: andar (A/D ou setas) e saltar (Espaço, W ou seta para cima).
/// Requer Rigidbody2D (Gravity Scale 3, Freeze Rotation Z), um Collider2D e Health.
/// Salto com "coyote time" (saltar logo depois de sair do bordo) e buffer (carregar um pouco antes de aterrar).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Health))]
public class PlayerController : MonoBehaviour
{
    [Header("Movimento")]
    [SerializeField] private float moveSpeed = 5f;

    [Header("Salto (com Gravity Scale 3: sobe ~2.9 blocos e atravessa ~4 de largura)")]
    [SerializeField] private float jumpForce = 13f;
    [Tooltip("Ao largar o botão cedo, o salto fica mais curto.")]
    [SerializeField, Range(0.1f, 1f)] private float jumpCutMultiplier = 0.5f;
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private float jumpBuffer = 0.12f;

    [Header("Chão")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float groundCheckDepth = 0.08f;

    public bool CanMove { get; set; } = true;
    public bool IsGrounded { get; private set; }
    public int FacingDirection { get; private set; } = 1; // 1 = direita, -1 = esquerda

    private Rigidbody2D rb;
    private Collider2D col;
    private Animator anim;
    private Health health;
    private float inputX;
    private float lastGroundedTime = -10f;
    private float lastJumpPressedTime = -10f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        anim = GetComponent<Animator>();
        health = GetComponent<Health>();
        health.OnDied.AddListener(Die);
    }

    private void Update()
    {
        bool active = !health.IsDead && CanMove;
        inputX = active ? Input.GetAxisRaw("Horizontal") : 0f; // A/D ou setas

        if (inputX > 0.01f) SetFacing(1);
        else if (inputX < -0.01f) SetFacing(-1);

        CheckGround();

        if (active)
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
            anim.SetFloat("Speed", Mathf.Abs(inputX));
            anim.SetBool("Grounded", IsGrounded);
            anim.SetFloat("VerticalSpeed", GetVelocityY());
        }
    }

    private void FixedUpdate()
    {
        SetVelocityX(inputX * moveSpeed);
    }

    private void CheckGround()
    {
        Bounds b = col.bounds;
        Vector2 center = new Vector2(b.center.x, b.min.y - groundCheckDepth * 0.5f);
        Vector2 size = new Vector2(b.size.x * 0.9f, groundCheckDepth);
        IsGrounded = Physics2D.OverlapBox(center, size, 0f, groundLayer) != null && GetVelocityY() <= 0.01f;
        if (IsGrounded) lastGroundedTime = Time.time;
    }

    private void SetFacing(int dir)
    {
        if (dir == FacingDirection) return;
        FacingDirection = dir;
        Vector3 s = transform.localScale;
        s.x = Mathf.Abs(s.x) * dir;
        transform.localScale = s;
    }

    private float GetVelocityY()
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity.y;
#else
        return rb.velocity.y;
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
        SetVelocityX(0f);
        if (anim != null) anim.SetTrigger("Die");
        if (GameManager.Instance != null) GameManager.Instance.GameOver();
    }
}
