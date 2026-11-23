using UnityEngine;

/// <summary>
/// Câmara que segue o jogador, com limites opcionais para não sair do mapa.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smooth = 5f;
    [SerializeField] private Vector2 offset = new Vector2(0f, 1f);

    [Header("Olhar em frente (corrida)")]
    [Tooltip("Unidades que a câmara avança na direção em que o jogador corre (0 = desligado).")]
    [SerializeField] private float lookAhead = 0f;
    [SerializeField] private float lookAheadSmooth = 3f;
    private float currentLookAhead;
    private Rigidbody2D targetBody;

    [Header("Zoom com a velocidade")]
    [Tooltip("Quanto a câmara se afasta por cada unidade de velocidade acima de 'Zoom Start Speed' (0 = desligado).")]
    [SerializeField] private float zoomPerSpeed = 0f;
    [SerializeField] private float zoomStartSpeed = 8f;
    [SerializeField] private float zoomSmooth = 2f;
    private float baseOrthoSize = -1f;
    private Camera cam;

    [Header("Limites do mapa (centro da câmara)")]
    [SerializeField] private bool useBounds = true;
    [SerializeField] private float minX = -10f;
    [SerializeField] private float maxX = 50f;
    [SerializeField] private float minY = 0f;
    [SerializeField] private float maxY = 5f;

    public void SetBounds(float newMinX, float newMaxX, float newMinY, float newMaxY)
    {
        minX = newMinX; maxX = newMaxX; minY = newMinY; maxY = newMaxY;
        useBounds = true;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        if (lookAhead != 0f)
        {
            if (targetBody == null || targetBody.transform != target) targetBody = target.GetComponent<Rigidbody2D>();
            float vx = targetBody != null ? targetBody.linearVelocity.x : 0f;
            float want = Mathf.Abs(vx) > 0.5f ? Mathf.Sign(vx) * lookAhead : currentLookAhead;
            currentLookAhead = Mathf.Lerp(currentLookAhead, want, lookAheadSmooth * Time.deltaTime);
        }
        else currentLookAhead = 0f;

        if (zoomPerSpeed > 0f)
        {
            if (cam == null) cam = GetComponent<Camera>();
            if (targetBody == null || targetBody.transform != target) targetBody = target.GetComponent<Rigidbody2D>();
            if (cam != null && cam.orthographic)
            {
                if (baseOrthoSize < 0f) baseOrthoSize = cam.orthographicSize;
                float speed = targetBody != null ? Mathf.Abs(targetBody.linearVelocity.x) : 0f;
                float want = baseOrthoSize + Mathf.Max(0f, speed - zoomStartSpeed) * zoomPerSpeed;
                cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, want, zoomSmooth * Time.deltaTime);
            }
        }

        Vector3 desired = new Vector3(
            target.position.x + offset.x + currentLookAhead,
            target.position.y + offset.y,
            transform.position.z);

        if (useBounds)
        {
            desired.x = Mathf.Clamp(desired.x, minX, maxX);
            desired.y = Mathf.Clamp(desired.y, minY, maxY);
        }

        transform.position = Vector3.Lerp(transform.position, desired, smooth * Time.deltaTime);
    }
}
