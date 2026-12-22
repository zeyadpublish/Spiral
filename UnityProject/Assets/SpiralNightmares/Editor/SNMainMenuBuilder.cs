// Spiral Nightmares - builds Scenes/SN_MainMenu.unity (main menu UI matching design_refs/main_menu_ui_reference.png),
// puts it at index 0 of EditorBuildSettings, then verifies it in edit mode and renders previews (no play mode).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SpiralNightmares;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class SNMainMenuBuilder
{
    const string ScenePath = "Assets/SpiralNightmares/Scenes/SN_MainMenu.unity";
    const string Tex = "Assets/SpiralNightmares/UI/Textures/";
    const string FontDir = "Assets/SpiralNightmares/UI/Fonts/";
    const string Out = "/workspace/spiral-nightmares/_acts/main_menu_preview";
    const float K = 1920f / 2048f; // reference image is 2048x1152

    static Font forum, cinzel;
    static Sprite bgSprite, vignette, leftShade, glow, titleSprite, ornament, spiralIcon, panelSprite, white;
    static StringBuilder rep = new StringBuilder();

    static readonly Color ItemColor = new Color32(206, 198, 187, 255);
    static readonly Color SelColor = new Color32(255, 226, 184, 255);
    static readonly Color FooterColor = new Color32(150, 147, 138, 200);
    static readonly Color Gold = new Color32(232, 196, 146, 255);

    static readonly string[] ChapterNames = { "Sunken Necropolis", "Candy Factory", "Floating Carnevale", "Abandoned Institute", "Foundry of Hollows", "Mirror Lighthouse" };
    static readonly string[] ChapterSuffix = { "SunkenNecropolis", "CandyFactory", "FloatingCarnevale", "AbandonedInstitute", "FoundryOfHollows", "MirrorLighthouse" };
    static readonly string[] ActNames = { "Arrival", "Mechanisms", "Gauntlet", "Boss & Mirror" };

    [MenuItem("Spiral/Build Main Menu")]
    public static void Run()
    {
        int code = 0;
        try
        {
            Directory.CreateDirectory(Out);
            Build();
            Verify();
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            rep.AppendLine("EXCEPTION " + ex);
            code = 1;
        }
        try { File.WriteAllText(Out + "/verify.txt", rep.ToString()); } catch { }
        EditorApplication.Exit(code);
    }

    // ---------------- import settings ----------------

    static void SetupImports()
    {
        foreach (var n in new[] { "MainMenuBackground", "MenuVignette", "MenuLeftShade", "MenuSelectGlow", "MenuPanel", "title_spiral", "title_ornament", "select_spiral" })
        {
            string p = Tex + n + ".png";
            var ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti == null) { AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport); ti = AssetImporter.GetAtPath(p) as TextureImporter; }
            if (ti == null) throw new Exception("Missing texture " + p);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 4096;
            ti.textureCompression = n == "MainMenuBackground" ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
            var st = new TextureImporterSettings();
            ti.ReadTextureSettings(st);
            st.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(st);
            ti.SaveAndReimport();
        }
        AssetDatabase.ImportAsset(FontDir + "Forum-Regular.ttf", ImportAssetOptions.ForceSynchronousImport);
        AssetDatabase.ImportAsset(FontDir + "Cinzel.ttf", ImportAssetOptions.ForceSynchronousImport);
    }

    static Sprite S(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(Tex + n + ".png");

    // ---------------- helpers ----------------

    static RectTransform RT(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    // place by reference-image pixel rect (2048x1152, origin top-left); anchor = pivot
    static void Place(RectTransform rt, float x0, float y0, float x1, float y1, Vector2 anchor)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = anchor;
        float cx = (x0 + x1) * 0.5f * K, cy = (y0 + y1) * 0.5f * K;
        rt.sizeDelta = new Vector2((x1 - x0) * K, (y1 - y0) * K);
        rt.anchoredPosition = new Vector2(cx - anchor.x * 1920f, -(cy - (1f - anchor.y) * 1080f));
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    static Image Img(string name, Transform parent, Sprite s, Color c, bool raycast = false)
    {
        var rt = RT(name, parent);
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = s; im.color = c; im.raycastTarget = raycast;
        if (s != null && s.border != Vector4.zero) im.type = Image.Type.Sliced;
        return im;
    }

    static Text Txt(string name, Transform parent, string text, Font f, int size, Color c, TextAnchor align, float spacing = 0f)
    {
        var rt = RT(name, parent);
        var t = rt.gameObject.AddComponent<Text>();
        t.text = text; t.font = f; t.fontSize = size; t.color = c; t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.supportRichText = false;
        if (spacing > 0f) t.text = Spaced(text, spacing);
        var sh = rt.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.65f);
        sh.effectDistance = new Vector2(1.2f, -1.2f);
        return t;
    }

    static string Spaced(string s, float n)
    {
        // n = number of spaces between characters (approx tracking)
        string sep = new string(' ', Mathf.RoundToInt(n));
        return string.Join(sep, s.ToCharArray().Select(ch => ch.ToString()).ToArray());
    }

    static Button MakeButton(string name, Transform parent, out Image hit)
    {
        var rt = RT(name, parent);
        hit = rt.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);
        hit.raycastTarget = true;
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = hit;
        b.transition = Selectable.Transition.None;
        var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
        rt.gameObject.AddComponent<SNMenuItem>();
        return b;
    }

    static void ExplicitNav(Selectable s, Selectable up, Selectable down, Selectable left = null, Selectable right = null)
    {
        var n = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down, selectOnLeft = left, selectOnRight = right };
        s.navigation = n;
    }

    // ---------------- build ----------------

    static void Build()
    {
        SetupImports();
        forum = AssetDatabase.LoadAssetAtPath<Font>(FontDir + "Forum-Regular.ttf");
        cinzel = AssetDatabase.LoadAssetAtPath<Font>(FontDir + "Cinzel.ttf");
        if (forum == null || cinzel == null) throw new Exception("Fonts missing");
        bgSprite = S("MainMenuBackground"); vignette = S("MenuVignette"); leftShade = S("MenuLeftShade");
        glow = S("MenuSelectGlow"); titleSprite = S("title_spiral"); ornament = S("title_ornament");
        spiralIcon = S("select_spiral"); panelSprite = S("MenuPanel");
        white = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // camera
        var camGo = new GameObject("MainCamera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.orthographic = true;
        cam.nearClipPlane = 0.1f; cam.farClipPlane = 100f;
        camGo.AddComponent<AudioListener>();

        // canvas
        var canvasGo = new GameObject("Canvas", typeof(RectTransform));
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 1f;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        var ctrl = canvasGo.AddComponent<SNMainMenuController>();
        var root = canvasGo.transform;

        // background
        var bg = Img("Background", root, bgSprite, Color.white);
        Stretch(bg.rectTransform);
        var shade = Img("LeftShade", root, leftShade, Color.white);
        Place(shade.rectTransform, 0, 300, 760, 860, new Vector2(0f, 0.5f));
        var vig = Img("Vignette", root, vignette, Color.white);
        Stretch(vig.rectTransform);

        // title
        var title = Img("Title_Spiral", root, titleSprite, Color.white);
        Place(title.rectTransform, 760, 50, 1300, 192, new Vector2(0.5f, 1f));
        var orn = Img("Title_Ornament", root, ornament, new Color(1f, 1f, 1f, 0.9f));
        Place(orn.rectTransform, 728, 186, 1312, 262, new Vector2(0.5f, 1f));

        // main menu group
        var menu = RT("MainMenu", root);
        Stretch(menu);
        var menuGroup = menu.gameObject.AddComponent<CanvasGroup>();
        ctrl.menuGroup = menuGroup;

        // selection marker: glow + spiral icon (moves to selected item)
        var marker = RT("SelectionMarker", menu);
        marker.anchorMin = marker.anchorMax = new Vector2(0f, 1f);
        marker.pivot = new Vector2(0f, 0.5f);
        marker.sizeDelta = new Vector2(400f * K, 76f * K);
        marker.anchoredPosition = new Vector2(0f, -440f * K);
        marker.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
        var g = Img("Glow", marker, glow, Color.white);
        Stretch(g.rectTransform);
        var icon = Img("SpiralIcon", marker, spiralIcon, Color.white);
        icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        icon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        icon.rectTransform.sizeDelta = new Vector2(94f * K, 72f * K);
        icon.rectTransform.anchoredPosition = new Vector2(105f * K, 0f);
        ctrl.selectionMarker = marker;

        // items (reference order; Singleplayer -> Chapter Select)
        string[] labels = { "Continue", "New Game", "Chapter Select", "Multiplayer", "Settings", "Quit" };
        float[] centers = { 440f, 494f, 544f, 591f, 640f, 687f };
        var buttons = new List<Button>();
        for (int i = 0; i < labels.Length; i++)
        {
            Image hit;
            var b = MakeButton("Btn_" + labels[i].Replace(" ", ""), menu, out hit);
            Place(hit.rectTransform, 40, centers[i] - 24f, 440, centers[i] + 24f, new Vector2(0f, 1f));
            var t = Txt("Label", b.transform, labels[i], forum, 31, ItemColor, TextAnchor.MiddleCenter);
            Stretch(t.rectTransform);
            buttons.Add(b);
        }
        for (int i = 0; i < buttons.Count; i++)
            ExplicitNav(buttons[i], buttons[(i - 1 + buttons.Count) % buttons.Count], buttons[(i + 1) % buttons.Count]);

        ctrl.menuButtons = buttons;
        ctrl.continueButton = buttons[0];
        ctrl.continueLabel = buttons[0].GetComponentInChildren<Text>();
        UnityEventTools.AddPersistentListener(buttons[0].onClick, ctrl.OnContinue);
        UnityEventTools.AddPersistentListener(buttons[1].onClick, ctrl.OnNewGame);
        UnityEventTools.AddPersistentListener(buttons[2].onClick, ctrl.OnChapterSelect);
        UnityEventTools.AddPersistentListener(buttons[3].onClick, ctrl.OnMultiplayer);
        UnityEventTools.AddPersistentListener(buttons[4].onClick, ctrl.OnSettings);
        UnityEventTools.AddPersistentListener(buttons[5].onClick, ctrl.OnQuit);

        // footer
        var ver = Txt("Version", root, "v1.0.2   \u2022   BUILD 2026.03", cinzel, 15, FooterColor, TextAnchor.MiddleLeft);
        Place(ver.rectTransform, 30, 1104, 330, 1130, new Vector2(0f, 0f));
        var hints = Txt("Hints", root, "ENTER  SELECT        ESC  BACK", cinzel, 15, FooterColor, TextAnchor.MiddleRight);
        Place(hints.rectTransform, 1500, 1104, 2016, 1130, new Vector2(1f, 0f));

        // panels
        ctrl.chapterPanel = BuildChapterPanel(root, ctrl);
        ctrl.settingsPanel = BuildSettingsPanel(root, ctrl);
        ctrl.multiplayerPanel = BuildMultiplayerPanel(root, ctrl);

        // fade overlay
        var fade = Img("FadeOverlay", root, null, new Color(0f, 0f, 0f, 0f), true);
        Stretch(fade.rectTransform);
        ctrl.fadeOverlay = fade.gameObject;
        ctrl.fadeImage = fade;
        fade.gameObject.SetActive(false);

        // event system (new Input System only project)
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        var ui = es.AddComponent<InputSystemUIInputModule>();
        ui.AssignDefaultActions();

        EditorSceneManager.SaveScene(scene, ScenePath);

        // build settings: menu at index 0, keep everything else in its previous order
        var list = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
        list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
        AssetDatabase.SaveAssets();
        rep.AppendLine("Built " + ScenePath);
    }

    static GameObject MakeOverlay(string name, Transform root, string heading, out RectTransform panel, float pw, float ph)
    {
        var ov = RT(name, root);
        Stretch(ov);
        var dim = ov.gameObject.AddComponent<Image>();
        dim.color = new Color(0.01f, 0.02f, 0.025f, 0.62f);
        dim.raycastTarget = true;

        panel = RT("Panel", ov);
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(pw, ph);
        panel.anchoredPosition = Vector2.zero;
        var pim = panel.gameObject.AddComponent<Image>();
        pim.sprite = panelSprite; pim.color = Color.white; pim.raycastTarget = true;
        var outline = panel.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.72f, 0.66f, 0.55f, 0.28f);
        outline.effectDistance = new Vector2(1f, -1f);

        var h = Txt("Heading", panel, heading, cinzel, 40, new Color32(232, 222, 204, 255), TextAnchor.MiddleCenter, 2);
        h.rectTransform.anchorMin = new Vector2(0f, 1f); h.rectTransform.anchorMax = new Vector2(1f, 1f);
        h.rectTransform.pivot = new Vector2(0.5f, 1f);
        h.rectTransform.sizeDelta = new Vector2(0f, 60f);
        h.rectTransform.anchoredPosition = new Vector2(0f, -34f);

        var line = Img("HeadingLine", panel, null, new Color(0.78f, 0.72f, 0.6f, 0.35f));
        line.rectTransform.anchorMin = new Vector2(0.5f, 1f); line.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        line.rectTransform.pivot = new Vector2(0.5f, 1f);
        line.rectTransform.sizeDelta = new Vector2(pw * 0.42f, 1.5f);
        line.rectTransform.anchoredPosition = new Vector2(0f, -104f);
        return ov.gameObject;
    }

    static Button PanelButton(string name, Transform parent, string label, Vector2 pos, Vector2 size, int fontSize, out Text txt)
    {
        Image hit;
        var b = MakeButton(name, parent, out hit);
        var rt = hit.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size; rt.anchoredPosition = pos;
        hit.color = new Color(1f, 1f, 1f, 0.035f);
        var ol = rt.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(0.75f, 0.7f, 0.58f, 0.18f);
        ol.effectDistance = new Vector2(1f, -1f);
        txt = Txt("Label", b.transform, label, forum, fontSize, ItemColor, TextAnchor.MiddleCenter);
        Stretch(txt.rectTransform);
        var cb = b.colors;
        b.transition = Selectable.Transition.ColorTint;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1f, 0.9f, 0.72f, 1f);
        cb.selectedColor = new Color(1f, 0.88f, 0.66f, 1f);
        cb.pressedColor = new Color(0.9f, 0.8f, 0.6f, 1f);
        cb.fadeDuration = 0.08f;
        b.colors = cb;
        b.targetGraphic = txt;
        return b;
    }

    static GameObject BuildChapterPanel(Transform root, SNMainMenuController ctrl)
    {
        RectTransform panel;
        float pw = 1560f, ph = 760f;
        var ov = MakeOverlay("ChapterSelectPanel", root, "CHAPTER SELECT", out panel, pw, ph);
        ctrl.chapterButtons = new List<Button>();
        float colW = 240f, gap = 12f;
        float totalW = 6 * colW + 5 * gap;
        float left = -totalW * 0.5f + colW * 0.5f;
        var grid = new Button[6, 4];
        for (int c = 0; c < 6; c++)
        {
            float x = left + c * (colW + gap);
            var num = Txt("ChapterNum_" + (c + 1), panel, "CHAPTER " + (c + 1), cinzel, 17, Gold, TextAnchor.MiddleCenter, 2);
            num.rectTransform.anchorMin = num.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            num.rectTransform.sizeDelta = new Vector2(colW, 26f);
            num.rectTransform.anchoredPosition = new Vector2(x, ph * 0.5f - 150f);
            var nm = Txt("ChapterName_" + (c + 1), panel, ChapterNames[c], forum, 25, new Color32(222, 214, 200, 255), TextAnchor.MiddleCenter);
            nm.rectTransform.anchorMin = nm.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            nm.rectTransform.sizeDelta = new Vector2(colW, 32f);
            nm.rectTransform.anchoredPosition = new Vector2(x, ph * 0.5f - 182f);

            for (int a = 0; a < 4; a++)
            {
                Text t;
                float y = ph * 0.5f - 250f - a * 92f;
                var b = PanelButton("Act_" + (c + 1) + "_" + (a + 1), panel, "Act " + (a + 1) + "   \u00B7   " + ActNames[a], new Vector2(x, y), new Vector2(colW, 74f), 24, out t);
                var scene = "SN_Ch" + (c + 1) + "_Act" + (a + 1) + "_" + ChapterSuffix[c];
                var cb = b.gameObject.AddComponent<SNChapterButton>();
                cb.menu = ctrl; cb.sceneName = scene;
                UnityEventTools.AddPersistentListener(b.onClick, cb.Click);
                grid[c, a] = b;
                ctrl.chapterButtons.Add(b);
            }
        }
        for (int c = 0; c < 6; c++)
            for (int a = 0; a < 4; a++)
                ExplicitNav(grid[c, a], a > 0 ? grid[c, a - 1] : null, a < 3 ? grid[c, a + 1] : null, c > 0 ? grid[c - 1, a] : null, c < 5 ? grid[c + 1, a] : null);

        var back = Txt("BackHint", panel, "ESC  BACK", cinzel, 15, FooterColor, TextAnchor.MiddleCenter);
        back.rectTransform.anchorMin = back.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        back.rectTransform.sizeDelta = new Vector2(300f, 24f);
        back.rectTransform.anchoredPosition = new Vector2(0f, 30f);
        ov.SetActive(false);
        return ov;
    }

    static Text Row(Transform panel, string label, float y, out RectTransform rowRt)
    {
        rowRt = RT("Row_" + label.Replace(" ", ""), panel);
        rowRt.anchorMin = rowRt.anchorMax = new Vector2(0.5f, 0.5f);
        rowRt.sizeDelta = new Vector2(760f, 60f);
        rowRt.anchoredPosition = new Vector2(0f, y);
        var l = Txt("Label", rowRt, label, forum, 30, ItemColor, TextAnchor.MiddleLeft);
        l.rectTransform.anchorMin = new Vector2(0f, 0f); l.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        l.rectTransform.offsetMin = Vector2.zero; l.rectTransform.offsetMax = Vector2.zero;
        return l;
    }

    static GameObject BuildSettingsPanel(Transform root, SNMainMenuController ctrl)
    {
        RectTransform panel;
        float pw = 960f, ph = 720f;
        var ov = MakeOverlay("SettingsPanel", root, "SETTINGS", out panel, pw, ph);

        // master volume
        RectTransform row;
        Row(panel, "Master Volume", 190f, out row);
        var sliderRt = RT("VolumeSlider", row);
        sliderRt.anchorMin = sliderRt.anchorMax = new Vector2(1f, 0.5f);
        sliderRt.pivot = new Vector2(1f, 0.5f);
        sliderRt.sizeDelta = new Vector2(300f, 24f);
        sliderRt.anchoredPosition = new Vector2(-90f, 0f);
        var slider = sliderRt.gameObject.AddComponent<Slider>();
        var bg = Img("Background", sliderRt, null, new Color(1f, 1f, 1f, 0.12f), true);
        bg.rectTransform.anchorMin = new Vector2(0f, 0.5f); bg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        bg.rectTransform.sizeDelta = new Vector2(0f, 4f); bg.rectTransform.anchoredPosition = Vector2.zero;
        var fillArea = RT("Fill Area", sliderRt);
        fillArea.anchorMin = new Vector2(0f, 0.5f); fillArea.anchorMax = new Vector2(1f, 0.5f);
        fillArea.sizeDelta = new Vector2(-16f, 4f); fillArea.anchoredPosition = Vector2.zero;
        var fill = Img("Fill", fillArea, null, Gold);
        Stretch(fill.rectTransform);
        var handleArea = RT("Handle Slide Area", sliderRt);
        Stretch(handleArea);
        handleArea.offsetMin = new Vector2(8f, 0f); handleArea.offsetMax = new Vector2(-8f, 0f);
        var handle = Img("Handle", handleArea, white, new Color32(240, 226, 200, 255), true);
        handle.rectTransform.sizeDelta = new Vector2(16f, 16f);
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f; slider.maxValue = 1f; slider.value = 1f;
        sliderRt.gameObject.AddComponent<SNMenuItem>();
        var volVal = Txt("Value", row, "100%", forum, 26, new Color32(222, 214, 200, 255), TextAnchor.MiddleRight);
        volVal.rectTransform.anchorMin = new Vector2(1f, 0f); volVal.rectTransform.anchorMax = new Vector2(1f, 1f);
        volVal.rectTransform.pivot = new Vector2(1f, 0.5f);
        volVal.rectTransform.sizeDelta = new Vector2(80f, 0f);
        volVal.rectTransform.anchoredPosition = Vector2.zero;
        ctrl.volumeSlider = slider;
        ctrl.volumeValue = volVal;

        // quality
        RectTransform qrow;
        Row(panel, "Quality", 110f, out qrow);
        Text tmp;
        var qd = PanelButton("QualityDown", qrow, "\u2039", Vector2.zero, new Vector2(44f, 44f), 32, out tmp);
        var qdr = qd.GetComponent<RectTransform>();
        qdr.anchorMin = qdr.anchorMax = new Vector2(1f, 0.5f); qdr.anchoredPosition = new Vector2(-368f, 0f);
        var qu = PanelButton("QualityUp", qrow, "\u203A", Vector2.zero, new Vector2(44f, 44f), 32, out tmp);
        var qur = qu.GetComponent<RectTransform>();
        qur.anchorMin = qur.anchorMax = new Vector2(1f, 0.5f); qur.anchoredPosition = new Vector2(-112f, 0f);
        UnityEventTools.AddPersistentListener(qd.onClick, ctrl.QualityDown);
        UnityEventTools.AddPersistentListener(qu.onClick, ctrl.QualityUp);
        var qv = Txt("QualityValue", qrow, "High", forum, 28, new Color32(222, 214, 200, 255), TextAnchor.MiddleCenter);
        qv.rectTransform.anchorMin = qv.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        qv.rectTransform.sizeDelta = new Vector2(200f, 44f);
        qv.rectTransform.anchoredPosition = new Vector2(-240f, 0f);
        ctrl.qualityValue = qv;

        // fullscreen
        RectTransform frow;
        Row(panel, "Fullscreen", 30f, out frow);
        var fb = PanelButton("FullscreenToggle", frow, "On", Vector2.zero, new Vector2(300f, 46f), 28, out tmp);
        var fbr = fb.GetComponent<RectTransform>();
        fbr.anchorMin = fbr.anchorMax = new Vector2(1f, 0.5f); fbr.anchoredPosition = new Vector2(-240f, 0f);
        UnityEventTools.AddPersistentListener(fb.onClick, ctrl.ToggleFullscreen);
        ctrl.fullscreenValue = tmp;

        // controls summary
        var cl = Txt("ControlsHeading", panel, "CONTROLS", cinzel, 18, Gold, TextAnchor.MiddleCenter, 2);
        cl.rectTransform.anchorMin = cl.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        cl.rectTransform.sizeDelta = new Vector2(400f, 28f);
        cl.rectTransform.anchoredPosition = new Vector2(0f, -50f);
        string controls =
            "Move   W A S D  /  Left Stick          Jump   Space  /  A\n" +
            "Interact / Grab   E  /  X                  Crouch   Ctrl  /  B\n" +
            "Use Tool   Left Mouse  /  RT            Sprint   Shift  /  LB\n" +
            "Menu   Arrows / Stick,   Enter / A  select,   Esc / B  back";
        var ct = Txt("Controls", panel, controls, forum, 23, new Color32(196, 190, 180, 255), TextAnchor.UpperCenter);
        ct.rectTransform.anchorMin = ct.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        ct.rectTransform.sizeDelta = new Vector2(860f, 150f);
        ct.rectTransform.anchoredPosition = new Vector2(0f, -140f);
        ct.lineSpacing = 1.25f;

        Text bt;
        var back = PanelButton("Back", panel, "Back", new Vector2(0f, -ph * 0.5f + 52f), new Vector2(200f, 50f), 28, out bt);
        UnityEventTools.AddPersistentListener(back.onClick, ctrl.OnBack);

        ExplicitNav(slider, back, qd);
        ExplicitNav(qd, slider, fb, null, qu);
        ExplicitNav(qu, slider, fb, qd, null);
        ExplicitNav(fb, qd, back);
        ExplicitNav(back, fb, slider);
        ov.SetActive(false);
        return ov;
    }

    static GameObject BuildMultiplayerPanel(Transform root, SNMainMenuController ctrl)
    {
        RectTransform panel;
        var ov = MakeOverlay("MultiplayerPanel", root, "MULTIPLAYER", out panel, 820f, 400f);
        var t = Txt("Info", panel, "Online co-op multiplayer is coming in a later update.\nFor now, play the story from New Game.", forum, 28, ItemColor, TextAnchor.MiddleCenter);
        t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        t.rectTransform.sizeDelta = new Vector2(740f, 120f);
        t.rectTransform.anchoredPosition = new Vector2(0f, 10f);
        t.lineSpacing = 1.3f;
        Text bt;
        var back = PanelButton("Back", panel, "Back", new Vector2(0f, -130f), new Vector2(200f, 50f), 28, out bt);
        UnityEventTools.AddPersistentListener(back.onClick, ctrl.OnBack);
        ov.SetActive(false);
        return ov;
    }

    // ---------------- verify ----------------

    static void Shot(Camera cam, string file)
    {
        int w = 1920, h = 1080;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        var prev = RenderTexture.active;
        cam.targetTexture = rt;
        Canvas.ForceUpdateCanvases();
        cam.Render(); cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        cam.targetTexture = null; RenderTexture.active = prev;
        File.WriteAllBytes(Out + "/" + file, tex.EncodeToPNG());
        // stats
        var px = tex.GetPixels32();
        int mag = 0, black = 0;
        foreach (var p in px)
        {
            if (p.r > 200 && p.b > 200 && p.g < 80) mag++;
            if (p.r < 3 && p.g < 3 && p.b < 3) black++;
        }
        rep.AppendLine(file + ": magenta " + (100f * mag / px.Length).ToString("F3") + "%, pure black " + (100f * black / px.Length).ToString("F2") + "%");
        rt.Release();
    }

    static void Verify()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
        int missing = 0;
        foreach (var t in all) missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
        rep.AppendLine("Objects: " + all.Length + ", missing scripts: " + missing);

        var canvas = Object.FindFirstObjectByType<Canvas>();
        var scaler = canvas.GetComponent<CanvasScaler>();
        rep.AppendLine("Canvas mode: " + canvas.renderMode + ", camera: " + (canvas.worldCamera ? canvas.worldCamera.name : "none") + ", planeDistance " + canvas.planeDistance +
                       ", scaler " + scaler.uiScaleMode + " " + scaler.referenceResolution + " match " + scaler.matchWidthOrHeight);
        var es = Object.FindFirstObjectByType<EventSystem>();
        rep.AppendLine("EventSystem: " + (es != null) + ", InputSystemUIInputModule: " + (es != null && es.GetComponent<InputSystemUIInputModule>() != null));
        var ctrl = Object.FindFirstObjectByType<SNMainMenuController>();
        rep.AppendLine("Controller: " + (ctrl != null) + ", menu buttons " + ctrl.menuButtons.Count + " [" + string.Join(", ", ctrl.menuButtons.Select(b => b.GetComponentInChildren<Text>().text).ToArray()) + "]" +
                       ", chapter buttons " + ctrl.chapterButtons.Count);
        int badScenes = 0;
        foreach (var cb in ctrl.chapterButtons.Select(b => b.GetComponent<SNChapterButton>()).Where(x => x != null).ToList())
        {
            bool inBuild = EditorBuildSettings.scenes.Any(s => s.enabled && s.path.EndsWith("/" + cb.sceneName + ".unity"));
            if (!inBuild) { badScenes++; rep.AppendLine("  chapter scene missing from build: " + cb.sceneName); }
        }
        rep.AppendLine("Chapter button components: " + ctrl.chapterButtons.Count(b => b.GetComponent<SNChapterButton>() != null) + ", pointing at scenes in build: " + (ctrl.chapterButtons.Count - badScenes) + "/" + ctrl.chapterButtons.Count);
        int persistent = ctrl.menuButtons.Sum(b => b.onClick.GetPersistentEventCount());
        rep.AppendLine("Main button persistent onClick handlers: " + persistent);

        // images / fonts
        int noSprite = 0, noFont = 0;
        foreach (var im in Object.FindObjectsByType<Image>(FindObjectsInactive.Include))
            if (im.sprite == null && im.gameObject.name != "FadeOverlay" && !im.gameObject.name.Contains("Panel") && im.GetComponent<Button>() == null
                && im.gameObject.name != "Background" && im.gameObject.name != "Fill" && im.gameObject.name != "HeadingLine") noSprite++;
        foreach (var tx in Object.FindObjectsByType<Text>(FindObjectsInactive.Include)) if (tx.font == null) noFont++;
        rep.AppendLine("Images without sprite (unexpected): " + noSprite + ", texts without font: " + noFont);
        int cross = all.Count(t => t.name.ToLower().Contains("cross"));
        rep.AppendLine("Cross-named objects: " + cross);
        rep.AppendLine("Background sprite: " + (S("MainMenuBackground") != null) + " " + S("MainMenuBackground").texture.width + "x" + S("MainMenuBackground").texture.height);

        var bs = EditorBuildSettings.scenes;
        rep.AppendLine("EditorBuildSettings (" + bs.Length + "): " + string.Join(" | ", bs.Select(s => Path.GetFileNameWithoutExtension(s.path)).ToArray()));
        int acts = bs.Count(s => Path.GetFileName(s.path).StartsWith("SN_Ch"));
        rep.AppendLine("Index 0 is main menu: " + (bs[0].path == ScenePath) + ", chapter act scenes present: " + acts + "/24");

        var cam = Camera.main;
        // preview state: emulate a saved game so Continue is shown active (reference shows Continue highlighted)
        ctrl.continueButton.interactable = true;
        ctrl.continueLabel.color = ItemColor;
        ctrl.chapterPanel.SetActive(false); ctrl.settingsPanel.SetActive(false); ctrl.multiplayerPanel.SetActive(false);
        ctrl.selectionMarker.anchoredPosition = new Vector2(0f, -440f * K);
        Shot(cam, "main_menu.png");

        ctrl.menuGroup.alpha = 0f;
        ctrl.selectionMarker.gameObject.SetActive(false);
        ctrl.chapterPanel.SetActive(true);
        Shot(cam, "chapter_select.png");
        ctrl.chapterPanel.SetActive(false);
        ctrl.settingsPanel.SetActive(true);
        Shot(cam, "settings.png");
        ctrl.settingsPanel.SetActive(false);
        ctrl.menuGroup.alpha = 1f;
        ctrl.selectionMarker.gameObject.SetActive(true);
        rep.AppendLine("Verify done.");
    }
}
