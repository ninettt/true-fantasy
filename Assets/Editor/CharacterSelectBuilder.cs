using UnityEditor;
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
/// 一键生成「角色选择」界面：Assets/Scenes/CharacterSelect.unity
/// 菜单入口：顶部菜单 True Fantasy → 重建角色选择场景
///
/// 只搭界面，不接任何业务逻辑：
///   · 按钮 onClick 全空着，等你来挂
///   · 卡片是 Prefab（Assets/Prefabs/UI/CharacterCard.prefab），改一处全同步
///   · 想加角色：复制一张 Card，改名字/描述/三个标签；想改初始张数：改 CardCount
///
/// 生成的东西：相机 / Canvas(1920x1080, Expand) / EventSystem /
///            背景 / 标题区 / 卡片轮播区 / 指示点 / 底部两个按钮
/// </summary>
public static class CharacterSelectBuilder
{
    const string ScenePath  = "Assets/Scenes/CharacterSelect.unity";
    const string PrefabDir  = "Assets/Prefabs/UI";
    const string PrefabPath = PrefabDir + "/CharacterCard.prefab";
    const string FontDir    = "Assets/Fonts";
    const string FontPref   = FontDir + "/NotoSansSC-VF.ttf";
    const string FontFallback = FontDir + "/simhei.ttf";
    const string FontAssetPath = FontDir + "/NotoSansSC SDF.asset";

    /// <summary>生成几张卡片。想加角色把这个改大，或直接在场景里复制。</summary>
    const int CardCount = 3;

    // ── 和标题场景同一套配色 ──
    static readonly Color BgColor    = new Color(0.02f, 0.027f, 0.047f, 1f);       // #05070C
    static readonly Color PanelColor = new Color(0.031f, 0.047f, 0.075f, 1f);      // #080C13
    static readonly Color CardColor  = new Color(0.043f, 0.066f, 0.098f, 1f);      // #0B1119
    static readonly Color Cyan       = new Color(0.5f, 0.976f, 1f, 1f);            // #7FF9FF
    static readonly Color Dim        = new Color(0.24f, 0.43f, 0.47f, 1f);         // #3E6E78
    static readonly Color TextColor  = new Color(0.85f, 0.94f, 0.96f, 1f);         // #D9F0F5
    static readonly Color Magenta    = new Color(0.909f, 0.475f, 0.976f, 1f);      // #E879F9

    static readonly Vector2 CardSize = new Vector2(400, 560);
    const float CardSpacing = 48f;

    [MenuItem("True Fantasy/重建角色选择场景", false, 2)]
    public static void Build()
    {
        if (!EditorUtility.DisplayDialog("重建角色选择场景",
                "会覆盖:\n" + ScenePath + "\n" + PrefabPath + "\n\nContinue?", "建", "算了"))
            return;

        if (!AssetDatabase.IsValidFolder(FontDir))
        {
            Debug.LogError("[角色选择] 找不到 " + FontDir + "，先把字体放进工程");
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
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.referencePixelsPerUnit = 100;
        var root = canvasGo.transform;

        // ── EventSystem ──
        var esGo = new GameObject("EventSystem", typeof(EventSystem));
        esGo.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

        // ── 背景 ──
        var bg = MakeImage(root, "Background", BgColor);
        Stretch(bg.rectTransform);
        bg.raycastTarget = false;

        BuildHeader(root, fontAsset);
        BuildCarousel(root, fontAsset);
        BuildDots(root);
        BuildFooter(root, fontAsset);

        // ── 保存 ──
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings(ScenePath);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[角色选择] 场景已生成：" + ScenePath + "（卡片 Prefab：" + PrefabPath + "）");
    }

    // ───────────────────────── 标题区 ─────────────────────────

    static void BuildHeader(Transform root, TMP_FontAsset font)
    {
        var title = MakeText(root, "Title", "选择进程", font, 76, Cyan,
                             new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(1200, 100));
        title.fontStyle = FontStyles.Bold;
        title.characterSpacing = 18f;

        var sub = MakeText(root, "Subtitle", "S E L E C T   P R O C E S S", font, 20, Dim,
                           new Vector2(0.5f, 1f), new Vector2(0, -172), new Vector2(1200, 36));
        sub.characterSpacing = 6f;

        var rule = MakeImage(root, "Rule", new Color(Dim.r, Dim.g, Dim.b, 0.45f));
        var rt = rule.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0, -206);
        rt.sizeDelta = new Vector2(1280, 1);

        // 提示语：他想放就改
        var hint = MakeText(root, "Hint", "选一个进程，把自己编译进去。", font, 20, new Color(Dim.r, Dim.g, Dim.b, 0.85f),
                            new Vector2(0.5f, 1f), new Vector2(0, -238), new Vector2(1200, 32));
        hint.alignment = TextAlignmentOptions.Center;
    }

    // ───────────────────────── 卡片区 ─────────────────────────

    static void BuildCarousel(Transform root, TMP_FontAsset font)
    {
        var cardPrefab = BuildCardPrefab(font);

        // 承载所有卡片的容器（HorizontalLayoutGroup 自动排列，不用手动算坐标）
        var holder = new GameObject("Cards", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        holder.transform.SetParent(root, false);
        var hrt = holder.GetComponent<RectTransform>();
        hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 0.5f);
        hrt.pivot = new Vector2(0.5f, 0.5f);
        hrt.anchoredPosition = new Vector2(0, -10);   // 视觉重心略偏下
        hrt.sizeDelta = new Vector2(CardSize.x * CardCount + CardSpacing * (CardCount - 1), CardSize.y);

        var layout = holder.GetComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = CardSpacing;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        for (int i = 0; i < CardCount; i++)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, holder.transform);
            go.name = "Card_0" + (i + 1);
            FillCard(go.transform, i, font);
        }

        // 左右切换箭头（只是按钮，翻页逻辑你来接）
        var left = MakeArrow(root, "Arrow_Left", "‹", new Vector2(-1, 0),
                             new Vector2(1f, 0.5f), new Vector2(86, -10), font);
        var right = MakeArrow(root, "Arrow_Right", "›", new Vector2(1, 0),
                              new Vector2(0f, 0.5f), new Vector2(-86, -10), font);
        left.gameObject.name = "Arrow_Left";
        right.gameObject.name = "Arrow_Right";
    }

    /// <summary>造一张空白卡片并存成 Prefab。</summary>
    static GameObject BuildCardPrefab(TMP_FontAsset font)
    {
        var card = new GameObject("CharacterCard", typeof(RectTransform));
        var crt = card.GetComponent<RectTransform>();
        crt.sizeDelta = CardSize;

        // 外框（描边）：默认选中态用 Cyan，未选中改这个的颜色
        var frame = MakeImage(card.transform, "Frame", new Color(Dim.r, Dim.g, Dim.b, 0.75f));
        Stretch(frame.rectTransform);
        frame.raycastTarget = true;      // 点卡片要有响应

        // 内底
        var inner = MakeImage(card.transform, "Inner", CardColor);
        Stretch(inner.rectTransform, 2f);

        // 选中态覆盖层（默认关掉，第一张由 FillCard 打开）
        var sel = MakeImage(card.transform, "Selected", new Color(Cyan.r, Cyan.g, Cyan.b, 0.10f));
        Stretch(sel.rectTransform);
        sel.raycastTarget = false;
        sel.gameObject.SetActive(false);

        // 立绘位（占位方块，换成你的 Sprite 即可）
        var portrait = MakeImage(card.transform, "Portrait", new Color(0.07f, 0.10f, 0.14f, 1f));
        var prt = portrait.rectTransform;
        prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 1f);
        prt.pivot = new Vector2(0.5f, 1f);
        prt.anchoredPosition = new Vector2(0, -32);
        prt.sizeDelta = new Vector2(CardSize.x - 64, 296);
        portrait.raycastTarget = false;

        var pLabel = MakeText(portrait.transform, "Placeholder", "立绘", font, 22, new Color(Dim.r, Dim.g, Dim.b, 0.7f),
                              new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200, 40));
        pLabel.gameObject.name = "Placeholder";

        // 名字
        var name = MakeText(card.transform, "Name", "进程 01", font, 34, TextColor,
                            new Vector2(0.5f, 1f), new Vector2(0, -360), new Vector2(CardSize.x - 72, 48));
        name.fontStyle = FontStyles.Bold;
        name.alignment = TextAlignmentOptions.Left;

        // 一句话
        var desc = MakeText(card.transform, "Desc", "一句话说明这个进程怎么打。", font, 19,
                            new Color(Dim.r, Dim.g, Dim.b, 1f),
                            new Vector2(0.5f, 1f), new Vector2(0, -412), new Vector2(CardSize.x - 72, 64));
        desc.alignment = TextAlignmentOptions.TopLeft;

        // 三个标签
        var tagRow = new GameObject("Tags", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        tagRow.transform.SetParent(card.transform, false);
        var trt = tagRow.GetComponent<RectTransform>();
        trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.anchoredPosition = new Vector2(0, -486);
        trt.sizeDelta = new Vector2(CardSize.x - 72, 32);

        var tl = tagRow.GetComponent<HorizontalLayoutGroup>();
        tl.childAlignment = TextAnchor.MiddleLeft;
        tl.spacing = 8f;
        tl.childControlWidth = true;
        tl.childControlHeight = false;
        tl.childForceExpandWidth = true;
        tl.childForceExpandHeight = false;

        for (int i = 0; i < 3; i++)
            MakePill(tagRow.transform, "Tag_" + (i + 1), "标签", font);

        EnsureFolder(PrefabDir);
        var saved = PrefabUtility.SaveAsPrefabAsset(card, PrefabPath);
        Object.DestroyImmediate(card);
        return saved;
    }

    /// <summary>把一张卡片实例填上内容。加角色就在这儿加分支，或直接在场景里手改。</summary>
    static void FillCard(Transform card, int index, TMP_FontAsset font)
    {
        string[] names = { "进程 01 · 游隼", "进程 02 · 灰烬", "进程 03 · 静默" };
        string[] descs =
        {
            "跑得最快，血最薄。靠走位活下来。",
            "伤害最高，出手慢。一次打不死就是你先死。",
            "攻速低但每发都穿透。适合站桩清场。"
        };
        string[][] tags =
        {
            new[] { "速度 ★★★", "血量 ★", "难度 ★★★" },
            new[] { "速度 ★", "伤害 ★★★", "难度 ★★" },
            new[] { "射程 ★★★", "穿透 ★★", "难度 ★" }
        };

        int i = index % names.Length;

        var n = card.Find("Name")?.GetComponent<TextMeshProUGUI>();
        if (n != null) n.text = names[i];

        var d = card.Find("Desc")?.GetComponent<TextMeshProUGUI>();
        if (d != null) d.text = descs[i];

        var tagRoot = card.Find("Tags");
        if (tagRoot != null)
        {
            for (int k = 0; k < tagRoot.childCount && k < tags[i].Length; k++)
            {
                var t = tagRoot.GetChild(k).Find("Label")?.GetComponent<TextMeshProUGUI>();
                if (t != null) t.text = tags[i][k];
            }
        }

        // 第一张默认选中
        var sel = card.Find("Selected");
        if (sel != null) sel.gameObject.SetActive(index == 0);

        var frame = card.Find("Frame")?.GetComponent<Image>();
        if (frame != null)
            frame.color = index == 0
                ? new Color(Cyan.r, Cyan.g, Cyan.b, 0.9f)
                : new Color(Dim.r, Dim.g, Dim.b, 0.55f);
    }

    // ───────────────────────── 指示点 / 底部 ─────────────────────────

    static void BuildDots(Transform root)
    {
        var row = new GameObject("Dots", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        row.transform.SetParent(root, false);
        var rt = row.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0, 214);
        rt.sizeDelta = new Vector2(240, 12);

        var l = row.GetComponent<HorizontalLayoutGroup>();
        l.childAlignment = TextAnchor.MiddleCenter;
        l.spacing = 12f;
        l.childControlWidth = false;
        l.childControlHeight = false;
        l.childForceExpandWidth = false;
        l.childForceExpandHeight = false;

        for (int i = 0; i < CardCount; i++)
        {
            var dot = MakeImage(row.transform, "Dot_" + (i + 1),
                                i == 0 ? Cyan : new Color(Dim.r, Dim.g, Dim.b, 0.5f), false);
            dot.rectTransform.sizeDelta = i == 0 ? new Vector2(28, 4) : new Vector2(14, 4);
        }
    }

    static void BuildFooter(Transform root, TMP_FontAsset font)
    {
        var back = MakeWideButton(root, "Btn_Back", "返  回", font, new Vector2(-150, 104), new Vector2(260, 74),
                                  BtnFill(), Dim);
        var go = MakeWideButton(root, "Btn_Confirm", "启  动", font, new Vector2(160, 104), new Vector2(360, 74),
                                new Color(0.06f, 0.16f, 0.19f, 0.95f), Cyan);
        go.GetComponentInChildren<TextMeshProUGUI>().fontStyle = FontStyles.Bold;
    }

    static Color BtnFill() => new Color(0.045f, 0.08f, 0.1f, 0.9f);

    // ───────────────────────── 工具 ─────────────────────────

    static TMP_FontAsset EnsureFontAsset()
    {
        var exist = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (exist != null) return exist;

        string path = AssetDatabase.LoadAssetAtPath<Font>(FontPref) != null ? FontPref : FontFallback;
        var font = AssetDatabase.LoadAssetAtPath<Font>(path);
        if (font == null)
        {
            Debug.LogError("[角色选择] 字体文件都找不到：" + FontPref + " / " + FontFallback);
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

    static void Stretch(RectTransform rt, float inset = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    static TextMeshProUGUI MakeText(Transform parent, string name, string text, TMP_FontAsset font,
                                    float size, Color color, Vector2 anchor, Vector2 pos, Vector2 box)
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
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;
        return t;
    }

    static void MakePill(Transform parent, string name, string label, TMP_FontAsset font)
    {
        var pill = MakeImage(parent, name, new Color(0.09f, 0.14f, 0.18f, 0.95f), false);
        var le = pill.gameObject.AddComponent<LayoutElement>();
        le.minWidth = 90;
        le.preferredHeight = 30;

        var t = MakeText(pill.transform, "Label", label, font, 15, Dim,
                         new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(86, 26));
        t.alignment = TextAlignmentOptions.Center;
    }

    static Button MakeArrow(Transform parent, string name, string glyph, Vector2 dir,
                            Vector2 anchor, Vector2 pos, TMP_FontAsset font)
    {
        var img = MakeImage(parent, name, new Color(0.06f, 0.1f, 0.13f, 0.85f));
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(64, 96);

        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;

        var t = MakeText(img.transform, "Glyph", glyph, font, 46, Cyan,
                         new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 96));
        t.alignment = TextAlignmentOptions.Center;
        return btn;
    }

    static Button MakeWideButton(Transform parent, string name, string label, TMP_FontAsset font,
                                 Vector2 pos, Vector2 size, Color fill, Color textColor)
    {
        var img = MakeImage(parent, name, fill);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;

        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.7f, 1f, 1f, 1f);
        colors.pressedColor = new Color(0.5f, 0.85f, 0.9f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.fadeDuration = 0.08f;
        btn.colors = colors;

        var t = MakeText(img.transform, "Label", label, font, 30, textColor,
                         new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(16, 8));
        t.characterSpacing = 6f;
        return btn;
    }

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        var parent = folder.Substring(0, folder.LastIndexOf('/'));
        var leaf = folder.Substring(folder.LastIndexOf('/') + 1);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }

    static void AddToBuildSettings(string path)
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        list.RemoveAll(s => s.path == path);
        list.Insert(0, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
