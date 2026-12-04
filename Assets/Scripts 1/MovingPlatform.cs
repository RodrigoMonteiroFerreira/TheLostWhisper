using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Plataforma móvel com máquina de estados.
/// Estados: Idle (à espera de ativação), Moving, Waiting (pausa num ponto), Returning (volta ao início).
/// Move-se entre waypoints (Transforms filhos ou pontos soltos na cena).
/// Transporta tudo o que estiver em cima (jogador, inimigos, caixas) somando o deslocamento da plataforma.
/// Requer Rigidbody2D (é posto em Kinematic automaticamente) e Collider2D.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class MovingPlatform : MonoBehaviour
{
    public enum State { Idle, Moving, Waiting, Returning }
    public enum PathMode { PingPong, Loop, Once }
    public enum ActivationMode
    {
        Always,        // começa logo a mexer
        OnPlayerStep,  // só arranca quando o jogador sobe
        External       // só arranca via Activate() (alavanca, botão, trigger...)
    }

    [Header("Caminho")]
    [Tooltip("Pontos por onde a plataforma passa. A posição inicial conta como o primeiro ponto.")]
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private PathMode pathMode = PathMode.PingPong;

    [Header("Movimento")]
    [SerializeField] private float speed = 2f;
    [Tooltip("Suaviza a chegada/partida em cada ponto (0 = velocidade constante).")]
    [Range(0f, 1f)] [SerializeField] private float easing = 0.3f;
    [SerializeField] private float waitTimeAtPoint = 1f;

    [Header("Ativação")]
    [SerializeField] private ActivationMode activation = ActivationMode.Always;
    [Tooltip("No modo OnPlayerStep: volta ao início se o jogador sair durante X segundos (0 = nunca volta).")]
    [SerializeField] private float returnAfterEmptyTime = 2f;

    [Header("Passageiros")]
    [Tooltip("Normal mínima (para cima) do contacto para contar como 'estar em cima'.")]
    [SerializeField] private float riderNormalThreshold = 0.5f;

    public State CurrentState => state;

    private Rigidbody2D rb;
    private readonly List<Vector2> points = new List<Vector2>();
    private readonly HashSet<Rigidbody2D> riders = new HashSet<Rigidbody2D>();
    private readonly List<ContactPoint2D> contactBuffer = new List<ContactPoint2D>();

    private State state;
    private int targetIndex = 1;
    private int direction = 1;
    private float stateTimer;
    private float segmentStartDistance;
    private float emptyTimer;
    private Vector2 stepDelta;
    private bool playerOnBoard;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        // Converte os waypoints para posições fixas no mundo (para não se mexerem se forem filhos).
        points.Add(transform.position);
        if (waypoints != null)
            foreach (Transform t in waypoints)
                if (t != null) points.Add(t.position);
    }

    private void Start()
    {
        if (points.Count < 2)
        {
            Debug.LogWarning("MovingPlatform: precisa de pelo menos 1 waypoint.", this);
            enabled = false;
            return;
        }

        ChangeState(activation == ActivationMode.Always ? State.Moving : State.Idle);
    }

    // ---------- API pública ----------

    /// <summary>Arranca a plataforma (usar com ActivationMode.External ou para retomar).</summary>
    public void Activate()
    {
        if (state == State.Idle || state == State.Returning) ChangeState(State.Moving);
    }

    /// <summary>Para a plataforma onde está.</summary>
    public void Deactivate()
    {
        ChangeState(State.Idle);
    }

    // ---------- Máquina de estados ----------

    private void ChangeState(State next)
    {
        // Saída do estado anterior / entrada no novo
        state = next;
        stateTimer = 0f;

        switch (next)
        {
            case State.Moving:
            case State.Returning:
                segmentStartDistance = Vector2.Distance(rb.position, CurrentTarget());
                break;
        }
    }

    private void FixedUpdate()
    {
        stateTimer += Time.fixedDeltaTime;
        stepDelta = Vector2.zero;

        switch (state)
        {
            case State.Idle:
                UpdateIdle();
                break;
            case State.Moving:
                UpdateMoving();
                break;
            case State.Waiting:
                UpdateWaiting();
                break;
            case State.Returning:
                UpdateReturning();
                break;
        }

        // MovePosition só é aplicado no passo de física, por isso usamos o deslocamento pedido
        CarryRiders(stepDelta);
        UpdateEmptyTimer();
    }

    private void UpdateIdle()
    {
        if (activation == ActivationMode.OnPlayerStep && playerOnBoard)
            ChangeState(State.Moving);
    }

    private void UpdateMoving()
    {
        if (StepTowards(CurrentTarget()))
            OnReachedPoint();
    }

    private void UpdateWaiting()
    {
        if (stateTimer >= waitTimeAtPoint)
            ChangeState(State.Moving);
    }

    private void UpdateReturning()
    {
        // Volta ponto a ponto até ao início (índice 0)
        if (playerOnBoard)
        {
            // O jogador voltou a subir: retoma a rota normal
            ChangeState(State.Moving);
            return;
        }

        if (StepTowards(CurrentTarget()))
        {
            if (targetIndex == 0)
            {
                direction = 1;
                targetIndex = 1;
                ChangeState(State.Idle);
            }
            else
            {
                targetIndex--;
                segmentStartDistance = Vector2.Distance(rb.position, CurrentTarget());
            }
        }
    }

    private void OnReachedPoint()
    {
        bool atEnd = AdvanceIndex();

        if (atEnd && pathMode == PathMode.Once)
        {
            ChangeState(State.Idle);
            return;
        }

        ChangeState(waitTimeAtPoint > 0f ? State.Waiting : State.Moving);
    }

    /// <summary>Avança para o próximo waypoint. Devolve true se chegou ao fim do caminho.</summary>
    private bool AdvanceIndex()
    {
        int last = points.Count - 1;

        switch (pathMode)
        {
            case PathMode.Loop:
                targetIndex = (targetIndex + 1) % points.Count;
                return targetIndex == 1;

            case PathMode.Once:
                if (targetIndex >= last) return true;
                targetIndex++;
                return false;

            default: // PingPong
                if (targetIndex + direction > last || targetIndex + direction < 0)
                    direction = -direction;
                targetIndex += direction;
                return targetIndex == 0 || targetIndex == last;
        }
    }

    // ---------- Movimento ----------

    private Vector2 CurrentTarget() => points[targetIndex];

    /// <summary>Move em direção ao alvo. Devolve true quando chega.</summary>
    private bool StepTowards(Vector2 target)
    {
        float remaining = Vector2.Distance(rb.position, target);
        float step = speed * EaseFactor(remaining) * Time.fixedDeltaTime;

        bool arrived = remaining <= step || remaining < 0.001f;
        Vector2 next = arrived ? target : Vector2.MoveTowards(rb.position, target, step);

        stepDelta += next - rb.position;
        rb.MovePosition(next);
        return arrived;
    }

    private float EaseFactor(float remaining)
    {
        if (easing <= 0f || segmentStartDistance <= 0.01f) return 1f;

        float travelled = segmentStartDistance - remaining;
        float edge = segmentStartDistance * 0.5f * easing;
        float closest = Mathf.Min(travelled, remaining);
        float t = edge > 0f ? Mathf.Clamp01(closest / edge) : 1f;
        return Mathf.Lerp(0.2f, 1f, t); // nunca fica totalmente parada
    }

    // ---------- Passageiros ----------

    private void CarryRiders(Vector2 delta)
    {
        if (delta.sqrMagnitude < 1e-8f) return;

        riders.RemoveWhere(r => r == null);
        foreach (Rigidbody2D r in riders)
            r.position += delta;
    }

    private void UpdateEmptyTimer()
    {
        if (activation != ActivationMode.OnPlayerStep || returnAfterEmptyTime <= 0f) return;

        if (playerOnBoard || state == State.Idle || state == State.Returning)
        {
            emptyTimer = 0f;
            return;
        }

        emptyTimer += Time.fixedDeltaTime;
        if (emptyTimer >= returnAfterEmptyTime)
        {
            emptyTimer = 0f;
            // Aponta para o ponto anterior e volta até ao início
            targetIndex = Mathf.Clamp(direction > 0 ? targetIndex - 1 : targetIndex, 0, points.Count - 1);
            ChangeState(State.Returning);
        }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        Rigidbody2D other = collision.rigidbody;
        if (other == null || other.bodyType != RigidbodyType2D.Dynamic) return;

        bool onTop = false;
        collision.GetContacts(contactBuffer);
        foreach (ContactPoint2D c in contactBuffer)
        {
            // Vista pela plataforma, a normal aponta do outro corpo para a plataforma → para baixo se estiver em cima
            if (c.normal.y < -riderNormalThreshold) { onTop = true; break; }
        }

        if (onTop)
        {
            riders.Add(other);
            if (other.CompareTag("Player")) playerOnBoard = true;
        }
        else
        {
            RemoveRider(other);
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.rigidbody != null) RemoveRider(collision.rigidbody);
    }

    private void RemoveRider(Rigidbody2D other)
    {
        if (riders.Remove(other) && other.CompareTag("Player")) playerOnBoard = false;
    }

    // ---------- Gizmos ----------

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Vector3 prev = Application.isPlaying && points.Count > 0 ? (Vector3)points[0] : transform.position;

        if (Application.isPlaying)
        {
            for (int i = 1; i < points.Count; i++)
            {
                Gizmos.DrawLine(points[i - 1], points[i]);
                Gizmos.DrawWireSphere(points[i], 0.15f);
            }
            if (pathMode == PathMode.Loop && points.Count > 2) Gizmos.DrawLine(points[points.Count - 1], points[0]);
            return;
        }

        if (waypoints == null) return;
        Vector3 first = prev;
        foreach (Transform t in waypoints)
        {
            if (t == null) continue;
            Gizmos.DrawLine(prev, t.position);
            Gizmos.DrawWireSphere(t.position, 0.15f);
            prev = t.position;
        }
        if (pathMode == PathMode.Loop && waypoints.Length > 1) Gizmos.DrawLine(prev, first);
    }
}
