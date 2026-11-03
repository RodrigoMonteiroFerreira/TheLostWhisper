using UnityEngine;

/// <summary>
/// Câmara que segue o jogador, com limites opcionais para não sair do mapa.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smooth = 5f;
    [SerializeField] private Vector2 offset = new Vector2(0f, 1f);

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

        Vector3 desired = new Vector3(
            target.position.x + offset.x,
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
