using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Liga os controlos do TEU ecrã de Definições ao GameSettings (guardado em PlayerPrefs).
/// Põe este script no painel de Definições e arrasta os teus elementos para os campos.
/// Todos os campos são opcionais: só liga o que existir.
/// O botão "Voltar" deve chamar MenuButtons.Back() (menu principal) ou GameManager.CloseSettings() (pausa).
/// </summary>
public class SettingsMenu : MonoBehaviour
{
    [Header("Áudio")]
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private Slider sfxVolumeSlider;

    [Header("Ecrã")]
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private TMP_Dropdown resolutionDropdown;

    private readonly List<Resolution> resolutions = new List<Resolution>();

    private void Awake()
    {
        Bind(masterVolumeSlider, GameSettings.MasterVolume, v => GameSettings.MasterVolume = v);
        Bind(musicVolumeSlider, GameSettings.MusicVolume, v => GameSettings.MusicVolume = v);
        Bind(sfxVolumeSlider, GameSettings.SfxVolume, v => GameSettings.SfxVolume = v);

        if (fullscreenToggle != null)
        {
            fullscreenToggle.SetIsOnWithoutNotify(GameSettings.Fullscreen);
            fullscreenToggle.onValueChanged.AddListener(v => GameSettings.Fullscreen = v);
        }

        if (resolutionDropdown != null) SetupResolutions();
    }

    // Volta a mostrar os valores guardados sempre que o ecrã abre.
    private void OnEnable()
    {
        if (masterVolumeSlider != null) masterVolumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
        if (musicVolumeSlider != null) musicVolumeSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
        if (sfxVolumeSlider != null) sfxVolumeSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
        if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(GameSettings.Fullscreen);
    }

    private static void Bind(Slider slider, float value, UnityEngine.Events.UnityAction<float> onChange)
    {
        if (slider == null) return;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.SetValueWithoutNotify(value);
        slider.onValueChanged.AddListener(onChange);
    }

    private void SetupResolutions()
    {
        resolutions.Clear();
        var options = new List<string>();
        int current = 0;
        int w = GameSettings.SavedWidth, h = GameSettings.SavedHeight;

        foreach (Resolution r in Screen.resolutions)
        {
            // Uma entrada por tamanho (ignora taxas de atualização repetidas).
            if (resolutions.Exists(x => x.width == r.width && x.height == r.height)) continue;
            resolutions.Add(r);
            options.Add(r.width + " x " + r.height);
            if (r.width == w && r.height == h) current = resolutions.Count - 1;
        }

        resolutionDropdown.ClearOptions();
        resolutionDropdown.AddOptions(options);
        resolutionDropdown.SetValueWithoutNotify(current);
        resolutionDropdown.RefreshShownValue();
        resolutionDropdown.onValueChanged.AddListener(i =>
        {
            if (i >= 0 && i < resolutions.Count) GameSettings.SetResolution(resolutions[i].width, resolutions[i].height);
        });
    }
}
