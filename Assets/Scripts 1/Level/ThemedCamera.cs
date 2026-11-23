using UnityEngine;

/// <summary>Cor de fundo da câmara (o céu) vinda do LevelTheme (slot CameraBackground).</summary>
[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public class ThemedCamera : MonoBehaviour
{
    private void OnEnable()
    {
        LevelTheme.Changed += Apply;
        Apply();
    }

    private void OnDisable() { LevelTheme.Changed -= Apply; }

    public void Apply()
    {
        if (this == null || LevelTheme.Active == null) return;
        var s = LevelTheme.Active.Get(LevelSlot.CameraBackground);
        if (s == null) return;
        var cam = GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = s.color;
    }
}
