using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Constrói toda a interface (Main Menu, Escolher Nível, Opções e Pausa nos níveis).
/// Menu: Tools > Run For Your Doom > Rebuild All Menus.
///
/// O ASPETO NÃO ESTÁ AQUI: cada imagem/texto fica ligado a um slot do tema
/// (Assets/Resources/UITheme.asset). Para trocar imagens, cores ou fontes edita o tema —
/// não é preciso voltar a construir. Este script só define a DISPOSIÇÃO (posições e tamanhos).
/// ATENÇÃO: reconstruir apaga e volta a criar tudo o que está dentro do "Canvas" dessas cenas.
/// </summary>
public static class GraveyardUIBuilder
{
    const string ScenesMenu = "Assets/Scenes/Main Menu.unity";
    static readonly string[] LevelScenes = { "Assets/Scenes/Jogo.unity", "Assets/Scenes/Nivel 2.unity", "Assets/Scenes/Nivel 3.unity" };
    const string ThemePath = "Assets/Resources/UITheme.asset";

    static UITheme theme;

    [MenuItem("Tools/Run For Your Doom/Rebuild All Menus")]
    public static void BuildAll()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Sai do Play Mode primeiro."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EnsureTheme();
        BuildMainMenu();
        foreach (string s in LevelScenes) BuildLevelUI(s);
        EditorSceneManager.OpenScene(ScenesMenu, OpenSceneMode.Single);
        Debug.Log("[GraveyardUIBuilder] Menus reconstruídos (aspeto em " + ThemePath + ").");
    }

    [MenuItem("Tools/Run For Your Doom/Select UI Theme")]
    public static void SelectTheme()
    {
        EnsureTheme();
        Selection.activeObject = theme;
        EditorGUIUtility.PingObject(theme);
    }

    // ================================================================== TEMA (valores por defeito)

    static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out Color c); return c; }

    /// <summary>Cria o tema se não existir e preenche só as entradas que ainda estão vazias.</summary>
    public static UITheme EnsureTheme()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/UI")) AssetDatabase.CreateFolder("Assets", "UI");
        if (!AssetDatabase.IsValidFolder("Assets/UI/Fonts")) AssetDatabase.CreateFolder("Assets/UI", "Fonts");
        if (!AssetDatabase.IsValidFolder("Assets/UI/Sprites")) AssetDatabase.CreateFolder("Assets/UI", "Sprites");

        theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
        if (theme == null)
        {
            theme = ScriptableObject.CreateInstance<UITheme>();
            AssetDatabase.CreateAsset(theme, ThemePath);
        }
        theme.EnsureAllEntries();

        // ----- sprites por defeito
        Sprite uiSprite  = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        Sprite bgSprite  = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        Sprite checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
        Sprite dropArrow = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd");
        Sprite circle    = CircleSprite("Assets/UI/Sprites/Circle.png", false);
        Sprite soft      = CircleSprite("Assets/UI/Sprites/SoftCircle.png", true);
        Sprite square    = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Player/Square.png");
        var skel         = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Skeleton/Skeleton-64x64px.png").OfType<Sprite>().ToList();
        Sprite skull     = skel.FirstOrDefault(s => s.name == "Skeleton_Head");
        Sprite skeleton  = skel.FirstOrDefault(s => s.name == "Skeleton-64x64px_0");

        Color bone = Hex("E6DCC3"), stone = Hex("5A5666"), stoneDark = Hex("3B3845"), sil = Hex("09060C");
        var S = Image.Type.Simple; var L = Image.Type.Sliced;
        void D(UISlot slot, Sprite sp, Color c, Image.Type t = Image.Type.Simple, bool aspect = false)
        {
            var e = theme.Get(slot);
            bool fresh = e.sprite == null && e.color == Color.white && e.imageType == Image.Type.Simple && !e.preserveAspect;
            if (!fresh) return;              // já foi personalizado: não mexer
            e.sprite = sp; e.color = c; e.imageType = t; e.preserveAspect = aspect;
        }
        D(UISlot.Sky, square, Hex("140D1F"));
        D(UISlot.SkyMid, square, new Color(0.137f, 0.094f, 0.2f, 0.85f));
        D(UISlot.SkyLow, square, new Color(0.208f, 0.149f, 0.29f, 0.55f));
        D(UISlot.Star, square, Hex("FFF8D9"));
        D(UISlot.Moon, circle, Hex("EEE8C8"));
        D(UISlot.MoonGlow, soft, new Color(0.85f, 1f, 0.85f, 0.22f));
        D(UISlot.MoonHalo, soft, new Color(0.95f, 0.95f, 0.85f, 0.30f));
        D(UISlot.MoonCrater, circle, new Color(0.75f, 0.72f, 0.6f, 0.45f));
        D(UISlot.Bat, square, sil);
        D(UISlot.HillFar, circle, Hex("1E1629"));
        D(UISlot.HillNear, circle, Hex("150F1D"));
        D(UISlot.DeadTree, square, sil);
        D(UISlot.Fence, square, sil);
        D(UISlot.Ground, square, Hex("0E0A13"));
        D(UISlot.Grass, square, Hex("1B2A1C"));
        D(UISlot.Fog, soft, new Color(0.62f, 0.9f, 0.75f, 1f));
        D(UISlot.Vignette, square, Color.black);
        D(UISlot.Grave, uiSprite, stoneDark, L);
        D(UISlot.GraveTop, circle, stoneDark);
        D(UISlot.Cross, uiSprite, stoneDark, L);
        D(UISlot.MenuSkeleton, skeleton, Color.white, S, true);
        D(UISlot.ButtonBody, uiSprite, bone, L);
        D(UISlot.ButtonEnd, circle, bone);
        D(UISlot.ButtonIcon, skull, Color.white, S, true);
        D(UISlot.Divider, uiSprite, bone, L);
        D(UISlot.DividerEnd, circle, bone);
        D(UISlot.TombstoneBody, uiSprite, stone, L);
        D(UISlot.TombstoneTop, circle, stone);
        D(UISlot.Dirt, uiSprite, Hex("0E0A13"), L);
        D(UISlot.Crack, square, new Color(0.16f, 0.14f, 0.2f, 0.75f));
        D(UISlot.Moss, circle, Hex("3F6B3A"));
        D(UISlot.PanelEdge, uiSprite, Hex("120C18"), L);
        D(UISlot.PanelSlab, uiSprite, Hex("231D2C"), L);
        D(UISlot.PanelIcon, skull, Color.white, S, true);
        D(UISlot.PauseOverlay, square, new Color(0.06f, 0.03f, 0.10f, 0.88f));
        D(UISlot.PauseSkull, skull, Color.white, S, true);
        D(UISlot.LockShade, uiSprite, new Color(0.04f, 0.02f, 0.06f, 0.8f), L);
        D(UISlot.LockShadeTop, circle, new Color(0.04f, 0.02f, 0.06f, 0.8f));
        D(UISlot.Chain, uiSprite, Hex("2A2730"), L);
        D(UISlot.LockBody, uiSprite, Hex("6B6470"), L);
        D(UISlot.LockShackle, circle, Hex("6B6470"));
        D(UISlot.LockHole, circle, new Color(0.04f, 0.02f, 0.06f, 1f));
        D(UISlot.Keyhole, uiSprite, Hex("1A1620"), L);
        D(UISlot.SliderBackground, bgSprite, Hex("120C18"), L);
        D(UISlot.SliderFill, uiSprite, Hex("7CFFB2"), L);
        D(UISlot.SliderHandle, skull, Color.white, S, true);
        D(UISlot.ToggleBackground, uiSprite, bone, L);
        D(UISlot.ToggleCheck, skull, Color.white, S, true);
        D(UISlot.DropdownBackground, uiSprite, stoneDark, L);
        D(UISlot.DropdownArrow, dropArrow, bone);
        D(UISlot.DropdownList, uiSprite, new Color(0.08f, 0.06f, 0.1f, 0.98f), L);
        D(UISlot.DropdownItem, null, new Color(1f, 1f, 1f, 0.08f));
        D(UISlot.DropdownCheck, checkmark, Hex("7CFFB2"));
        D(UISlot.ScrollbarBackground, bgSprite, new Color(0f, 0f, 0f, 0.4f), L);
        D(UISlot.ScrollbarHandle, uiSprite, bone, L);
        D(UISlot.SpeedPanel, uiSprite, new Color(0.07f, 0.05f, 0.10f, 0.78f), L);
        D(UISlot.SpeedPip, skull, new Color(1f, 1f, 1f, 0.22f), S, true);
        D(UISlot.SpeedPipLit, skull, Color.white, S, true);
        D(UISlot.SpeedBarBack, uiSprite, Hex("120C18"), L);
        D(UISlot.SpeedBarFill, uiSprite, Hex("7CFFB2"), L);

        // ----- textos
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        var titleMat = FontMaterial(font, "Assets/UI/Fonts/LiberationSans SDF - Graveyard Title.mat", m =>
        {
            m.EnableKeyword(ShaderUtilities.Keyword_Outline);
            m.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);
            m.SetColor(ShaderUtilities.ID_OutlineColor, Hex("120B18"));
            m.EnableKeyword(ShaderUtilities.Keyword_Glow);
            m.SetColor(ShaderUtilities.ID_GlowColor, new Color(0.49f, 1f, 0.7f, 0.55f));
            m.SetFloat(ShaderUtilities.ID_GlowOuter, 0.45f);
            m.SetFloat(ShaderUtilities.ID_GlowPower, 0.75f);
        });
        var engravedMat = FontMaterial(font, "Assets/UI/Fonts/LiberationSans SDF - Engraved.mat", m =>
        {
            m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            m.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(1f, 1f, 1f, 0.28f));
            m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.4f);
            m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.5f);
        });
        void T(UITextStyle st, Material mat, Color c, FontStyles fs, float spacing)
        {
            var e = theme.Get(st);
            if (e.font != null) return;      // já personalizado
            e.font = font; e.material = mat; e.color = c; e.fontStyle = fs; e.characterSpacing = spacing;
        }
        T(UITextStyle.Title, titleMat, bone, FontStyles.Bold, 8);
        T(UITextStyle.ButtonLabel, null, Hex("2B1E16"), FontStyles.Bold, 6);
        T(UITextStyle.Engraved, engravedMat, Hex("26232D"), FontStyles.Bold, 4);
        T(UITextStyle.RowLabel, null, bone, FontStyles.Bold, 4);
        T(UITextStyle.Locked, titleMat, Hex("C0504D"), FontStyles.Bold, 8);
        T(UITextStyle.DropdownText, null, bone, FontStyles.Normal, 0);
        T(UITextStyle.HUDLabel, titleMat, bone, FontStyles.Bold, 4);

        // ----- cores dos botões
        void B(UIButtonStyle st, Color n, Color h, Color p, Color d, Color l, Color lh, float scale)
        {
            var e = theme.Get(st);
            if (!(e.normal == Color.white && e.hover == Color.white)) return; // já personalizado
            e.normal = n; e.hover = h; e.pressed = p; e.disabled = d; e.label = l; e.labelHover = lh; e.hoverScale = scale;
        }
        B(UIButtonStyle.Bone, new Color(0.90f, 0.86f, 0.76f), new Color(1f, 0.98f, 0.88f), new Color(0.72f, 0.67f, 0.56f),
          new Color(0.40f, 0.38f, 0.42f), new Color(0.17f, 0.12f, 0.09f), new Color(0.08f, 0.35f, 0.18f), 1.06f);
        B(UIButtonStyle.Tombstone, stone, Hex("78738A"), stoneDark, stoneDark, Hex("26232D"), Hex("26232D"), 1.04f);

        theme.Invalidate();
        EditorUtility.SetDirty(theme);
        AssetDatabase.SaveAssets();
        return theme;
    }

    static Sprite CircleSprite(string path, bool soft)
    {
        if (!System.IO.File.Exists(path))
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            float r = n / 2f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                    float a = soft ? Mathf.Pow(Mathf.Clamp01(1f - d), 1.6f) : Mathf.Clamp01((1f - d) * r * 0.9f);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Material FontMaterial(TMP_FontAsset font, string path, System.Action<Material> setup)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat; // já existe (pode ter sido personalizado)
        mat = new Material(font.material);
        mat.shaderKeywords = font.material.shaderKeywords;
        setup(mat);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // ================================================================== MAIN MENU

    static void BuildMainMenu()
    {
        var scene = EditorSceneManager.OpenScene(ScenesMenu, OpenSceneMode.Single);
        Canvas canvas = PrepareCanvas(scene, 0);
        Transform c = canvas.transform;

        BuildBackground(c);

        // ---------- Menu principal
        var main = Panel("MainPanel", c);
        Text("Title", main, "RUN FOR YOUR DOOM", new Vector2(0, 330), new Vector2(1700, 135), 96, UITextStyle.Title);
        Bone("Divider", main, new Vector2(0, 238), 600, 14);
        var play    = BoneButton("PlayButton",        main, "PLAY",         new Vector2(0, 110),  new Vector2(440, 78), 40);
        var levels  = BoneButton("LevelSelectButton", main, "LEVEL SELECT", new Vector2(0, 10),   new Vector2(440, 78), 40);
        var options = BoneButton("OptionsButton",     main, "OPTIONS",      new Vector2(0, -90),  new Vector2(440, 78), 40);
        var quit    = BoneButton("QuitButton",        main, "QUIT",         new Vector2(0, -190), new Vector2(440, 78), 40);
        Box("Skeleton", main, new Vector2(-560, -158), new Vector2(117, 382), UISlot.MenuSkeleton);
        main.GetComponent<PanelIntro>().firstSelected = play.gameObject;

        // ---------- Escolher nível
        var select = Panel("LevelSelectPanel", c);
        Text("Header", select, "LEVEL SELECT", new Vector2(0, 390), new Vector2(1700, 118), 84, UITextStyle.Title);
        Bone("Divider", select, new Vector2(0, 312), 520, 12);
        var lsm = select.gameObject.AddComponent<LevelSelectMenu>();
        var entries = new List<LevelSelectMenu.Entry>();
        string[] numerals = { "I", "II", "III" };
        string[] names = { "RESTLESS GROUNDS", "THE DEEP CRYPT", "THE SHIFTING TOMBS" };
        const float cardSpacing = 460f;
        for (int i = 0; i < LevelScenes.Length; i++)
        {
            float x = (i - (LevelScenes.Length - 1) / 2f) * cardSpacing;
            var card = LevelCard("Level" + (i + 1), select, new Vector2(x, -105), numerals[i], names[i], out GameObject locked);
            entries.Add(new LevelSelectMenu.Entry
            {
                sceneName = System.IO.Path.GetFileNameWithoutExtension(LevelScenes[i]),
                button = card,
                lockedMark = locked,
            });
            locked.SetActive(i > 0); // o nível 1 está sempre aberto (o resto é decidido em jogo)
        }
        lsm.levels = entries.ToArray();
        var selectBack = BoneButton("BackButton", select, "BACK", new Vector2(0, -430), new Vector2(320, 68), 34);
        select.GetComponent<PanelIntro>().firstSelected = entries[0].button.gameObject;

        // ---------- Opções
        var optionsPanel = OptionsPanel(c, out Button optionsBack);

        // ---------- Ligações (MenuButtons no objeto MenuManager)
        var managerGo = scene.GetRootGameObjects().FirstOrDefault(g => g.GetComponent<MenuButtons>() != null);
        if (managerGo == null)
        {
            managerGo = new GameObject("MenuManager", typeof(AudioSource));
            SceneManager.MoveGameObjectToScene(managerGo, scene);
            managerGo.AddComponent<MenuButtons>();
        }
        var mb = managerGo.GetComponent<MenuButtons>();
        mb.mainMenuPanel = main.gameObject;
        mb.levelSelectPanel = select.gameObject;
        mb.settingsPanel = optionsPanel.gameObject;
        mb.creditsPanel = null;
        mb.gameScene = SceneLoader.FirstLevelScene;
        EditorUtility.SetDirty(mb);

        Wire(play, mb.PlayGame);
        Wire(levels, mb.OpenLevelSelect);
        Wire(options, mb.OpenSettings);
        Wire(quit, mb.QuitGame);
        Wire(selectBack, mb.Back);
        Wire(optionsBack, mb.Back);

        select.gameObject.SetActive(false);
        optionsPanel.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // ================================================================== NÍVEIS (pausa + opções)

    static void BuildLevelUI(string path)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        Canvas canvas = PrepareCanvas(scene, 150); // por cima dos corações (100), por baixo do "YOU DIED" (200)
        Transform c = canvas.transform;

        SpeedHUD(c); // por baixo da pausa (criado primeiro)

        var overlay = Stretch("PauseOverlay", c, Vector2.zero, Vector2.one);
        Img(overlay, UISlot.PauseOverlay, raycast: true);
        Box("Fog", overlay, new Vector2(0, -470), new Vector2(2600, 220), UISlot.Fog, alpha: 0.22f);

        var card = Rect("PausePanel", c, new Vector2(0, -10), new Vector2(560, 700));
        card.gameObject.AddComponent<CanvasGroup>();
        var intro = card.gameObject.AddComponent<PanelIntro>();
        intro.animateScale = false; // o GameManager já anima a lápide a cair
        Tombstone(card, new Vector2(560, 700), UISlot.TombstoneBody, UISlot.TombstoneTop, true, out _);
        Cracks(card, new Vector2(560, 700));
        Box("Skull", card, new Vector2(0, 268), new Vector2(64, 78), UISlot.PauseSkull);
        Text("Header", card, "PAUSED", new Vector2(0, 190), new Vector2(500, 92), 66, UITextStyle.Engraved);
        var sub = Text("Sub", card, "rest in pause", new Vector2(0, 140), new Vector2(500, 36), 26, UITextStyle.Engraved);
        sub.fontStyle = FontStyles.Italic; sub.GetComponent<ThemedText>().keepFontStyle = true;
        var resume   = BoneButton("ResumeButton",   card, "RESUME",    new Vector2(0, 62),   new Vector2(380, 62), 30);
        var restart  = BoneButton("RestartButton",  card, "RESTART",   new Vector2(0, -16),  new Vector2(380, 62), 30);
        var options  = BoneButton("OptionsButton",  card, "OPTIONS",   new Vector2(0, -94),  new Vector2(380, 62), 30);
        var mainMenu = BoneButton("MainMenuButton", card, "MAIN MENU", new Vector2(0, -172), new Vector2(380, 62), 30);
        var quit     = BoneButton("QuitButton",     card, "QUIT",      new Vector2(0, -250), new Vector2(380, 62), 30);
        MossTufts(card, new Vector2(560, 700));
        intro.firstSelected = resume.gameObject;

        var optionsPanel = OptionsPanel(c, out Button optionsBack);

        var gm = Object.FindAnyObjectByType<GameManager>();
        var so = new SerializedObject(gm);
        so.FindProperty("pausePanel").objectReferenceValue = card.gameObject;
        so.FindProperty("pauseOverlay").objectReferenceValue = overlay.gameObject;
        so.FindProperty("resumeButton").objectReferenceValue = resume.gameObject;
        so.FindProperty("restartButton").objectReferenceValue = restart.gameObject;
        so.FindProperty("mainMenuButton").objectReferenceValue = mainMenu.gameObject;
        so.FindProperty("quitButton").objectReferenceValue = quit.gameObject;
        so.FindProperty("settingsButton").objectReferenceValue = options.gameObject;
        so.FindProperty("settingsPanel").objectReferenceValue = optionsPanel.gameObject;
        so.FindProperty("mainMenuScene").stringValue = SceneLoader.MainMenuScene;
        so.ApplyModifiedProperties();
        Wire(optionsBack, gm.CloseSettings);

        overlay.gameObject.SetActive(false);
        card.gameObject.SetActive(false);
        optionsPanel.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // ================================================================== PEÇAS

    static Canvas PrepareCanvas(Scene scene, int order)
    {
        var canvasGo = scene.GetRootGameObjects().FirstOrDefault(g => g.GetComponent<Canvas>() != null);
        if (canvasGo == null)
        {
            canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(canvasGo, scene);
        }
        canvasGo.name = "Canvas";
        canvasGo.layer = 5;
        foreach (Transform child in canvasGo.transform.Cast<Transform>().ToList())
            Object.DestroyImmediate(child.gameObject);

        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        if (canvasGo.GetComponent<GraphicRaycaster>() == null) canvasGo.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    static RectTransform Panel(string name, Transform parent)
    {
        var rt = Stretch(name, parent, Vector2.zero, Vector2.one);
        rt.gameObject.AddComponent<CanvasGroup>();
        rt.gameObject.AddComponent<PanelIntro>();
        return rt;
    }

    // ---------- Fundo do cemitério (só no Main Menu)
    static void BuildBackground(Transform canvas)
    {
        var bg = Stretch("Background", canvas, Vector2.zero, Vector2.one);
        var amb = bg.gameObject.AddComponent<GraveyardAmbience>();

        Img(Stretch("Sky", bg, Vector2.zero, Vector2.one), UISlot.Sky);
        Img(Stretch("SkyMid", bg, Vector2.zero, new Vector2(1, 0.62f)), UISlot.SkyMid);
        Img(Stretch("SkyLow", bg, Vector2.zero, new Vector2(1, 0.40f)), UISlot.SkyLow);

        var rnd = new System.Random(13);
        var stars = new List<Graphic>();
        for (int i = 0; i < 55; i++)
        {
            float s = 2 + rnd.Next(0, 4);
            stars.Add(Box("Star", bg, new Vector2(rnd.Next(-940, 940), rnd.Next(40, 520)), new Vector2(s, s), UISlot.Star,
                          alpha: 0.35f + (float)rnd.NextDouble() * 0.6f));
        }
        amb.stars = stars.ToArray();

        Vector2 m = new Vector2(790, 395);
        amb.moonGlow = Box("MoonGlow", bg, m, new Vector2(620, 620), UISlot.MoonGlow);
        Box("MoonHalo", bg, m, new Vector2(340, 340), UISlot.MoonHalo);
        Box("Moon", bg, m, new Vector2(210, 210), UISlot.Moon);
        Box("Crater", bg, m + new Vector2(-38, 28), new Vector2(42, 42), UISlot.MoonCrater);
        Box("Crater", bg, m + new Vector2(36, -28), new Vector2(28, 28), UISlot.MoonCrater, alpha: 0.9f);
        Box("Crater", bg, m + new Vector2(18, 42), new Vector2(16, 16), UISlot.MoonCrater, alpha: 0.9f);

        Bat(bg, new Vector2(420, 380), 1f);
        Bat(bg, new Vector2(500, 430), 0.7f);
        Bat(bg, new Vector2(-300, 440), 0.8f);

        Box("HillFar", bg, new Vector2(-520, -470), new Vector2(1500, 520), UISlot.HillFar);
        Box("HillFar", bg, new Vector2(620, -500), new Vector2(1700, 540), UISlot.HillFar);
        Box("HillNear", bg, new Vector2(0, -560), new Vector2(2600, 420), UISlot.HillNear);

        var tree = Rect("DeadTree", bg, new Vector2(-860, -160), new Vector2(10, 10));
        Box("Trunk", tree, new Vector2(0, 0), new Vector2(44, 420), UISlot.DeadTree);
        Box("Branch", tree, new Vector2(60, 120), new Vector2(150, 16), UISlot.DeadTree, rot: 28);
        Box("Branch", tree, new Vector2(120, 175), new Vector2(70, 10), UISlot.DeadTree, rot: 70);
        Box("Branch", tree, new Vector2(-50, 160), new Vector2(120, 14), UISlot.DeadTree, rot: -35);
        Box("Branch", tree, new Vector2(-95, 210), new Vector2(60, 9), UISlot.DeadTree, rot: -80);
        Box("Branch", tree, new Vector2(35, 215), new Vector2(90, 10), UISlot.DeadTree, rot: 55);

        var fence = Rect("IronFence", bg, Vector2.zero, new Vector2(10, 10));
        for (float x = 520; x <= 960; x += 34)
        {
            Box("Bar", fence, new Vector2(x, -270), new Vector2(6, 150), UISlot.Fence);
            Box("Tip", fence, new Vector2(x, -192), new Vector2(12, 12), UISlot.Fence, rot: 45);
        }
        Box("Rail", fence, new Vector2(740, -230), new Vector2(460, 6), UISlot.Fence);
        Box("Rail", fence, new Vector2(740, -310), new Vector2(460, 6), UISlot.Fence);

        Img(Stretch("Ground", bg, Vector2.zero, new Vector2(1, 0.185f)), UISlot.Ground);

        Grave(bg, new Vector2(-700, -255), new Vector2(120, 170), true);
        Grave(bg, new Vector2(640, -250), new Vector2(130, 190), true);
        Grave(bg, new Vector2(790, -270), new Vector2(100, 140), false);
        Grave(bg, new Vector2(905, -262), new Vector2(110, 160), false);
        Cross(bg, new Vector2(-565, -265), 150);
        Cross(bg, new Vector2(505, -258), 170);

        var rndG = new System.Random(5);
        for (int i = 0; i < 70; i++)
        {
            float x = -960 + i * 28 + rndG.Next(-8, 8);
            float h = 10 + rndG.Next(0, 18);
            Box("Grass", bg, new Vector2(x, -340 + h / 2f), new Vector2(5, h), UISlot.Grass, rot: rndG.Next(-18, 18));
        }

        amb.fog = new[]
        {
            Box("Fog", bg, new Vector2(-300, -330), new Vector2(1500, 140), UISlot.Fog, alpha: 0.13f).rectTransform,
            Box("Fog", bg, new Vector2(500, -360), new Vector2(1600, 150), UISlot.Fog, alpha: 0.11f).rectTransform,
            Box("Fog", bg, new Vector2(0, -430), new Vector2(2400, 180), UISlot.Fog, alpha: 0.13f).rectTransform,
        };

        Img(Stretch("VignetteTop", bg, new Vector2(0, 0.88f), Vector2.one), UISlot.Vignette, alpha: 0.30f);
        Img(Stretch("VignetteBottom", bg, Vector2.zero, new Vector2(1, 0.06f)), UISlot.Vignette, alpha: 0.35f);
    }

    static void Bat(Transform parent, Vector2 pos, float s)
    {
        var bat = Rect("Bat", parent, pos, new Vector2(10, 10));
        Box("WingL", bat, new Vector2(-10 * s, 2 * s), new Vector2(22 * s, 5 * s), UISlot.Bat, rot: 25);
        Box("WingR", bat, new Vector2(10 * s, 2 * s), new Vector2(22 * s, 5 * s), UISlot.Bat, rot: -25);
        Box("Body", bat, Vector2.zero, new Vector2(7 * s, 7 * s), UISlot.Bat, rot: 45);
    }

    static void Grave(Transform parent, Vector2 pos, Vector2 size, bool rip)
    {
        var g = Rect("Grave", parent, pos, size);
        Tombstone(g, size, UISlot.Grave, UISlot.GraveTop, false, out _);
        if (rip) Text("RIP", g, "R.I.P.", new Vector2(0, size.y * 0.12f), new Vector2(size.x, 40), size.x * 0.22f, UITextStyle.Engraved);
    }

    static void Cross(Transform parent, Vector2 pos, float h)
    {
        var cr = Rect("Cross", parent, pos, new Vector2(h * 0.6f, h));
        Box("V", cr, Vector2.zero, new Vector2(h * 0.17f, h), UISlot.Cross);
        Box("H", cr, new Vector2(0, h * 0.2f), new Vector2(h * 0.62f, h * 0.17f), UISlot.Cross);
    }

    // Lápide: corpo + topo arredondado + base de terra. Devolve as partes (para mudar de cor).
    static Graphic[] Tombstone(RectTransform root, Vector2 size, UISlot bodySlot, UISlot topSlot, bool raycast, out Image body)
    {
        float capH = size.x * 0.55f;
        float bodyH = size.y - capH / 2f;
        body = Box("Stone", root, new Vector2(0, -size.y / 2f + bodyH / 2f), new Vector2(size.x, bodyH), bodySlot);
        body.raycastTarget = raycast;
        var cap = Box("StoneTop", root, new Vector2(0, size.y / 2f - capH / 2f), new Vector2(size.x, capH), topSlot);
        cap.raycastTarget = raycast;
        Box("Dirt", root, new Vector2(0, -size.y / 2f - 6), new Vector2(size.x * 1.15f, 18), UISlot.Dirt);
        return new Graphic[] { body, cap };
    }

    static void Cracks(RectTransform root, Vector2 size)
    {
        Box("Crack", root, new Vector2(size.x * 0.33f, size.y * 0.20f), new Vector2(4, 70), UISlot.Crack, rot: 20);
        Box("Crack", root, new Vector2(size.x * 0.37f, size.y * 0.12f), new Vector2(4, 40), UISlot.Crack, rot: -25);
        Box("Crack", root, new Vector2(-size.x * 0.38f, -size.y * 0.28f), new Vector2(4, 60), UISlot.Crack, rot: -15);
    }

    static void MossTufts(RectTransform root, Vector2 size)
    {
        var r = new System.Random(3);
        for (int i = 0; i < 9; i++)
        {
            float x = -size.x / 2f + 20 + i * (size.x - 40) / 8f;
            Box("Moss", root, new Vector2(x, -size.y / 2f + 10), new Vector2(26 + r.Next(0, 22), 14 + r.Next(0, 10)), UISlot.Moss);
        }
    }

    // ---------- Botão em forma de osso
    static Button BoneButton(string name, Transform parent, string text, Vector2 pos, Vector2 size, float fontSize)
    {
        var rt = Rect(name, parent, pos, size);
        var body = Img(rt, UISlot.ButtonBody, raycast: true);
        var parts = new List<Graphic> { body };
        float d = size.y * 0.62f;
        foreach (int sx in new[] { -1, 1 })
            foreach (int sy in new[] { -1, 1 })
                parts.Add(Box("BoneEnd", rt, new Vector2(sx * (size.x / 2f - size.y * 0.06f), sy * size.y * 0.27f), new Vector2(d, d), UISlot.ButtonEnd));

        var label = Text("Label", rt, text, Vector2.zero, size, fontSize, UITextStyle.ButtonLabel);

        var icons = new List<GameObject>();
        foreach (int sx in new[] { -1, 1 })
        {
            var ic = Box(sx < 0 ? "SkullL" : "SkullR", rt, new Vector2(sx * (size.x / 2f + size.y * 0.75f), 0), new Vector2(size.y * 0.62f, size.y * 0.76f), UISlot.ButtonIcon);
            if (sx > 0) ic.rectTransform.localScale = new Vector3(-1, 1, 1);
            ic.gameObject.SetActive(false);
            icons.Add(ic.gameObject);
        }

        var btn = rt.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = body;
        var fx = rt.gameObject.AddComponent<BoneButtonFX>();
        fx.themeStyle = UIButtonStyle.Bone;
        fx.tintTargets = parts.ToArray();
        fx.label = label;
        fx.hoverIcons = icons.ToArray();
        return btn;
    }

    // ---------- Lápide-botão de um nível
    static Button LevelCard(string name, Transform parent, Vector2 pos, string numeral, string title, out GameObject lockedMark)
    {
        var size = new Vector2(360, 470);
        var rt = Rect(name, parent, pos, size);
        var parts = Tombstone(rt, size, UISlot.TombstoneBody, UISlot.TombstoneTop, true, out Image body);
        Cracks(rt, size);
        Text("Level", rt, "LEVEL", new Vector2(0, 120), new Vector2(340, 48), 34, UITextStyle.Engraved);
        Text("Numeral", rt, numeral, new Vector2(0, 30), new Vector2(340, 160), 120, UITextStyle.Engraved);
        Text("Name", rt, title, new Vector2(0, -70), new Vector2(340, 36), 24, UITextStyle.Engraved);
        Box("Line", rt, new Vector2(0, -105), new Vector2(200, 4), UISlot.Crack);
        Text("RIP", rt, "R.I.P.", new Vector2(0, -140), new Vector2(340, 36), 26, UITextStyle.Engraved);
        MossTufts(rt, size);

        var icon = Box("SkullTop", rt, new Vector2(0, size.y / 2f + 40), new Vector2(56, 68), UISlot.ButtonIcon);
        icon.gameObject.SetActive(false);

        var locked = Rect("Locked", rt, Vector2.zero, size);
        float capH = size.x * 0.55f, bodyH = size.y - capH / 2f;
        Box("Shade", locked, new Vector2(0, -size.y / 2f + bodyH / 2f), new Vector2(size.x, bodyH), UISlot.LockShade);
        Box("ShadeTop", locked, new Vector2(0, size.y / 2f - capH / 2f), new Vector2(size.x, capH), UISlot.LockShadeTop);
        Box("Chain", locked, new Vector2(0, 20), new Vector2(size.x * 1.1f, 16), UISlot.Chain, rot: 28);
        Box("Chain", locked, new Vector2(0, 20), new Vector2(size.x * 1.1f, 16), UISlot.Chain, rot: -28);
        Box("Shackle", locked, new Vector2(0, 58), new Vector2(46, 46), UISlot.LockShackle);
        Box("ShackleHole", locked, new Vector2(0, 58), new Vector2(26, 26), UISlot.LockHole);
        Box("Lock", locked, new Vector2(0, 20), new Vector2(70, 58), UISlot.LockBody);
        Box("Keyhole", locked, new Vector2(0, 16), new Vector2(10, 22), UISlot.Keyhole);
        Text("LockedText", locked, "LOCKED", new Vector2(0, -60), new Vector2(300, 50), 36, UITextStyle.Locked);
        lockedMark = locked.gameObject;

        var btn = rt.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = body;
        var fx = rt.gameObject.AddComponent<BoneButtonFX>();
        fx.themeStyle = UIButtonStyle.Tombstone;
        fx.tintTargets = parts;
        fx.hoverIcons = new[] { icon.gameObject };
        return btn;
    }

    // ---------- Painel de opções (laje de pedra)
    static RectTransform OptionsPanel(Transform canvas, out Button back)
    {
        var panel = Panel("OptionsPanel", canvas);
        Box("SlabEdge", panel, Vector2.zero, new Vector2(1004, 784), UISlot.PanelEdge);
        var slab = Box("Slab", panel, Vector2.zero, new Vector2(980, 760), UISlot.PanelSlab);
        slab.raycastTarget = true;
        Box("Skull", panel, new Vector2(-440, 330), new Vector2(46, 56), UISlot.PanelIcon);
        Box("Skull", panel, new Vector2(440, 330), new Vector2(46, 56), UISlot.PanelIcon).rectTransform.localScale = new Vector3(-1, 1, 1);

        Text("Header", panel, "OPTIONS", new Vector2(0, 300), new Vector2(1700, 106), 76, UITextStyle.Title);
        Bone("Divider", panel, new Vector2(0, 236), 420, 12);

        var sm = panel.gameObject.AddComponent<SettingsMenu>();
        var master = SliderRow(panel, "MASTER VOLUME", 150);
        var music  = SliderRow(panel, "MUSIC VOLUME", 70);
        var sfx    = SliderRow(panel, "SFX VOLUME", -10);
        var full   = ToggleRow(panel, "FULLSCREEN", -90);
        var res    = DropdownRow(panel, "RESOLUTION", -170);
        back = BoneButton("BackButton", panel, "BACK", new Vector2(0, -290), new Vector2(320, 68), 34);

        var so = new SerializedObject(sm);
        so.FindProperty("masterVolumeSlider").objectReferenceValue = master;
        so.FindProperty("musicVolumeSlider").objectReferenceValue = music;
        so.FindProperty("sfxVolumeSlider").objectReferenceValue = sfx;
        so.FindProperty("fullscreenToggle").objectReferenceValue = full;
        so.FindProperty("resolutionDropdown").objectReferenceValue = res;
        so.ApplyModifiedPropertiesWithoutUndo();

        panel.GetComponent<PanelIntro>().firstSelected = master.gameObject;
        return panel;
    }

    static DefaultControls.Resources UIRes()
    {
        Sprite ui = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        return new DefaultControls.Resources
        {
            standard = ui,
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
            dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
            mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd"),
        };
    }

    static void RowLabel(Transform parent, string text, float y)
    {
        Text(text + " Label", parent, text, new Vector2(-235, y), new Vector2(390, 50), 30, UITextStyle.RowLabel, TextAlignmentOptions.MidlineLeft);
    }

    static Slider SliderRow(Transform parent, string text, float y)
    {
        RowLabel(parent, text, y);
        var go = DefaultControls.CreateSlider(UIRes());
        SetLayer(go);
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchoredPosition = new Vector2(200, y);
        rt.sizeDelta = new Vector2(400, 22);
        go.name = text + " Slider";
        var s = go.GetComponent<Slider>();
        s.minValue = 0; s.maxValue = 1; s.value = 1;
        Theme(go.transform.Find("Background"), UISlot.SliderBackground);
        Theme(go.transform.Find("Fill Area/Fill"), UISlot.SliderFill);
        var handle = Theme(go.transform.Find("Handle Slide Area/Handle"), UISlot.SliderHandle);
        ((RectTransform)handle.transform).sizeDelta = new Vector2(40, 30);
        var cb = s.colors; cb.highlightedColor = new Color(0.8f, 1f, 0.85f); cb.selectedColor = new Color(0.8f, 1f, 0.85f); s.colors = cb;
        return s;
    }

    static Toggle ToggleRow(Transform parent, string text, float y)
    {
        RowLabel(parent, text, y);
        var go = DefaultControls.CreateToggle(UIRes());
        SetLayer(go);
        Object.DestroyImmediate(go.transform.Find("Label").gameObject);
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchoredPosition = new Vector2(28, y);
        rt.sizeDelta = new Vector2(52, 52);
        go.name = text + " Toggle";
        var bg = (RectTransform)go.transform.Find("Background");
        bg.anchorMin = Vector2.zero; bg.anchorMax = Vector2.one; bg.offsetMin = bg.offsetMax = Vector2.zero; bg.anchoredPosition = Vector2.zero;
        Theme(bg, UISlot.ToggleBackground);
        var check = (RectTransform)bg.Find("Checkmark");
        check.anchorMin = Vector2.zero; check.anchorMax = Vector2.one; check.offsetMin = new Vector2(6, 6); check.offsetMax = new Vector2(-6, -6);
        Theme(check, UISlot.ToggleCheck);
        var t = go.GetComponent<Toggle>();
        var cb = t.colors; cb.highlightedColor = new Color(0.8f, 1f, 0.85f); cb.selectedColor = new Color(0.8f, 1f, 0.85f); t.colors = cb;
        return t;
    }

    static TMP_Dropdown DropdownRow(Transform parent, string text, float y)
    {
        RowLabel(parent, text, y);
        var r = UIRes();
        var go = TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources
        {
            standard = r.standard, background = r.background, inputField = r.inputField, knob = r.knob,
            checkmark = r.checkmark, dropdown = r.dropdown, mask = r.mask,
        });
        SetLayer(go);
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchoredPosition = new Vector2(200, y);
        rt.sizeDelta = new Vector2(400, 56);
        go.name = text + " Dropdown";
        var dd = go.GetComponent<TMP_Dropdown>();
        Theme(go.transform, UISlot.DropdownBackground);
        Theme(go.transform.Find("Arrow"), UISlot.DropdownArrow);
        ThemeText(dd.captionText, UITextStyle.DropdownText); dd.captionText.fontSize = 28;
        var template = dd.template;
        Theme(template, UISlot.DropdownList);
        template.sizeDelta = new Vector2(template.sizeDelta.x, 260);
        ThemeText(dd.itemText, UITextStyle.DropdownText); dd.itemText.fontSize = 26;
        Theme(template.Find("Viewport/Content/Item/Item Background"), UISlot.DropdownItem);
        Theme(template.Find("Viewport/Content/Item/Item Checkmark"), UISlot.DropdownCheck);
        var sb = template.Find("Scrollbar");
        if (sb) { Theme(sb, UISlot.ScrollbarBackground); Theme(sb.Find("Sliding Area/Handle"), UISlot.ScrollbarHandle); }
        var cb = dd.colors; cb.highlightedColor = new Color(0.8f, 1f, 0.85f); cb.selectedColor = new Color(0.8f, 1f, 0.85f); dd.colors = cb;
        return dd;
    }

    // ---------- Medidor de tiers de velocidade (canto superior direito)
    static void SpeedHUD(Transform canvas)
    {
        var panel = Rect("SpeedHUD", canvas, new Vector2(-30, -24), new Vector2(470, 118));
        panel.anchorMin = panel.anchorMax = new Vector2(1, 1);
        panel.pivot = new Vector2(1, 1);
        panel.anchoredPosition = new Vector2(-30, -24);
        Img(panel, UISlot.SpeedPanel);

        var label = Text("TierLabel", panel, "TIER 1  ·  JOG", new Vector2(0, 28), new Vector2(440, 46), 30, UITextStyle.HUDLabel);

        var pips = new List<ThemedGraphic>();
        for (int i = 0; i < 4; i++)
            pips.Add(Box("Pip" + (i + 1), panel, new Vector2(-185 + i * 42, -18), new Vector2(32, 40), UISlot.SpeedPip).GetComponent<ThemedGraphic>());

        var back = Rect("BarBack", panel, new Vector2(85, -18), new Vector2(250, 18));
        Img(back, UISlot.SpeedBarBack);
        var fill = Stretch("BarFill", back, Vector2.zero, new Vector2(0f, 1f));
        Img(fill, UISlot.SpeedBarFill);

        var hud = panel.gameObject.AddComponent<SpeedTierHUD>();
        hud.label = label;
        hud.pips = pips.ToArray();
        hud.barFill = fill;
    }

    // ---------- Osso decorativo
    static void Bone(string name, Transform parent, Vector2 pos, float length, float thick)
    {
        var b = Rect(name, parent, pos, new Vector2(length, thick));
        Img(b, UISlot.Divider);
        foreach (int sx in new[] { -1, 1 })
            foreach (int sy in new[] { -1, 1 })
                Box("End", b, new Vector2(sx * length / 2f, sy * thick * 0.45f), new Vector2(thick * 1.3f, thick * 1.3f), UISlot.DividerEnd);
    }

    // ================================================================== BÁSICOS (tudo passa pelo tema)

    static RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static RectTransform Stretch(string name, Transform parent, Vector2 aMin, Vector2 aMax)
    {
        var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    /// <summary>Image ligada a um slot do tema.</summary>
    static Image Img(RectTransform rt, UISlot slot, float alpha = 1f, bool raycast = false)
    {
        var i = rt.gameObject.GetComponent<Image>();
        if (i == null) i = rt.gameObject.AddComponent<Image>();
        i.raycastTarget = raycast;
        var tg = rt.gameObject.AddComponent<ThemedGraphic>();
        tg.slot = slot;
        tg.alphaMultiplier = alpha;
        tg.Apply();
        return i;
    }

    static Image Box(string name, Transform parent, Vector2 pos, Vector2 size, UISlot slot, float rot = 0f, float alpha = 1f)
    {
        var rt = Rect(name, parent, pos, size);
        rt.localRotation = Quaternion.Euler(0, 0, rot);
        return Img(rt, slot, alpha);
    }

    /// <summary>Liga uma Image já existente (ex.: dos controlos do Unity) a um slot.</summary>
    static Image Theme(Transform t, UISlot slot)
    {
        if (t == null) return null;
        var i = t.GetComponent<Image>();
        if (i == null) return null;
        var tg = t.GetComponent<ThemedGraphic>();
        if (tg == null) tg = t.gameObject.AddComponent<ThemedGraphic>();
        tg.slot = slot;
        tg.Apply();
        return i;
    }

    static TextMeshProUGUI Text(string name, Transform parent, string text, Vector2 pos, Vector2 size, float fontSize, UITextStyle style,
                                TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var rt = Rect(name, parent, pos, size);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = fontSize;
        t.alignment = align;
        t.raycastTarget = false;
        t.extraPadding = true;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        ThemeText(t, style);
        return t;
    }

    static void ThemeText(TMP_Text t, UITextStyle style)
    {
        var tt = t.GetComponent<ThemedText>();
        if (tt == null) tt = t.gameObject.AddComponent<ThemedText>();
        tt.style = style;
        tt.Apply();
    }

    static void Wire(Button b, UnityAction action)
    {
        for (int i = b.onClick.GetPersistentEventCount() - 1; i >= 0; i--) UnityEventTools.RemovePersistentListener(b.onClick, i);
        UnityEventTools.AddPersistentListener(b.onClick, action);
        EditorUtility.SetDirty(b);
    }

    static void SetLayer(GameObject go)
    {
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5;
    }
}
