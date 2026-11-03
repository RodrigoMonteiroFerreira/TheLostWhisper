using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Constrói um nível a partir de um ficheiro de texto (ver pasta Levels).
/// Símbolos: # bloco | . vazio | P jogador | E inimigo 1 | F inimigo 2 | B boss | V voz | X saída
/// Linhas que começam por ';' são comentários. A linha de cima do ficheiro é o topo do mapa.
/// </summary>
public class LevelBuilder : MonoBehaviour
{
    [Header("Nível")]
    [SerializeField] private TextAsset levelFile;
    [SerializeField] private bool buildOnStart = true;

    [Header("Tilemap")]
    [SerializeField] private Tilemap groundTilemap;
    [SerializeField] private TileBase groundTile;
    [Tooltip("Tile usado quando não há bloco por cima (relva/sangue em cima).")]
    [SerializeField] private TileBase groundTopTile;

    [Header("Prefabs (os que não tiveres ficam vazios e são ignorados)")]
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private GameObject enemy2Prefab;
    [SerializeField] private GameObject bossPrefab;
    [SerializeField] private GameObject voicePrefab;
    [SerializeField] private GameObject exitPrefab;
    [SerializeField] private float spawnYOffset = 0.5f;

    [Header("Câmara")]
    [SerializeField] private CameraFollow cameraFollow;

    private Transform spawnedRoot;

    private void Start()
    {
        if (buildOnStart) Build();
    }

    [ContextMenu("Build Level")]
    public void Build()
    {
        if (levelFile == null || groundTilemap == null)
        {
            Debug.LogError("LevelBuilder: falta o ficheiro do nível ou o Tilemap.");
            return;
        }

        Clear();
        spawnedRoot = new GameObject("Spawned").transform;
        spawnedRoot.SetParent(transform, false);

        // Ler linhas (ignorar comentários e linhas vazias)
        List<string> rows = new List<string>();
        foreach (string raw in levelFile.text.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            if (line.Length == 0 || line.StartsWith(";")) continue;
            rows.Add(line);
        }

        int height = rows.Count;
        int width = 0;
        foreach (string r in rows) width = Mathf.Max(width, r.Length);

        int voiceCount = 0;
        GameObject existingPlayer = GameObject.FindGameObjectWithTag("Player");

        for (int r = 0; r < height; r++)
        {
            int y = height - 1 - r; // a linha 0 do ficheiro é o topo
            string line = rows[r];

            for (int x = 0; x < line.Length; x++)
            {
                Vector3 pos = new Vector3(x + 0.5f, y + spawnYOffset + 0.5f, 0f);

                switch (line[x])
                {
                    case '#':
                        bool coveredAbove = IsSolid(rows, r - 1, x);
                        TileBase t = (!coveredAbove && groundTopTile != null) ? groundTopTile : groundTile;
                        groundTilemap.SetTile(new Vector3Int(x, y, 0), t);
                        break;

                    case 'P':
                        if (existingPlayer != null) existingPlayer.transform.position = pos;
                        else Spawn(playerPrefab, pos);
                        break;
                    case 'E': Spawn(enemyPrefab, pos); break;
                    case 'F': Spawn(enemy2Prefab, pos); break;
                    case 'B': Spawn(bossPrefab, pos); break;
                    case 'V':
                        voiceCount++;
                        Spawn(voicePrefab, new Vector3(x + 0.5f, y + 0.5f, 0f));
                        break;
                    case 'X': Spawn(exitPrefab, new Vector3(x + 0.5f, y + 1f, 0f)); break;
                }
            }
        }

        CreateKillZone(width);
        if (GameManager.Instance != null) GameManager.Instance.SetVoicesRequired(voiceCount);
        ConfigureCamera(width, height);
    }

    // Faixa invisível por baixo do mapa: quem cai num buraco morre.
    private void CreateKillZone(int width)
    {
        GameObject kz = new GameObject("KillZone");
        kz.transform.SetParent(spawnedRoot, false);
        kz.transform.position = new Vector3(width / 2f, -4f, 0f);
        BoxCollider2D box = kz.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(width + 20f, 2f);
        kz.AddComponent<KillZone>();
    }

    private void Spawn(GameObject prefab, Vector3 pos)
    {
        if (prefab == null) return;
        Instantiate(prefab, pos, Quaternion.identity, spawnedRoot);
    }

    private static bool IsSolid(List<string> rows, int r, int x)
    {
        if (r < 0 || r >= rows.Count) return false;
        return x < rows[r].Length && rows[r][x] == '#';
    }

    private void ConfigureCamera(int width, int height)
    {
        Camera cam = Camera.main;
        if (cameraFollow == null || cam == null) return;

        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;

        float minX = halfW, maxX = width - halfW;
        float minY = halfH, maxY = height - halfH;
        if (maxX < minX) minX = maxX = width / 2f;
        if (maxY < minY) minY = maxY = height / 2f;

        cameraFollow.SetBounds(minX, maxX, minY, maxY);
    }

    private void Clear()
    {
        if (groundTilemap != null) groundTilemap.ClearAllTiles();
        Transform old = transform.Find("Spawned");
        if (old != null)
        {
            if (Application.isPlaying) Destroy(old.gameObject);
            else DestroyImmediate(old.gameObject);
        }
    }
}
