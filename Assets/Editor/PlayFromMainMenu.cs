using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Ao carregar em Play no editor, o jogo começa sempre no menu principal (a primeira cena das Build Settings),
/// seja qual for a cena aberta. Desliga/liga em Tools > Run For Your Doom > Play From Main Menu.
/// </summary>
[InitializeOnLoad]
public static class PlayFromMainMenu
{
    private const string MenuPath = "Tools/Run For Your Doom/Play From Main Menu";
    private const string PrefKey = "RunForYourDoom.PlayFromMainMenu";

    static PlayFromMainMenu()
    {
        // Espera o editor acabar de carregar antes de ler as Build Settings
        EditorApplication.delayCall += Apply;
    }

    private static bool Enabled
    {
        get => EditorPrefs.GetBool(PrefKey, true);
        set => EditorPrefs.SetBool(PrefKey, value);
    }

    [MenuItem(MenuPath)]
    private static void Toggle()
    {
        Enabled = !Enabled;
        Apply();
    }

    [MenuItem(MenuPath, true)]
    private static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, Enabled);
        return true;
    }

    private static void Apply()
    {
        SceneAsset start = null;
        if (Enabled && EditorBuildSettings.scenes.Length > 0)
            start = AssetDatabase.LoadAssetAtPath<SceneAsset>(EditorBuildSettings.scenes[0].path);

        EditorSceneManager.playModeStartScene = start;
    }
}
