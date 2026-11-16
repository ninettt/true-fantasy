using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

/// <summary>
/// 一键生成标题（菜单）场景：Assets/Scenes/Title.unity
/// 菜单入口：顶部菜单 True Fantasy → 重建标题场景
/// 生成的东西：相机 / Canvas(1920x1080, Expand) / EventSystem / 标题文字 / 三个按钮 / 设置面板
/// 字体：优先用 Assets/Fonts/NotoSansSC-VF.ttf 生成动态 SDF 字体资产（没有就用 simhei.ttf）
/// </summary>
public static class TrueFantasyMenuBuilder
{
    const string ScenePath = "Assets/Scenes/Title.unity";
    const string FontDir = "Assets/Fonts";
    const string FontPref = FontDir + "/NotoSansSC-VF.ttf";
    const string FontFallback = FontDir + "/simhei.ttf";
    const string FontAssetPath = FontDir + "/NotoSansSC SDF.asset";

    static readonly Color BgColor = new Color(0.02f, 0.027f, 0.047f, 1f);      // #05070C
    static readonly Color PanelColor = new Color(0.027f, 0.043f, 0.07f, 0.96f); // #070B12
    static readonly Color BtnColor = new Color(0.055f, 0.1f, 0.13f, 0.92f);     // #0E1A22
    static readonly Color Cyan = new Color(0.5f, 0.976f, 1f, 1f);               // #7FF9FF
    static readonly Color Dim = new Color(0.24f, 0.43f, 0.47f, 1f);             // #3E6E78

    [MenuItem("True Fantasy/重建标题场景", false, 1)]
    public static void BuildTitleScene()
    {
        if (!EditorUtility.DisplayDialog("重建标题场景",
                "会覆盖:\n" + ScenePath + "\n\nContinue?", "建", "算了"))
            return;

        if (!AssetDatabase.IsValidFolder(FontDir))
        {
            Debug.LogError("[菜单] 找不到 " + FontDir + "，先把字体放进工程");
            return;
        }

        var fontAsset = EnsureFontAsset();
        if (fontAsset == null) return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ── 相机 ──
        var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camGo.tag = "MainCamera";
        var cam = camGo.GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = BgColor;
        cam.transform.position = new Vector3(0, 0, -10);

        // ── Canvas ──
        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;   // 保证 1920x1080 内容完整可见
        scaler.referencePixelsPerUnit = 100;
        var root = canvasGo.transform;

        // ── EventSystem（新输入系统）──
        var esGo = new GameObject("EventSystem", typeof(EventSystem));
        var module = esGo.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();

        // ── 背景 ──
        var bg = MakeImage(root, "Background", BgColor);
        Stretch(bg.rectTransform);
        bg.raycastTarget = false;

        // ── 标题 ──
        var title = MakeText(root, "Title", "真实幻想", fontAsset, 140, Cyan, new Vector2(0, 215), new Vector2(1400, 220));
        title.fontStyle = FontStyles.Bold;
        title.characterSpacing = 12f;

        var sub = MakeText(root, "Subtitle", "TRUE  FANTASY", fontAsset, 34, Dim, new Vector2(0, 105), new Vector2(1400, 60));
        sub.characterSpacing = 22f;

        // ── 三个按钮 ──
        var menuGo = new GameObject("Menu");
        var menu = menuGo.AddComponent<MenuController>();
        menu.gameSceneName = "SampleScene";

        var btnPlay = MakeButton(root, "Btn_Start", "开始游戏", fontAsset, new Vector2(0, -20));
        var btnSet = MakeButton(root, "Btn_Settings", "设  置", fontAsset, new Vector2(0, -112));
        var btnQuit = MakeButton(root, "Btn_Quit", "退出", fontAsset, new Vector2(0, -204));

        UnityEventTools.AddPersistentListener(btnPlay.onClick, menu.PlayGame);
        UnityEventTools.AddPersistentListener(btnSet.onClick, menu.OpenSettings);
        UnityEventTools.AddPersistentListener(btnQuit.onClick, menu.QuitGame);

        // ── 设置面板（默认隐藏）──
        var panel = MakeImage(root, "SettingsPanel", PanelColor);
        Stretch(panel.rectTransform);

        var pTitle = MakeText(panel.transform, "Title", "设  置", fontAsset, 60, Cyan, new Vector2(0, 300), new Vector2(900, 100));
        pTitle.characterSpacing = 10f;

        MakeText(panel.transform, "VolLabel", "主音量", fontAsset, 32, Dim, new Vector2(-260, 140), new Vector2(300, 50));
        var slider = MakeSlider(panel.transform, "Volume", new Vector2(120, 140), new Vector2(560, 26));
        slider.gameObject.AddComponent<MenuVolumeSlider>();

        var btnFull = MakeButton(panel.transform, "Btn_Fullscreen", "全屏：开", fontAsset, new Vector2(0, 10));
        var fullLabel = btnFull.GetComponentInChildren<TextMeshProUGUI>();
        UnityEventTools.AddPersistentListener(btnFull.onClick, menu.ToggleFullscreen);

        var btnBack = MakeButton(panel.transform, "Btn_Back", "返回", fontAsset, new Vector2(0, -100));
        UnityEventTools.AddPersistentListener(btnBack.onClick, menu.CloseSettings);

        var hint = MakeText(panel.transform, "Hint", "更多设置后面再加", fontAsset, 24, new Color(0.24f, 0.43f, 0.47f, 1f), new Vector2(0, -215), new Vector2(900, 40));

        menu.settingsPanel = panel.gameObject;
        menu.fullscreenLabel = fullLabel;
        panel.gameObject.SetActive(false);

        menuGo.transform.SetParent(null);

        // ── 保存 + 加进 Build Settings 第一位 ──
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings(ScenePath);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[菜单] 标题场景已生成：" + ScenePath + "（字体：" + fontAsset.name + "）");
    }

    // ───────────────────────── 工具 ─────────────────────────

    static TMP_FontAsset EnsureFontAsset()
    {
        var exist = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (exist != null) return exist;

        string path = AssetDatabase.LoadAssetAtPath<Font>(FontPref) != null ? FontPref : FontFallback;
        var font = AssetDatabase.LoadAssetAtPath<Font>(path);
        if (font == null)
        {
            Debug.LogError("[菜单] 字体文件都找不到：" + FontPref + " / " + FontFallback);
            return null;
        }

        var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                                               AtlasPopulationMode.Dynamic, true);
        fa.name = "NotoSansSC SDF";
        AssetDatabase.CreateAsset(fa, FontAssetPath);

        if (fa.atlasTextures != null && fa.atlasTextures.Length > 0 && fa.atlasTextures[0] != null)
        {
            fa.atlasTextures[0].name = fa.name + " Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        }
        if (fa.material != null)
        {
            fa.material.name = fa.name + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[菜单] 已生成动态字体资产：" + FontAssetPath + "（源：" + path + "）");
        return fa;
    }

    static Image MakeImage(Transform parent, string name, Color color, bool raycast = true)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static TextMeshProUGUI MakeText(Transform parent, string name, string text, TMP_FontAsset font,
                                    float size, Color color, Vector2 pos, Vector2 box)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;

        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;
        return t;
    }

    static Button MakeButton(Transform parent, string name, string label, TMP_FontAsset font, Vector2 pos)
    {
        var img = MakeImage(parent, name, BtnColor);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(440, 76);

        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;

        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.6f, 1f, 1f, 1f);
        colors.pressedColor = new Color(0.45f, 0.85f, 0.9f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.fadeDuration = 0.08f;
        btn.colors = colors;

        var t = MakeText(img.transform, "Label", label, font, 40, Cyan, Vector2.zero, new Vector2(420, 70));
        t.characterSpacing = 6f;
        return btn;
    }

    static Slider MakeSlider(Transform parent, string name, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Slider));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var bg = MakeImage(go.transform, "Background", new Color(0.1f, 0.18f, 0.22f, 1f));
        Stretch(bg.rectTransform);

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(go.transform, false);
        var faRt = fillArea.GetComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0, 0.25f);
        faRt.anchorMax = new Vector2(1, 0.75f);
        faRt.offsetMin = faRt.offsetMax = Vector2.zero;

        var fill = MakeImage(fillArea.transform, "Fill", Cyan, false);
        Stretch(fill.rectTransform);

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(go.transform, false);
        var haRt = handleArea.GetComponent<RectTransform>();
        Stretch(haRt);

        var handle = MakeImage(handleArea.transform, "Handle", Cyan);
        var hRt = handle.rectTransform;
        hRt.sizeDelta = new Vector2(18, 40);

        var slider = go.GetComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = hRt;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        return slider;
    }

    static void AddToBuildSettings(string path)
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        list.RemoveAll(s => s.path == path);
        list.Insert(0, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
