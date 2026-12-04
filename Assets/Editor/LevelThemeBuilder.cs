using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Aplica o tema de cemitério aos níveis (Jogo, Nivel 2) e liga o sistema de tiers de velocidade.
/// Menu: Tools > Run For Your Doom > Apply Level Theme.
///
/// O ASPETO fica em Assets/Resources/LevelTheme.asset (cada peça tem um slot). Os sprites por
/// defeito são gerados aqui em Assets/Level/Sprites (pixel art 16 px = 1 unidade) — podes
/// substituí-los no tema pelos teus. Correr de novo é seguro: não estraga o que personalizaste.
/// </summary>
public static class LevelThemeBuilder
{
    const string ThemePath = "Assets/Resources/LevelTheme.asset";
    const string SpritesDir = "Assets/Level/Sprites";
    const string TiersPath = "Assets/Characters/SpeedTiers.asset";
    const float CeilingTop = 16f;
    static readonly string[] LevelScenes = { "Assets/Scenes/Jogo.unity", "Assets/Scenes/Nivel 2.unity", "Assets/Scenes/Nivel 3.unity" };

    [MenuItem("Tools/Run For Your Doom/Apply Level Theme")]
    public static void ApplyAll()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Sai do Play Mode primeiro."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EnsureTheme();
        EnsureTiers();
        foreach (var s in LevelScenes) ApplyToScene(s);
        Debug.Log("[LevelThemeBuilder] Tema aplicado aos níveis (aspeto em " + ThemePath + ").");
    }

    [MenuItem("Tools/Run For Your Doom/Select Level Theme")]
    public static void SelectTheme()
    {
        Selection.activeObject = EnsureTheme();
        EditorGUIUtility.PingObject(Selection.activeObject);
    }

    // ================================================================== TEMA + SPRITES

    public static LevelTheme EnsureTheme()
    {
        Folder("Assets/Resources"); Folder("Assets/Level"); Folder(SpritesDir);
        var theme = AssetDatabase.LoadAssetAtPath<LevelTheme>(ThemePath);
        if (theme == null) { theme = ScriptableObject.CreateInstance<LevelTheme>(); AssetDatabase.CreateAsset(theme, ThemePath); }
        theme.EnsureAllEntries();

        var dirt   = Gen("Dirt", 16, 16, DirtPixel);
        var grass  = Gen("GrassTop", 16, 8, GrassPixel);
        var stone  = Gen("StoneBrick", 16, 16, StonePixel);
        var moss   = Gen("MossTop", 16, 8, MossPixel);
        var spike  = Gen("BoneSpikes", 16, 8, SpikePixel);
        var ring   = Gen("HookRing", 16, 16, RingPixel);
        var door   = Gen("CryptDoor", 16, 32, DoorPixel);
        var hills  = Gen("HillsStrip", 64, 24, HillsPixel);
        var graves = Gen("GravesStrip", 64, 16, GravesPixel);
        var circle = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Sprites/Circle.png");
        var soft   = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Sprites/SoftCircle.png");
        var square = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Player/Square.png");

        void D(LevelSlot slot, Sprite sp, Color c, SpriteDrawMode m)
        {
            var e = theme.Get(slot);
            bool fresh = e.sprite == null && e.color == Color.white && e.drawMode == SpriteDrawMode.Simple;
            if (!fresh) return; // já personalizado
            e.sprite = sp; e.color = c; e.drawMode = m;
        }
        var T = SpriteDrawMode.Tiled; var S = SpriteDrawMode.Simple; var L = SpriteDrawMode.Sliced;
        D(LevelSlot.GroundFill, dirt, Color.white, T);
        D(LevelSlot.GroundTop, grass, Color.white, T);
        D(LevelSlot.Stone, stone, Color.white, T);
        D(LevelSlot.StoneTop, moss, Color.white, T);
        D(LevelSlot.Spikes, spike, Color.white, T);
        D(LevelSlot.HookRing, ring, Color.white, S);
        D(LevelSlot.ExitDoor, door, Color.white, L);
        D(LevelSlot.ExitGlow, soft, new Color(0.49f, 1f, 0.7f, 0.35f), S);
        D(LevelSlot.BgMoon, circle, Hex("EEE8C8"), S);
        D(LevelSlot.BgMoonGlow, soft, new Color(0.85f, 1f, 0.85f, 0.25f), S);
        D(LevelSlot.BgHillsFar, hills, Color.white, T);
        D(LevelSlot.BgGraves, graves, Color.white, T);
        D(LevelSlot.BgFog, soft, new Color(0.62f, 0.9f, 0.75f, 0.12f), T);
        D(LevelSlot.BgAbyss, square, new Color(0.04f, 0.03f, 0.06f, 1f), S);
        D(LevelSlot.SpeedTrail, null, new Color(0.49f, 1f, 0.7f, 0.55f), S);
        D(LevelSlot.CameraBackground, null, Hex("1A1228"), S);

        theme.Invalidate();
        EditorUtility.SetDirty(theme);
        AssetDatabase.SaveAssets();
        return theme;
    }

    static void EnsureTiers()
    {
        Folder("Assets/Characters");
        if (AssetDatabase.LoadAssetAtPath<SpeedTierSet>(TiersPath) == null)
        {
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<SpeedTierSet>(), TiersPath);
            AssetDatabase.SaveAssets();
        }
    }

    // ================================================================== APLICAR A UMA CENA

    static void ApplyToScene(string path)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        var roots = scene.GetRootGameObjects();
        var map = roots.First(g => g.name == "Map").transform;

        float minX = float.MaxValue, maxX = float.MinValue;

        foreach (var sr in map.GetComponentsInChildren<SpriteRenderer>(true).ToList())
        {
            if (sr == null) continue;
            var go = sr.gameObject;
            var col = go.GetComponent<BoxCollider2D>();

            // ---- blocos sólidos (chão, pedra, tetos)
            if (col != null && !col.isTrigger)
            {
                BakeScale(sr, col);
                var size = col.size;
                Vector3 c = go.transform.position + (Vector3)col.offset;
                minX = Mathf.Min(minX, c.x - size.x / 2); maxX = Mathf.Max(maxX, c.x + size.x / 2);

                string n = go.name;
                bool isFloor = n == "Cube" || n.StartsWith("Floor") || (n.StartsWith("F") && n.Length <= 3 && char.IsDigit(n[1]));
                bool isCeiling = n.Contains("Ceiling");
                if (isCeiling)
                {
                    // Tetos dos túneis vão até ao "céu": a correr rápido não dá para trepar por cima.
                    float bottom = c.y - size.y / 2f;
                    float top = Mathf.Max(c.y + size.y / 2f, CeilingTop);
                    size = new Vector2(size.x, top - bottom);
                    go.transform.position = new Vector3(go.transform.position.x, (bottom + top) / 2f - col.offset.y, go.transform.position.z);
                    col.size = size;
                }
                var themed = Themed(go, isFloor ? LevelSlot.GroundFill : LevelSlot.Stone);
                sr.color = Color.white;
                sr.sortingOrder = 0;
                themed.Apply();
                sr.size = size; // tiled em toda a área do collider

                RemoveChild(go.transform, "Top");
                if (!isCeiling)
                {
                    // faixa de relva / musgo por cima (decoração; metade fica acima da superfície)
                    var top = Child(go.transform, "Top", new Vector3(col.offset.x, col.offset.y + size.y / 2f, 0));
                    var tsr = top.gameObject.AddComponent<SpriteRenderer>();
                    var tt = Themed(top.gameObject, isFloor ? LevelSlot.GroundTop : LevelSlot.StoneTop);
                    tt.Apply();
                    tsr.size = new Vector2(size.x, 0.5f);
                    tsr.sortingOrder = 1;
                }
                continue;
            }

            // ---- saída (porta da cripta)
            if (go.GetComponent<LevelExit>() != null)
            {
                var t = Themed(go, LevelSlot.ExitDoor);
                t.Apply();
                sr.size = new Vector2(1.6f, 3f);
                sr.sortingOrder = 2;
                RemoveChild(go.transform, "Glow");
                var glow = Child(go.transform, "Glow", new Vector3(0, -0.6f, 0));
                glow.localScale = new Vector3(3f, 3f, 1f);
                var gsr = glow.gameObject.AddComponent<SpriteRenderer>();
                Themed(glow.gameObject, LevelSlot.ExitGlow).Apply();
                gsr.sortingOrder = 1;
            }
        }

        // ---- espinhos: uma faixa de ossos afiados em vez dos losangos
        foreach (var hz in map.GetComponentsInChildren<Hazard>(true))
        {
            var col = hz.GetComponent<BoxCollider2D>();
            foreach (Transform ch in hz.transform.Cast<Transform>().ToList()) UnityEngine.Object.DestroyImmediate(ch.gameObject);
            var strip = Child(hz.transform, "Spikes", new Vector3(0, -col.size.y / 2f + 0.25f, 0));
            var ssr = strip.gameObject.AddComponent<SpriteRenderer>();
            Themed(strip.gameObject, LevelSlot.Spikes).Apply();
            ssr.size = new Vector2(col.size.x, 0.5f);
            ssr.sortingOrder = 1;
        }

        // ---- ganchos: argola de ferro
        foreach (var sp in map.GetComponentsInChildren<SwingPoint>(true))
        {
            var hook = sp.transform.Find("Hook");
            if (hook == null) { hook = Child(sp.transform, "Hook", Vector3.zero); hook.gameObject.AddComponent<SpriteRenderer>(); }
            hook.localScale = new Vector3(0.9f, 0.9f, 1f);
            var hsr = hook.GetComponent<SpriteRenderer>();
            Themed(hook.gameObject, LevelSlot.HookRing).Apply();
            hsr.sortingOrder = 3;
        }

        // ---- fundo com paralaxe
        var oldBg = roots.FirstOrDefault(g => g.name == "Background");
        if (oldBg != null) UnityEngine.Object.DestroyImmediate(oldBg);
        var cam = Camera.main;
        var bg = new GameObject("Background").transform;
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(bg.gameObject, scene);
        float midX = (minX + maxX) / 2f;
        float width = (maxX - minX) + 400f;
        Layer(bg, "Abyss", LevelSlot.BgAbyss, new Vector3(midX, -22f, 0), new Vector3(width, 36f, 1), Vector2.zero, -100, 0.6f, cam);
        Layer(bg, "MoonGlow", LevelSlot.BgMoonGlow, new Vector3(cam.transform.position.x + 6.5f, 4.6f, 0), new Vector3(7f, 7f, 1), Vector2.zero, -95, 1f, cam);
        Layer(bg, "Moon", LevelSlot.BgMoon, new Vector3(cam.transform.position.x + 6.5f, 4.6f, 0), new Vector3(1.6f, 1.6f, 1), Vector2.zero, -94, 1f, cam);
        Layer(bg, "HillsFar", LevelSlot.BgHillsFar, new Vector3(midX, -1.2f, 0), new Vector3(3f, 3f, 1), new Vector2(width / 3f, 1.5f), -90, 0.8f, cam);
        Layer(bg, "Graves", LevelSlot.BgGraves, new Vector3(midX, -1.1f, 0), new Vector3(2f, 2f, 1), new Vector2(width / 2f, 1f), -80, 0.55f, cam);
        Layer(bg, "Fog", LevelSlot.BgFog, new Vector3(midX, -0.6f, 0), new Vector3(18f, 1.8f, 1), new Vector2(width / 18f, 1.28f), -70, 0.3f, cam);

        // ---- câmara: cor do céu + zoom com a velocidade
        if (cam.GetComponent<ThemedCamera>() == null) cam.gameObject.AddComponent<ThemedCamera>();
        cam.GetComponent<ThemedCamera>().Apply();
        var cf = cam.GetComponent<CameraFollow>();
        if (cf != null)
        {
            var so = new SerializedObject(cf);
            so.FindProperty("zoomPerSpeed").floatValue = 0.12f;
            so.FindProperty("zoomStartSpeed").floatValue = 8.5f;
            so.ApplyModifiedProperties();
        }

        // ---- jogador: tiers de velocidade + rasto
        var player = roots.First(g => g.name == "Player");
        var tiers = player.GetComponent<SpeedTiers>();
        if (tiers == null) tiers = player.AddComponent<SpeedTiers>();
        tiers.set = AssetDatabase.LoadAssetAtPath<SpeedTierSet>(TiersPath);
        var trailT = player.transform.Find("SpeedTrail");
        if (trailT == null) trailT = Child(player.transform, "SpeedTrail", new Vector3(0, 0.1f, 0));
        var trail = trailT.GetComponent<TrailRenderer>();
        if (trail == null) trail = trailT.gameObject.AddComponent<TrailRenderer>();
        trail.time = 0.22f;
        trail.startWidth = 1.4f; trail.endWidth = 0.2f;
        trail.minVertexDistance = 0.05f;
        trail.emitting = false;
        trail.sortingOrder = 2;
        var bodySr = player.GetComponentsInChildren<SpriteRenderer>(true).FirstOrDefault();
        if (bodySr != null) trail.sharedMaterial = bodySr.sharedMaterial;
        tiers.trail = trail;
        EditorUtility.SetDirty(tiers);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void Layer(Transform parent, string name, LevelSlot slot, Vector3 pos, Vector3 scale, Vector2 tiledSize, int order, float parallax, Camera cam)
    {
        var t = Child(parent, name, pos);
        t.localScale = scale;
        var sr = t.gameObject.AddComponent<SpriteRenderer>();
        var th = Themed(t.gameObject, slot);
        th.Apply();
        if (sr.drawMode != SpriteDrawMode.Simple && tiledSize != Vector2.zero) sr.size = tiledSize;
        sr.sortingOrder = order;
        var px = t.gameObject.AddComponent<ParallaxBackground>();
        var so = new SerializedObject(px);
        so.FindProperty("cam").objectReferenceValue = cam.transform;
        so.FindProperty("parallaxFactor").floatValue = parallax;
        so.ApplyModifiedProperties();
    }

    // ================================================================== AUXILIARES

    static ThemedSprite Themed(GameObject go, LevelSlot slot)
    {
        var t = go.GetComponent<ThemedSprite>();
        if (t == null) t = go.AddComponent<ThemedSprite>();
        t.slot = slot;
        return t;
    }

    static Transform Child(Transform parent, string name, Vector3 localPos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        return go.transform;
    }

    static void RemoveChild(Transform parent, string name)
    {
        var c = parent.Find(name);
        if (c != null) UnityEngine.Object.DestroyImmediate(c.gameObject);
    }

    // Blocos com escala (ex.: o "Cube" antigo): passa a escala para o tamanho, para os tiles não esticarem.
    static void BakeScale(SpriteRenderer sr, BoxCollider2D col)
    {
        var s = sr.transform.localScale;
        if (Mathf.Approximately(s.x, 1f) && Mathf.Approximately(s.y, 1f)) return;
        col.size = new Vector2(col.size.x * s.x, col.size.y * s.y);
        col.offset = new Vector2(col.offset.x * s.x, col.offset.y * s.y);
        sr.transform.localScale = Vector3.one;
        sr.size = col.size;
    }

    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }

    static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out Color c); return c; }

    // ================================================================== PIXEL ART GERADA

    static Sprite Gen(string name, int w, int h, Func<int, int, int, int, Color> pixel)
    {
        string path = SpritesDir + "/" + name + ".png";
        if (!System.IO.File.Exists(path))
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, pixel(x, y, w, h));
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 16;
            imp.filterMode = FilterMode.Point;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            var st = new TextureImporterSettings();
            imp.ReadTextureSettings(st);
            st.spriteMeshType = SpriteMeshType.FullRect; // necessário para Tiled / Sliced
            imp.SetTextureSettings(st);
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            int n = x * 374761393 + y * 668265263 + seed * 2147483647;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0xFFFF) / 65535f;
        }
    }

    static readonly Color Clear = new Color(0, 0, 0, 0);

    // Terra escura com pontos e lascas de osso
    static Color DirtPixel(int x, int y, int w, int h)
    {
        float r = Hash(x, y, 1);
        Color c = new Color(0.16f, 0.12f, 0.18f);
        if (r > 0.80f) c = new Color(0.21f, 0.16f, 0.22f);
        else if (r < 0.10f) c = new Color(0.11f, 0.08f, 0.13f);
        if ((x == 4 && y == 11) || (x == 5 && y == 11) || (x == 12 && y == 4)) c = new Color(0.60f, 0.56f, 0.48f); // ossinhos
        if ((x == 9 || x == 10) && y == 7) c = new Color(0.27f, 0.24f, 0.30f);
        return c;
    }

    // Relva morta: lâminas por cima (metade de cima transparente entre elas), faixa escura por baixo
    static Color GrassPixel(int x, int y, int w, int h)
    {
        int fromTop = h - 1 - y;
        int blade = 1 + (int)(Hash(x, 0, 2) * 4f); // altura da lâmina 1..4
        bool dead = Hash(x, 1, 3) > 0.8f;
        if (fromTop < 4)
        {
            if (fromTop < 4 - blade) return Clear;
            if (fromTop == 4 - blade) return dead ? new Color(0.42f, 0.36f, 0.24f) : new Color(0.33f, 0.44f, 0.29f);
            return dead ? new Color(0.35f, 0.30f, 0.20f) : new Color(0.24f, 0.34f, 0.22f);
        }
        if (fromTop < 6) return new Color(0.17f, 0.25f, 0.17f);
        if (fromTop == 6) return Hash(x, 6, 4) > 0.5f ? new Color(0.13f, 0.18f, 0.14f) : Clear;
        return Clear;
    }

    // Tijolos de pedra com argamassa, brilho em cima e fissuras
    static Color StonePixel(int x, int y, int w, int h)
    {
        int row = y / 4;
        int off = (row % 2) * 4;
        bool mortar = y % 4 == 0 || (x + off) % 8 == 0;
        if (mortar) return new Color(0.17f, 0.16f, 0.21f);
        float r = Hash(x, y, 5);
        Color c = new Color(0.30f, 0.29f, 0.36f);
        if (y % 4 == 3) c = new Color(0.36f, 0.35f, 0.42f);
        if (r > 0.88f) c *= 0.8f;
        if (r < 0.05f) c = new Color(0.22f, 0.21f, 0.27f);
        c.a = 1f;
        return c;
    }

    // Musgo pendurado por cima da pedra
    static Color MossPixel(int x, int y, int w, int h)
    {
        int fromTop = h - 1 - y;
        int top = (int)(Hash(x, 0, 6) * 2f) + 2;   // começa nas linhas 2..3
        int drip = 4 + (int)(Hash(x, 2, 7) * 3f);    // pinga até 4..6
        if (fromTop < top) return Clear;
        if (fromTop == top) return new Color(0.36f, 0.52f, 0.30f);
        if (fromTop <= drip) return new Color(0.25f, 0.40f, 0.24f);
        return Clear;
    }

    // Dois espinhos de osso por tile, com ponta ensanguentada
    static Color SpikePixel(int x, int y, int w, int h)
    {
        int lx = x % 8;
        float half = (h - y) / 2f;            // largura diminui para cima
        float d = Mathf.Abs(lx + 0.5f - 4f);
        if (d > half) return Clear;
        if (d > half - 1f) return new Color(0.20f, 0.15f, 0.15f); // contorno
        if (y >= h - 2) return new Color(0.60f, 0.15f, 0.15f);   // ponta
        return lx < 4 ? new Color(0.70f, 0.66f, 0.58f) : new Color(0.88f, 0.84f, 0.74f);
    }

    // Argola de ferro
    static Color RingPixel(int x, int y, int w, int h)
    {
        float dx = x + 0.5f - 8f, dy = y + 0.5f - 8f;
        float d = Mathf.Sqrt(dx * dx + dy * dy);
        if (d > 7.5f || d < 4.5f) return Clear;
        if (d > 6.6f) return new Color(0.18f, 0.17f, 0.21f);
        if (dx + dy > 2f) return new Color(0.62f, 0.60f, 0.66f);  // brilho (cima-direita)
        if (dx + dy < -3f) return new Color(0.28f, 0.26f, 0.31f);
        return new Color(0.44f, 0.42f, 0.48f);
    }

    // Porta da cripta: arco de pedra, interior escuro com brilho verde
    static Color DoorPixel(int x, int y, int w, int h)
    {
        float cx = 7.5f;
        float archY = h - 8f;
        bool insideArch = y < archY ? (x >= 3 && x <= 12) : Mathf.Sqrt((x - cx) * (x - cx) + (y - archY) * (y - archY)) < 5f;
        bool outer = y < archY ? true : Mathf.Sqrt((x - cx) * (x - cx) + (y - archY) * (y - archY)) < 8f;
        if (!outer) return Clear;
        if (insideArch)
        {
            float t = 1f - y / (float)h;
            return Color.Lerp(new Color(0.05f, 0.03f, 0.08f), new Color(0.20f, 0.60f, 0.35f), t * t);
        }
        bool joint = y % 5 == 0 || (y < archY && (x == 1 || x == 14));
        if (y == h - 3 && Mathf.Abs(x - cx) < 1f) return new Color(0.75f, 0.72f, 0.62f); // cruz
        if (y >= h - 5 && y <= h - 2 && Mathf.Abs(x - cx) < 1f) return new Color(0.75f, 0.72f, 0.62f);
        if (y == h - 4 && Mathf.Abs(x - cx) < 2.5f) return new Color(0.75f, 0.72f, 0.62f);
        return joint ? new Color(0.22f, 0.21f, 0.26f) : new Color(0.35f, 0.33f, 0.40f);
    }

    // Colinas ao longe (silhueta contínua, repete sem costura)
    static Color HillsPixel(int x, int y, int w, int h)
    {
        float a = 2f * Mathf.PI * x / w;
        float top = 12f + 5f * Mathf.Sin(a) + 3f * Mathf.Sin(2f * a + 1f) + 1.5f * Mathf.Sin(5f * a);
        return y < top ? new Color(0.12f, 0.086f, 0.16f) : Clear;
    }

    // Silhuetas de campas e cruzes
    static Color GravesPixel(int x, int y, int w, int h)
    {
        Color sil = new Color(0.08f, 0.06f, 0.10f);
        if (y < 3) return sil;
        int[] gx = { 4, 19, 33, 48, 58 }; int[] gw = { 6, 7, 5, 7, 5 }; int[] gh = { 9, 11, 7, 10, 8 };
        for (int i = 0; i < gx.Length; i++)
        {
            float hw = gw[i] / 2f, cx = gx[i] + hw;
            float bodyTop = 3 + gh[i] - hw;
            if (x >= gx[i] && x < gx[i] + gw[i] && y < bodyTop) return sil;
            float dx = x + 0.5f - cx, dy = y - bodyTop;
            if (dy >= 0 && dx * dx + dy * dy < hw * hw) return sil;
        }
        int[] cxs = { 12, 41 };
        foreach (int c in cxs)
        {
            if (x == c && y < 14) return sil;
            if (y == 10 && Mathf.Abs(x - c) <= 2) return sil;
        }
        return Clear;
    }
}
