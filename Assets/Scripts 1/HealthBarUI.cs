using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Barra de vida (UI Slider). Ligar ao evento OnHealthChanged do Health do jogador.
/// </summary>
public class HealthBarUI : MonoBehaviour
{
    [SerializeField] private Slider slider;

    public void UpdateBar(int current, int max)
    {
        if (slider == null) return;
        slider.maxValue = max;
        slider.value = current;
    }
}
