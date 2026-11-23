using UnityEngine;

/// <summary>
/// Definições do jogo guardadas em PlayerPrefs e aplicadas automaticamente quando o jogo arranca.
/// Não precisa de estar em nenhuma cena. O SettingsMenu.cs usa isto para ligar sliders/toggles/dropdowns.
///
/// Volume: o projeto não tem AudioMixer, por isso o volume geral controla o AudioListener (todo o som).
/// Music/SFX ficam guardados e disponíveis em GameSettings.MusicVolume / SfxVolume para os AudioSources
/// que os quiserem usar (ou para ligar a um AudioMixer mais tarde).
/// </summary>
public static class GameSettings
{
    private const string MasterKey = "Settings.MasterVolume";
    private const string MusicKey = "Settings.MusicVolume";
    private const string SfxKey = "Settings.SfxVolume";
    private const string FullscreenKey = "Settings.Fullscreen";
    private const string ResWidthKey = "Settings.ResolutionWidth";
    private const string ResHeightKey = "Settings.ResolutionHeight";

    public static event System.Action Changed;

    public static float MasterVolume
    {
        get => PlayerPrefs.GetFloat(MasterKey, 1f);
        set { PlayerPrefs.SetFloat(MasterKey, Mathf.Clamp01(value)); AudioListener.volume = Mathf.Clamp01(value); Save(); }
    }

    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(MusicKey, 1f);
        set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); Save(); }
    }

    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat(SfxKey, 1f);
        set { PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value)); Save(); }
    }

    public static bool Fullscreen
    {
        get => PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        set
        {
            PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
            Screen.fullScreenMode = value ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            Save();
        }
    }

    public static void SetResolution(int width, int height)
    {
        PlayerPrefs.SetInt(ResWidthKey, width);
        PlayerPrefs.SetInt(ResHeightKey, height);
        Screen.SetResolution(width, height, Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        Save();
    }

    public static bool HasSavedResolution => PlayerPrefs.HasKey(ResWidthKey) && PlayerPrefs.HasKey(ResHeightKey);
    public static int SavedWidth => PlayerPrefs.GetInt(ResWidthKey, Screen.width);
    public static int SavedHeight => PlayerPrefs.GetInt(ResHeightKey, Screen.height);

    private static void Save()
    {
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    // Aplica as definições guardadas logo no arranque do jogo.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplySaved()
    {
        AudioListener.volume = MasterVolume;

#if !UNITY_EDITOR
        if (PlayerPrefs.HasKey(FullscreenKey) || HasSavedResolution)
        {
            var mode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            if (HasSavedResolution) Screen.SetResolution(SavedWidth, SavedHeight, mode);
            else Screen.fullScreenMode = mode;
        }
#endif
    }
}
