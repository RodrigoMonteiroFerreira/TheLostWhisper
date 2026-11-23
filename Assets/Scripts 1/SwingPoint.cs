using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ponto de balanço (gancho). Com o jogador no ar e ao alcance, MANTER E (ou o botão esquerdo
/// do rato) agarra a corda e balança; LARGAR a tecla (ou carregar em Saltar) solta com impulso.
/// O gancho acende-se quando está ao alcance. Basta pôr este script num objeto no sítio do gancho.
/// </summary>
public class SwingPoint : MonoBehaviour
{
    [Tooltip("Distância máxima a que o jogador se agarra (e comprimento máximo da corda).")]
    [SerializeField] private float ropeLength = 5f;
    [SerializeField] private Color highlightColor = Color.white;

    public float RopeLength => ropeLength;
    public Vector2 Position => transform.position;

    public static readonly List<SwingPoint> All = new List<SwingPoint>();

    private SpriteRenderer visual;
    private Color baseColor;
    private Vector3 baseScale;
    private bool highlighted;

    private void Awake()
    {
        visual = GetComponentInChildren<SpriteRenderer>();
        if (visual != null)
        {
            baseColor = visual.color;
            baseScale = visual.transform.localScale;
        }
    }

    private void OnEnable() { All.Add(this); }
    private void OnDisable() { All.Remove(this); }

    public void SetHighlighted(bool on)
    {
        highlighted = on;
        if (visual == null) return;
        visual.color = on ? highlightColor : baseColor;
        if (!on) visual.transform.localScale = baseScale;
    }

    private void Update()
    {
        // A pulsar enquanto está ao alcance.
        if (highlighted && visual != null)
            visual.transform.localScale = baseScale * (1f + 0.15f * Mathf.Sin(Time.unscaledTime * 10f));
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, ropeLength);
        Gizmos.DrawSphere(transform.position, 0.15f);
    }
}
