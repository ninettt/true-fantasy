// 编辑器：一键生成「构筑板 Canvas」场景。
//
// 菜单：True Fantasy / 建构筑板(Canvas)
//
// 生成的东西全部是场景里真实存在的对象：
//   Canvas
//   ├ Background
//   ├ Title / Hint
//   ├ BoardRoot          （左上原点，6×6 = 36 个 Cell）
//   │   └ Cell_0..35
//   ├ HandRoot
//   │   └ Card_0..5      （TFBlockCard）
//   └ StatsRoot
//       ├ Stat_0..4
//       └ Legend
//
// 打开场景就能在 Hierarchy 里选中、改色、改尺寸，不用改代码。

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using System.IO;

public static class TFBuildCanvasBuilder
{
    const string ScenePath = "Assets/AI/Scenes/BuildCanvas.unity";
    const string FontPath = "Assets/Fonts/NotoSansSC SDF.asset";

    const float Cell = 88f;
    const int N = 6;
    const float BoardX = 120f;
    const float BoardY = 170f;

    static readonly Color Bg = new Color(0.02f, 0.03f, 0.05f);
    static readonly Color Panel = new Color(0.07f, 0.10f, 0.15f);
    static readonly Color CellEmpty = new Color(0.13f, 0.17f, 0.23f, 0.9f);
    static readonly Color Cyan = new Color(0.55f, 0.92f, 1f);
    static readonly Color Dim = new Color(0.6f, 0.75f, 0.85f);

    [MenuItem("True Fantasy/建构筑板(Canvas)", false, 23)]
    public static void Build()
    {
        if (!EditorUtility.DisplayDialog("建场景",
                "会生成「" + ScenePath + "」，覆盖同名文件。继续？", "建", "取消"))
            return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        // ---- 相机 ----
        var camGo = new GameObject("Main Camera", typeof(Camera));
        camGo.tag = "MainCamera";
        var cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Bg;
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        camGo.transform.position = new Vector3(0, 0, -10);

        // ---- EventSystem ----
        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        // ---- Canvas ----
        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        var canvasRt = canvasGo.transform as RectTransform;

        // ---- 背景 ----
        var bg = MakePanel(canvasRt, "Background", Color.black, Bg);
        StretchFull(bg);

        // ---- 标题 ----
        var title = MakeText(canvasRt, "Title", "构 筑 板", 42, Cyan, font, TextAlignmentOptions.Left);
        Place(title, BoardX, -72, 700, 56);

        var hint = MakeText(canvasRt, "Hint",
            "拖手牌放上板；按住板上的积木可以再拖走；右键拿回手上", 17, Dim, font, TextAlignmentOptions.Left);
        Place(hint, BoardX, -132, 900, 28);

        // ---- BoardRoot ----
        var boardGo = new GameObject("BoardRoot", typeof(RectTransform));
        var boardRt = boardGo.transform as RectTransform;
        boardRt.SetParent(canvasRt, false);
        boardRt.anchorMin = new Vector2(0, 1);
        boardRt.anchorMax = new Vector2(0, 1);
        boardRt.pivot = new Vector2(0, 1);
        boardRt.anchoredPosition = new Vector2(BoardX, -BoardY);
        boardRt.sizeDelta = new Vector2(N * Cell, N * Cell);

        // 板底
        var plate = MakePanel(boardRt, "Plate", new Color(0.06f, 0.09f, 0.14f, 0.95f), Color.white);
        var plateRt = plate.transform as RectTransform;
        plateRt.anchorMin = new Vector2(0, 1);
        plateRt.anchorMax = new Vector2(0, 1);
        plateRt.pivot = new Vector2(0, 1);
        plateRt.anchoredPosition = new Vector2(-6, 6);
        plateRt.sizeDelta = new Vector2(N * Cell + 12, N * Cell + 12);

        var cells = new Image[N * N];
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                var c = MakePanel(boardRt, "Cell_" + (y * N + x), CellEmpty, Color.white);
                var crt = c.transform as RectTransform;
                crt.anchorMin = new Vector2(0, 1);
                crt.anchorMax = new Vector2(0, 1);
                crt.pivot = new Vector2(0, 1);
                crt.anchoredPosition = new Vector2(x * Cell + 1, -(y * Cell + 1));
                crt.sizeDelta = new Vector2(Cell - 2, Cell - 2);

                cells[y * N + x] = c;
            }
        }

        // ---- HandRoot ----
        var handGo = new GameObject("HandRoot", typeof(RectTransform));
        var handRt = handGo.transform as RectTransform;
        handRt.SetParent(canvasRt, false);
        handRt.anchorMin = new Vector2(0, 1);
        handRt.anchorMax = new Vector2(0, 1);
        handRt.pivot = new Vector2(0, 1);
        handRt.anchoredPosition = new Vector2(BoardX + N * Cell + 56, -BoardY);
        handRt.sizeDelta = new Vector2(280, 6 * 74);

        var handTitle = MakeText(handRt, "HandTitle", "手上的积木", 22, Cyan, font, TextAlignmentOptions.Left);
        Place(handTitle, 0, 0, 280, 30);

        var cards = new TFBlockCard[6];
        for (int i = 0; i < 6; i++)
        {
            var card = MakeCard(handRt, "Card_" + i, font, i);
            cards[i] = card;
        }

        // ---- StatsRoot ----
        var statsGo = new GameObject("StatsRoot", typeof(RectTransform));
        var statsRt = statsGo.transform as RectTransform;
        statsRt.SetParent(canvasRt, false);
        statsRt.anchorMin = new Vector2(0, 1);
        statsRt.anchorMax = new Vector2(0, 1);
        statsRt.pivot = new Vector2(0, 1);
        statsRt.anchoredPosition = new Vector2(BoardX + N * Cell + 56, -(BoardY + 6 * 74 + 24));
        statsRt.sizeDelta = new Vector2(300, 260);

        var statsTitle = MakeText(statsRt, "StatsTitle", "当前属性", 22, Cyan, font, TextAlignmentOptions.Left);
        Place(statsTitle, 0, 0, 300, 30);

        var statTexts = new TMP_Text[5];
        string[] labels = { "已用格子　0 / 36", "伤害　+0%", "攻速　+0%", "生命　+0 点", "移速　+0%" };
        for (int i = 0; i < 5; i++)
        {
            var t = MakeText(statsRt, "Stat_" + i, labels[i], 17, new Color(0.8f, 0.88f, 0.95f), font,
                TextAlignmentOptions.Left);
            Place(t, 0, -(34 + i * 26), 300, 24);
            statTexts[i] = t;
        }

        var legend = MakeText(statsRt, "Legend",
            "拖手牌 → 放上板\n拖板上的块 → 改位置\n右键 → 拿回手上", 15,
            new Color(0.5f, 0.62f, 0.72f), font, TextAlignmentOptions.TopLeft);
        Place(legend, 0, -172, 300, 60);

        // ---- 积木对象预制体 ----
        var blockPrefab = BuildBlockPrefab();

        // ---- 主控 ----
        var board = canvasGo.AddComponent<TFBuildBoardUI>();
        board.boardRoot = boardRt;
        board.dragLayer = canvasRt;
        board.blockViewPrefab = blockPrefab;
        board.cells = cells;
        board.cards = cards;
        board.statTexts = statTexts;
        board.hintText = hint;
        board.cellSize = Cell;

        // ---- 保存 ----
        Directory.CreateDirectory("Assets/AI/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.Refresh();
        AddToBuildSettings(ScenePath);

        EditorUtility.DisplayDialog("完成",
            "场景已生成：\n" + ScenePath +
            "\n\nCanvas 下所有对象都可以直接在 Hierarchy 里选中调整。", "好");

        EditorSceneManager.OpenScene(ScenePath);
    }

    // ------------------------------------------------------------------
    /// <summary>把「一块积木长什么样」做成预制体，场景里放上去的都是它的实例。</summary>
    static GameObject BuildBlockPrefab()
    {
        const string dir = "Assets/AI/Prefabs";
        const string path = dir + "/BlockView.prefab";

        Directory.CreateDirectory(dir);

        var go = new GameObject("BlockView", typeof(RectTransform), typeof(Image));
        var img = go.GetComponent<Image>();
        img.color = Color.white;
        img.raycastTarget = true;

        var rt = go.transform as RectTransform;
        rt.sizeDelta = new Vector2(Cell, Cell);

        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);

        AssetDatabase.Refresh();
        return prefab;
    }

    static Image MakePanel(Transform parent, string name, Color color, Color baseColor)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static TMP_Text MakeText(Transform parent, string name, string content, float size, Color color,
        TMP_FontAsset font, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);

        var t = go.GetComponent<TextMeshProUGUI>();
        t.text = content;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        if (font != null) t.font = font;

        return t;
    }

    static void Place(Component c, float x, float y, float w, float h)
    {
        var rt = c.transform as RectTransform;
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }

    static void StretchFull(Component c)
    {
        var rt = c.transform as RectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static TFBlockCard MakeCard(Transform parent, string name, TMP_FontAsset font, int index)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(TFBlockCard));
        go.transform.SetParent(parent, false);

        var rt = go.transform as RectTransform;
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(0, -(38 + index * 74));
        rt.sizeDelta = new Vector2(276, 66);

        var bg = go.GetComponent<Image>();
        bg.color = Panel;

        // 左侧色条
        var stripeGo = new GameObject("Stripe", typeof(RectTransform), typeof(Image));
        stripeGo.transform.SetParent(go.transform, false);
        var stripeRt = stripeGo.transform as RectTransform;
        stripeRt.anchorMin = new Vector2(0, 0);
        stripeRt.anchorMax = new Vector2(0, 1);
        stripeRt.pivot = new Vector2(0, 0.5f);
        stripeRt.anchoredPosition = Vector2.zero;
        stripeRt.sizeDelta = new Vector2(5, 0);
        var stripe = stripeGo.GetComponent<Image>();
        stripe.raycastTarget = false;

        var title = MakeText(go.transform, "Title", "积木", 20, Color.white, font, TextAlignmentOptions.Left);
        Place(title, 14, -8, 240, 26);

        var value = MakeText(go.transform, "Value", "+0%　1 格", 15, new Color(0.75f, 0.85f, 0.92f), font,
            TextAlignmentOptions.Left);
        Place(value, 14, -36, 240, 24);

        var card = go.GetComponent<TFBlockCard>();
        card.background = bg;
        card.stripe = stripe;
        card.titleText = title;
        card.valueText = value;

        return card;
    }

    static void AddToBuildSettings(string path)
    {
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(
            EditorBuildSettings.scenes);

        if (list.Exists(s => s.path == path)) return;

        list.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
