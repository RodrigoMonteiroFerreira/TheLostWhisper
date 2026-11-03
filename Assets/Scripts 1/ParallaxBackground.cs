using UnityEngine;

/// <summary>
/// Efeito de profundidade no fundo (castelo, lua, nuvens).
/// Fator 0 = acompanha o mapa; fator 1 = acompanha a câmara (parece infinitamente longe).
/// </summary>
public class ParallaxBackground : MonoBehaviour
{
    [SerializeField] private Transform cam;
    [Range(0f, 1f)]
    [SerializeField] private float parallaxFactor = 0.5f;

    private Vector3 lastCamPos;

    private void Start()
    {
        if (cam == null && Camera.main != null) cam = Camera.main.transform;
        if (cam != null) lastCamPos = cam.position;
    }

    private void LateUpdate()
    {
        if (cam == null) return;
        Vector3 delta = cam.position - lastCamPos;
        transform.position += new Vector3(delta.x * parallaxFactor, delta.y * parallaxFactor * 0.5f, 0f);
        lastCamPos = cam.position;
    }
}
