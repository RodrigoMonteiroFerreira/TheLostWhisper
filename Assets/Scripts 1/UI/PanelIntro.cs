using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Quando um ecrã (painel) aparece: entra com fade + um pequeno zoom e seleciona o primeiro botão
/// (para dar para navegar com teclado/comando). Usa tempo real, por isso funciona na pausa.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class PanelIntro : MonoBehaviour
{
    [Tooltip("Botão selecionado quando o painel abre (opcional).")]
    public GameObject firstSelected;
    public float duration = 0.25f;
    [Tooltip("Desliga se outro script já anima a posição/escala deste painel.")]
    public bool animateScale = true;

    private CanvasGroup group;
    private float t;
    private Vector3 baseScale = Vector3.one;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        baseScale = transform.localScale;
    }

    private void OnEnable()
    {
        t = 0f;
        group.alpha = 0f;
        if (animateScale) transform.localScale = baseScale * 0.95f;
        if (firstSelected != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(firstSelected);
    }

    private void Update()
    {
        if (t >= 1f) return;
        t = Mathf.Min(1f, t + Time.unscaledDeltaTime / Mathf.Max(0.01f, duration));
        float e = 1f - (1f - t) * (1f - t);
        group.alpha = e;
        if (animateScale) transform.localScale = Vector3.LerpUnclamped(baseScale * 0.95f, baseScale, e);
    }
}
