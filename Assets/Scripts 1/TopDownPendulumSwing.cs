using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class TopDownPendulumSwing : MonoBehaviour
{
    [Header("Swing Settings")]
    public float hookRange = 6f;
    public LayerMask anchorLayer;
    public float swingSpeed = 6f;        // Pumping force when pressing A/D
    [Tooltip("Adjustable cap on swing momentum")]
    public float maxSwingSpeed = 10f;   // Easily adjustable cap here!
    public float gravityForce = 15f;    // Pull of gravity along the arc

    [Header("Rope Length Adjustment")]
    public float minRopeLength = 2f;
    public float maxRopeLength = 8f;
    public float ropeChangeSpeed = 4f;  // Speed at which W/S reels in or lets out rope

    [Header("Aiming References")]
    public GameObject aimArrow; // Drag your AimArrow child object here

    private Transform currentAnchor;
    private bool isFocusing = false;
    private bool isSwinging = false;

    private float radius;
    private float angle;
    private float angularVelocity;

    private Rigidbody2D rb;
    private TopDownMovement movementScript;
    private Camera mainCam;
    private LineRenderer lineRenderer;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        movementScript = GetComponent<TopDownMovement>();
        mainCam = Camera.main;

        lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.positionCount = 2;
        lineRenderer.enabled = false;

        if (aimArrow != null) aimArrow.SetActive(false);
    }

    void Update()
    {
        if (!isSwinging)
        {
            // Hold Left Mouse Button (Mouse 0) to enter Focus / Aim mode
            if (Input.GetMouseButton(0))
            {
                if (!isFocusing)
                {
                    isFocusing = true;
                    if (aimArrow != null) aimArrow.SetActive(true);
                    if (movementScript != null) movementScript.enabled = false;
                    rb.linearVelocity = Vector2.zero;
                }

                UpdateAiming();
            }
            // Release Left Mouse Button to fire/attach
            else if (isFocusing)
            {
                isFocusing = false;
                if (aimArrow != null) aimArrow.SetActive(false);

                TryAttachToTargetedAnchor();
            }
        }
        else
        {
            // Keep the tether line updated between player and anchor while swinging
            if (currentAnchor != null)
            {
                lineRenderer.SetPosition(0, transform.position);
                lineRenderer.SetPosition(1, currentAnchor.position);
            }

            // Click Right Mouse Button (Mouse 1) to detach and launch!
            if (Input.GetMouseButtonDown(1))
            {
                DetachFromAnchor();
            }
        }
    }

    void FixedUpdate()
    {
        if (isSwinging && currentAnchor != null)
        {
            // 0. Handle W/S rope length adjustment (reel in / let out)
            float verticalInput = Input.GetAxisRaw("Vertical");
            if (verticalInput != 0)
            {
                // W shortens the rope (decreases radius), S lengthens it (increases radius)
                radius -= verticalInput * ropeChangeSpeed * Time.fixedDeltaTime;
                radius = Mathf.Clamp(radius, minRopeLength, maxRopeLength);
            }

            // 1. Calculate natural pendulum gravity along the arc
            float tangentialGravity = -gravityForce * Mathf.Cos(angle) / radius;

            // 2. Smooth momentum pumping based on A/D input
            float input = Input.GetAxisRaw("Horizontal");
            float pumpAcceleration = input * swingSpeed;

            // 3. Update angular velocity with physics + pumping + damping
            angularVelocity += (tangentialGravity + pumpAcceleration) * Time.fixedDeltaTime;
            angularVelocity *= 0.992f; // Air resistance / rope damping

            // 4. Enforce the adjustable speed cap
            angularVelocity = Mathf.Clamp(angularVelocity, -maxSwingSpeed, maxSwingSpeed);

            // 5. Update angle and calculate new position along the arc
            angle += angularVelocity * Time.fixedDeltaTime;

            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            Vector2 newPos = (Vector2)currentAnchor.position + offset;
            rb.MovePosition(newPos);
        }
    }

    void UpdateAiming()
    {
        Vector3 mouseScreenPos = Input.mousePosition;
        mouseScreenPos.z = Mathf.Abs(mainCam.transform.position.z);
        Vector3 mouseWorldPos = mainCam.ScreenToWorldPoint(mouseScreenPos);
        mouseWorldPos.z = 0f;

        Vector2 direction = (mouseWorldPos - transform.position).normalized;

        float rotAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        if (aimArrow != null)
        {
            aimArrow.transform.position = (Vector2)transform.position + (direction * 0.8f);
            aimArrow.transform.rotation = Quaternion.Euler(0f, 0f, rotAngle);
        }
    }

    void TryAttachToTargetedAnchor()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, hookRange, anchorLayer);
        if (hits.Length == 0)
        {
            if (movementScript != null) movementScript.enabled = true;
            return;
        }

        Vector3 mouseScreenPos = Input.mousePosition;
        mouseScreenPos.z = Mathf.Abs(mainCam.transform.position.z);
        Vector3 mouseWorldPos = mainCam.ScreenToWorldPoint(mouseScreenPos);
        mouseWorldPos.z = 0f;

        Vector2 aimDirection = ((Vector2)mouseWorldPos - (Vector2)transform.position).normalized;

        Transform bestAnchor = null;
        float bestDot = -999f;

        foreach (var hit in hits)
        {
            Vector2 dirToAnchor = (hit.transform.position - transform.position).normalized;
            float dot = Vector2.Dot(aimDirection, dirToAnchor);

            if (dot > 0.7f && dot > bestDot)
            {
                bestDot = dot;
                bestAnchor = hit.transform;
            }
        }

        if (bestAnchor != null)
        {
            currentAnchor = bestAnchor;
            isSwinging = true;

            Vector2 direction = transform.position - currentAnchor.position;
            radius = direction.magnitude;
            radius = Mathf.Clamp(radius, minRopeLength, maxRopeLength);
            angle = Mathf.Atan2(direction.y, direction.x);
            angularVelocity = 0f;

            lineRenderer.enabled = true;
            lineRenderer.SetPosition(0, transform.position);
            lineRenderer.SetPosition(1, currentAnchor.position);
        }
        else
        {
            if (movementScript != null) movementScript.enabled = true;
        }
    }

    void DetachFromAnchor()
    {
        if (!isSwinging) return;

        isSwinging = false;
        lineRenderer.enabled = false;
        if (movementScript != null) movementScript.enabled = true;

        Vector2 tangent = new Vector2(-Mathf.Sin(angle), Mathf.Cos(angle));
        rb.linearVelocity = tangent * (angularVelocity * radius);

        currentAnchor = null;
    }

    public bool IsSwinging() => isSwinging;
}