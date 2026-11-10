using UnityEngine;
using UnityEngine.SceneManagement;

public class TopDownMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 5f;
    private Rigidbody2D rb;
    private Vector2 movementInput;
    private bool isDead = false;

    [Header("Ground & Chasm Detection")]
    [SerializeField] private Transform groundCheckPoint;
    [SerializeField] private float groundCheckRadius = 0.2f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private LayerMask chasmLayer;
    private bool isGrounded;
    private bool isOverChasm;

    [Header("UI & References")]
    [SerializeField] private GameObject deathScreenPanel;
    [SerializeField] private MonoBehaviour pendulumScript; // Reference to your pendulum script

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f; // Top-down setup

        // Auto-find death screen panel if unassigned in inspector
        if (deathScreenPanel == null)
        {
            GameObject foundPanel = GameObject.Find("DeathScreenPanel");
            if (foundPanel != null)
            {
                deathScreenPanel = foundPanel;
            }
        }

        // Ensure panel starts hidden
        if (deathScreenPanel != null)
        {
            deathScreenPanel.SetActive(false);
        }
    }

    private void Update()
    {
        if (isDead) return;

        // Perform ground and chasm overlap checks
        Vector2 checkPos = (groundCheckPoint != null) ? (Vector2)groundCheckPoint.position : (Vector2)transform.position + new Vector2(0f, -0.4f);
        isGrounded = Physics2D.OverlapCircle(checkPos, groundCheckRadius, groundLayer);
        isOverChasm = Physics2D.OverlapCircle(checkPos, groundCheckRadius, chasmLayer);

        // Check if currently swinging
        bool isSwinging = false;
        if (pendulumScript != null)
        {
            var method = pendulumScript.GetType().GetMethod("IsSwinging");
            if (method != null)
            {
                isSwinging = (bool)method.Invoke(pendulumScript, null);
            }
        }

        // Immediate death condition: over chasm without ground support or active swing
        if (isOverChasm && !isGrounded && !isSwinging)
        {
            TriggerDeath();
            return;
        }

        // Capture movement inputs
        if (isGrounded || !isOverChasm || isSwinging)
        {
            movementInput.x = Input.GetAxisRaw("Horizontal");
            movementInput.y = Input.GetAxisRaw("Vertical");
            movementInput = movementInput.normalized;
        }
        else
        {
            movementInput = Vector2.zero;
        }
    }

    private void FixedUpdate()
    {
        if (isDead) return;

        // Apply movement velocity
        rb.linearVelocity = movementInput * moveSpeed;
    }

    private void TriggerDeath()
    {
        if (isDead) return;
        isDead = true;

        // Stop player movement
        rb.linearVelocity = Vector2.zero;
        movementInput = Vector2.zero;

        // Show death UI panel
        if (deathScreenPanel != null)
        {
            deathScreenPanel.SetActive(true);
        }

        // Unlock mouse cursor for UI interaction
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        // Freeze game loop
        Time.timeScale = 0f;
    }

    public void RestartGame()
    {
        // Reset time scale before scene reload
        Time.timeScale = 1f;

        // Reload the current scene
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}