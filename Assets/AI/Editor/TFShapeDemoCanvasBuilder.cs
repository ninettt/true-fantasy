using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class TFShapeDemoCanvasBuilder
{
    [MenuItem("True Fantasy/生成积木 Canvas 到 Hierarchy", false, 22)]
    static void Build()
    {
        var demo = Selection.activeGameObject != null
            ? Selection.activeGameObject.GetComponent<TFShapeDemo>()
            : null;
        if (demo != null) CreateFor(demo);
    }

    public static TFShapeDemoCanvasView CreateFor(TFShapeDemo demo)
    {
        if (demo == null) return null;
        EnsureEventSystem(demo.gameObject.scene);
        TFShapeCardLibraryBuilder.AssignIfEmpty(demo);

        var existing = demo.GetComponentInChildren<TFShapeDemoCanvasView>(true);
        if (existing != null)
        {
            Undo.RegisterFullObjectHierarchyUndo(existing.gameObject, "Update TFShapeDemo Canvas");
            existing.Bind(demo);
            existing.EnsureBoardSize(demo.boardSize, demo.cell);
            existing.EnsureHandSize(demo.HandCount, demo.handStep, demo.handY);
            AssignView(demo, existing);
            Selection.activeGameObject = existing.gameObject;
            EditorGUIUtility.PingObject(existing.gameObject);
            EditorSceneManager.MarkSceneDirty(demo.gameObject.scene);
            return existing;
        }

        var root = new GameObject("TFShapeDemoCanvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(TFShapeDemoCanvasView));
        root.transform.SetParent(demo.transform, false);
        Undo.RegisterCreatedObjectUndo(root, "Create TFShapeDemo Canvas");

        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = .5f;

        var panel = Rect("Panel", root.transform, 0f, 0f, 0f, 0f);
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.pivot = new Vector2(.5f, .5f);
        panel.offsetMin = panel.offsetMax = Vector2.zero;
        ImageOf(panel, new Color(.02f, .03f, .05f, .88f));

        var title = Label("Title", panel, new Vector2(demo.boardX, 62f), new Vector2(700f, 40f),
            "积木摆放", 26, FontStyle.Bold, TextAnchor.MiddleLeft);
        Label("Instructions", panel, new Vector2(demo.boardX, 100f), new Vector2(780f, 24f),
            "点手牌选中 → 点格子放下 → 右键拿走最上面一块　（Tab 关闭）", 15, FontStyle.Normal, TextAnchor.MiddleLeft);

        var board = Rect("Board", panel, demo.boardX, demo.boardY,
            demo.boardSize * demo.cell, demo.boardSize * demo.cell);

        var handRoot = Rect("Hand", panel, demo.handX, demo.handY, 340f,
            demo.HandCount * demo.handStep + 210f);
        Label("HandTitle", handRoot, new Vector2(0f, -34f),
            new Vector2(300f, 26f), "手牌", 15, FontStyle.Normal, TextAnchor.MiddleLeft);

        var statsRoot = Rect("StatsPanel", handRoot, 0f,
            demo.HandCount * demo.handStep + 16f, 340f, 176f);
        ImageOf(statsRoot, new Color(.10f, .13f, .18f, .95f));
        Label("StatsTitle", statsRoot, new Vector2(10f, 4f), new Vector2(300f, 28f),
            "当前属性", 20, FontStyle.Bold, TextAnchor.MiddleLeft);
        var statValues = new Text[4];
        string[] statNames = { "伤害", "攻速", "生命", "移速" };
        TFShapeDemo.Stat[] statTypes =
        {
            TFShapeDemo.Stat.Damage, TFShapeDemo.Stat.AttackSpeed,
            TFShapeDemo.Stat.Health, TFShapeDemo.Stat.Move
        };
        for (int i = 0; i < statValues.Length; i++)
        {
            float y = 36f + i * 30f;
            ImageOf(Rect("Tint_" + i, statsRoot, 8f, y + 5f, 4f, 20f), CardTintForStat(demo, statTypes[i]));
            Label("StatName_" + i, statsRoot, new Vector2(20f, y), new Vector2(120f, 26f),
                statNames[i], 16, FontStyle.Normal, TextAnchor.MiddleLeft);
            statValues[i] = Label("StatValue_" + i, statsRoot, new Vector2(142f, y), new Vector2(180f, 26f),
                "+0", 19, FontStyle.Bold, TextAnchor.MiddleLeft);
        }

        var error = Label("PlacementError", panel,
            new Vector2(demo.boardX, demo.boardY + demo.boardSize * demo.cell + 10f),
            new Vector2(460f, 22f), "", 14, FontStyle.Normal, TextAnchor.MiddleLeft);
        error.color = new Color(1f, .55f, .5f);
        var footer = Label("Footer", panel,
            new Vector2(demo.boardX, demo.boardY + demo.boardSize * demo.cell + 34f),
            new Vector2(600f, 24f), "", 14, FontStyle.Normal, TextAnchor.MiddleLeft);

        var view = root.GetComponent<TFShapeDemoCanvasView>();
        view.canvas = canvas;
        view.panel = panel.gameObject;
        view.board = board;
        view.handRoot = handRoot;
        view.statsRoot = statsRoot;
        view.heading = title;
        view.error = error;
        view.footer = footer;
        view.stats = statValues;
        view.Bind(demo);
        view.EnsureBoardSize(demo.boardSize, demo.cell);
        view.EnsureHandSize(demo.HandCount, demo.handStep, demo.handY);
        AssignView(demo, view);

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        EditorGUIUtility.PingObject(root);
        return view;
    }

    static void AssignView(TFShapeDemo demo, TFShapeDemoCanvasView view)
    {
        Undo.RecordObject(demo, "Assign TFShapeDemo Canvas");
        var serializedDemo = new SerializedObject(demo);
        serializedDemo.FindProperty("canvasView").objectReferenceValue = view;
        serializedDemo.ApplyModifiedProperties();
        EditorUtility.SetDirty(demo);
    }

    static Color CardTintForStat(TFShapeDemo demo, TFShapeDemo.Stat stat)
    {
        if (demo.cardPool != null)
            foreach (var card in demo.cardPool)
                if (card != null && card.stat == stat) return card.tint;
        return Color.white;
    }

    static void EnsureEventSystem(Scene scene)
    {
        var eventSystem = Object.FindFirstObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            var root = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            if (root.scene != scene) SceneManager.MoveGameObjectToScene(root, scene);
            Undo.RegisterCreatedObjectUndo(root, "Create EventSystem for TFShapeDemo");
            return;
        }

        if (eventSystem.GetComponent<InputSystemUIInputModule>() != null) return;
        var legacyModule = eventSystem.GetComponent<StandaloneInputModule>();
        if (legacyModule != null)
        {
            Undo.RecordObject(legacyModule, "Switch EventSystem to Input System");
            legacyModule.enabled = false;
        }
        Undo.AddComponent<InputSystemUIInputModule>(eventSystem.gameObject);
    }

    [MenuItem("True Fantasy/生成积木 Canvas 到 Hierarchy", true)]
    static bool CanBuild() => Selection.activeGameObject != null &&
        Selection.activeGameObject.GetComponent<TFShapeDemo>() != null;

    static RectTransform Rect(string name, Transform parent, float x, float y, float width, float height)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    static Image ImageOf(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static Text Label(string name, Transform parent, Vector2 position, Vector2 size,
        string value, int fontSize, FontStyle style, TextAnchor alignment)
    {
        var rect = Rect(name, parent, position.x, position.y, size.x, size.y);
        var text = rect.gameObject.AddComponent<Text>();
        text.font = BuiltinFont;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = alignment;
        text.color = new Color(.92f, .94f, .98f);
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    static Font BuiltinFont
    {
        get
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font != null ? font : Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
    }
}
