using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Ecrã de escolha de nível. Cada entrada = uma cena + o seu botão (lápide).
/// Um nível fica desbloqueado depois de lá chegares (o SceneLoader guarda o progresso em PlayerPrefs).
/// O nível 1 está sempre desbloqueado.
/// </summary>
public class LevelSelectMenu : MonoBehaviour
{
    [System.Serializable]
    public class Entry
    {
        [Tooltip("Nome exato da cena (tem de estar nas Build Settings).")]
        public string sceneName;
        public Button button;
        [Tooltip("Mostrado quando o nível ainda está bloqueado (opcional).")]
        public GameObject lockedMark;
    }

    public Entry[] levels;

    private void Awake()
    {
        foreach (Entry e in levels)
        {
            if (e.button == null) continue;
            string scene = e.sceneName;
            e.button.onClick.AddListener(() => SceneLoader.Load(scene));
        }
    }

    private void OnEnable() { Refresh(); }

    public void Refresh()
    {
        int unlocked = SceneLoader.UnlockedLevel;
        for (int i = 0; i < levels.Length; i++)
        {
            Entry e = levels[i];
            int index = BuildIndexOf(e.sceneName);
            bool open = index >= 0 && (i == 0 || index <= unlocked);
            if (e.button != null) e.button.interactable = open;
            if (e.lockedMark != null) e.lockedMark.SetActive(!open);
        }
    }

    private static int BuildIndexOf(string sceneName)
    {
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == sceneName) return i;
        }
        return -1;
    }
}
