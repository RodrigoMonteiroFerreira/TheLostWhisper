using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Plataforma que desaparece depois de o jogador a pisar.
/// Estados: Solid → Triggered (treme e pisca: aviso) → Vanished (sem colisão) → Respawning (volta a aparecer) → Solid
/// O objeto raiz tem o Collider2D (e este script); os visuais ficam num filho ("Visual") para poderem tremer
/// sem mexer na colisão.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class VanishingPlatform : MonoBehaviour
{
    public enum State { Solid, Triggered, Vanished, Respawning }

    [Header("Tempos")]
    [Tooltip("Segundos entre o jogador pisar e a plataforma desaparecer.")]
    [SerializeField] private float vanishDelay = 0.7f;
    [Tooltip("Segundos desaparecida antes de voltar (0 = nunca volta).")]
    [SerializeField] private float respawnDelay = 2.5f;
    [Tooltip("Duração do fade de volta.")]
    [SerializeField] private float respawnFadeTime = 0.35f;

    [Header("Aviso")]
    [Tooltip("Objeto com os sprites (treme durante o aviso). Vazio = usa o primeiro filho.")]
    [SerializeField] private Transform visual;
    [SerializeField] private float shakeAmount = 0.06f;
    [SerializeField] private Color warningTint = new Color(1f, 0.55f, 0.45f);
    [Tooltip("Normal mínima do contacto para contar como 'pisar' (só por cima).")]
    [SerializeField] private float stepNormalThreshold = 0.5f;

    public State CurrentState => state;

    private Collider2D col;
    private readonly List<SpriteRenderer> renderers = new List<SpriteRenderer>();
    private readonly List<Color> baseColors = new List<Color>();
    private readonly List<ContactPoint2D> contacts = new List<ContactPoint2D>();
    private Vector3 visualBasePos;

    private State state = State.Solid;
    private float stateTimer;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
        if (visual != null) visualBasePos = visual.localPosition;
    }

    private void Start()
    {
        // Lê as cores depois de o ThemedSprite as aplicar (OnEnable)
        GetComponentsInChildren(true, renderers);
        foreach (SpriteRenderer r in renderers) baseColors.Add(r.color);
    }

    // ---------- Máquina de estados ----------

    private void ChangeState(State next)
    {
        state = next;
        stateTimer = 0f;

        switch (next)
        {
            case State.Solid:
                col.enabled = true;
                SetVisible(true);
                SetTint(Color.white, 1f);
                ResetShake();
                break;

            case State.Vanished:
                col.enabled = false;
                SetVisible(false);
                ResetShake();
                break;

            case State.Respawning:
                SetVisible(true);
                SetTint(Color.white, 0f);
                break;
        }
    }

    private void Update()
    {
        stateTimer += Time.deltaTime;

        switch (state)
        {
            case State.Triggered:
                UpdateWarning();
                if (stateTimer >= vanishDelay) ChangeState(State.Vanished);
                break;

            case State.Vanished:
                if (respawnDelay > 0f && stateTimer >= respawnDelay && !SomethingInTheWay())
                    ChangeState(State.Respawning);
                break;

            case State.Respawning:
                float a = respawnFadeTime > 0f ? Mathf.Clamp01(stateTimer / respawnFadeTime) : 1f;
                SetTint(Color.white, a);
                if (a >= 1f) ChangeState(State.Solid);
                break;
        }
    }

    private void UpdateWarning()
    {
        float t = Mathf.Clamp01(stateTimer / Mathf.Max(0.01f, vanishDelay));

        // Pisca cada vez mais depressa e fica mais transparente perto do fim
        float flash = Mathf.PingPong(stateTimer * Mathf.Lerp(6f, 18f, t), 1f);
        SetTint(Color.Lerp(Color.white, warningTint, flash), Mathf.Lerp(1f, 0.55f, t));

        if (visual != null)
            visual.localPosition = visualBasePos + (Vector3)(Random.insideUnitCircle * shakeAmount * Mathf.Lerp(0.5f, 1.5f, t));
    }

    // ---------- Deteção ----------

    private void OnCollisionEnter2D(Collision2D collision) => CheckStep(collision);
    private void OnCollisionStay2D(Collision2D collision) => CheckStep(collision);

    private void CheckStep(Collision2D collision)
    {
        if (state != State.Solid) return;
        if (!collision.collider.CompareTag("Player") &&
            (collision.rigidbody == null || !collision.rigidbody.CompareTag("Player"))) return;

        collision.GetContacts(contacts);
        foreach (ContactPoint2D c in contacts)
        {
            // Vista pela plataforma, a normal aponta do jogador para a plataforma → para baixo se estiver em cima
            if (c.normal.y < -stepNormalThreshold)
            {
                ChangeState(State.Triggered);
                return;
            }
        }
    }

    /// <summary>Não reaparece em cima de alguém (evita prender o jogador dentro da plataforma).</summary>
    private bool SomethingInTheWay()
    {
        Bounds b = col.bounds;
        Collider2D hit = Physics2D.OverlapBox(b.center, b.size * 0.95f, 0f);
        return hit != null && hit != col && !hit.isTrigger && hit.attachedRigidbody != null
               && hit.attachedRigidbody.bodyType == RigidbodyType2D.Dynamic;
    }

    // ---------- Visual ----------

    private void SetVisible(bool on)
    {
        foreach (SpriteRenderer r in renderers) if (r != null) r.enabled = on;
    }

    private void SetTint(Color tint, float alpha)
    {
        for (int i = 0; i < renderers.Count; i++)
        {
            if (renderers[i] == null) continue;
            Color c = baseColors[i] * tint;
            c.a = baseColors[i].a * alpha;
            renderers[i].color = c;
        }
    }

    private void ResetShake()
    {
        if (visual != null) visual.localPosition = visualBasePos;
    }

    private void OnDrawGizmosSelected()
    {
        Collider2D c = col != null ? col : GetComponent<Collider2D>();
        if (c == null) return;
        Gizmos.color = new Color(1f, 0.5f, 0.2f, 0.8f);
        Gizmos.DrawWireCube(c.bounds.center, c.bounds.size);
    }
}
