using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 回合结束的三选一面板。全代码搭出来，不依赖预制体，避免场景里多一堆手工拖拽。
/// </summary>
public class AIUpgradePanelUI : MonoBehaviour
{
    public TMP_FontAsset fontAsset;

    Canvas canvas;
    TextMeshProUGUI titleText;
    TextMeshProUGUI subText;
    Transform cardRoot;
    readonly List<GameObject> cards = new List<GameObject>();

    Action<AIUpgradeDef> onPick;

    const float CardW = 400f;
    const float CardH = 460f;
    const float Gap = 44f;

    // ---------- 构建 ----------

    public static AIUpgradePanelUI Create(Transform parent, TMP_FontAsset font, Action<AIUpgradeDef> onPick)
    {
        var go = new GameObject("AI_UpgradePanel");
        go.transform.SetParent(parent, false);

        var ui = go.AddComponent<AIUpgradePanelUI>();
        ui.fontAsset = font;
        ui.onPick = onPick;
        ui.Build();
        ui.Hide();
        return ui;
    }

    void Build()
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        // 全屏暗底，同时挡住背后的点击
        var dim = NewImage("Dim", transform, new Color(0.02f, 0.03f, 0.05f, 0.86f));
        Stretch(dim.rectTransform);

        // 标题
        titleText = NewText("Title", transform, "", 64, TextAlignmentOptions.Center);
        Anchor(titleText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(900, 90), new Vector2(0, 330));

        subText = NewText("Sub", transform, "", 24, TextAlignmentOptions.Center);
        subText.color = new Color(0.55f, 0.78f, 0.86f);
        Anchor(subText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1200, 60), new Vector2(0, 258));

        // 卡片容器
        var root = new GameObject("Cards", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        cardRoot = root.transform;
        var rt = (RectTransform)cardRoot;
        Anchor(rt, new Vector2(0.5f, 0.5f), new Vector2(CardW * 3 + Gap * 2, CardH), new Vector2(0, -40));

        var layout = root.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = Gap;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
    }

    // ---------- 显示 ----------

    public void Show(int round, List<AIUpgradeDef> options, Func<AIUpgradeDef, int> stacksOf)
    {
        gameObject.SetActive(true);

        titleText.text = $"第 {round} 回合结束";
        subText.text = "选一个装进去";

        foreach (var c in cards) Destroy(c);
        cards.Clear();

        foreach (var def in options)
        {
            cards.Add(BuildCard(def, stacksOf(def)));
        }
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    GameObject BuildCard(AIUpgradeDef def, int stacks)
    {
        var go = new GameObject("Card_" + def.kind, typeof(RectTransform));
        go.transform.SetParent(cardRoot, false);

        var rt = (RectTransform)go.transform;
        rt.sizeDelta = new Vector2(CardW, CardH);

        var bg = go.AddComponent<Image>();
        bg.color = new Color(0.045f, 0.07f, 0.10f, 1f);

        var le = go.AddComponent<LayoutElement>();
        le.preferredWidth = CardW;
        le.preferredHeight = CardH;

        // 顶部色条
        var stripe = NewImage("Stripe", go.transform, def.color);
        var srt = stripe.rectTransform;
        srt.anchorMin = new Vector2(0, 1);
        srt.anchorMax = new Vector2(1, 1);
        srt.pivot = new Vector2(0.5f, 1f);
        srt.sizeDelta = new Vector2(0, 6);
        srt.anchoredPosition = Vector2.zero;

        // 标签
        var tag = NewText("Tag", go.transform, def.tag, 20, TextAlignmentOptions.Left);
        tag.color = def.color;
        Anchor(tag.rectTransform, new Vector2(0, 1), new Vector2(CardW - 60, 30), new Vector2(30, -28), new Vector2(0, 1));

        // 名字
        var name = NewText("Name", go.transform, def.title, 40, TextAlignmentOptions.TopLeft);
        name.fontStyle = FontStyles.Bold;
        Anchor(name.rectTransform, new Vector2(0, 1), new Vector2(CardW - 60, 110), new Vector2(30, -66), new Vector2(0, 1));

        // 描述
        var desc = NewText("Desc", go.transform, def.desc, 24, TextAlignmentOptions.TopLeft);
        desc.color = new Color(0.78f, 0.86f, 0.90f);
        Anchor(desc.rectTransform, new Vector2(0, 1), new Vector2(CardW - 60, 120), new Vector2(30, -196), new Vector2(0, 1));

        // 层数
        string stackLine = def.maxStack > 1 ? $"已装 {stacks} / {def.maxStack}" : (stacks > 0 ? "已解锁" : "未解锁");
        var stack = NewText("Stack", go.transform, stackLine, 20, TextAlignmentOptions.BottomLeft);
        stack.color = new Color(0.45f, 0.60f, 0.66f);
        Anchor(stack.rectTransform, new Vector2(0, 0), new Vector2(CardW - 60, 30), new Vector2(30, 30), new Vector2(0, 0));

        // 点击
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = bg;
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        btn.colors = colors;
        btn.onClick.AddListener(() => Pick(def));

        return go;
    }

    void Pick(AIUpgradeDef def)
    {
        var cb = onPick;
        Hide();
        cb?.Invoke(def);
    }

    // ---------- 小工具 ----------

    Image NewImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    TextMeshProUGUI NewText(string name, Transform parent, string content, float size, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        var t = go.AddComponent<TextMeshProUGUI>();
        if (fontAsset != null) t.font = fontAsset;
        t.text = content;
        t.fontSize = size;
        t.alignment = align;
        t.color = new Color(0.85f, 0.94f, 0.97f);
        t.raycastTarget = false;
        t.richText = false;
        return t;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    /// <summary>按锚点摆放一个 RectTransform。</summary>
    static void Anchor(RectTransform rt, Vector2 anchor, Vector2 size, Vector2 pos, Vector2? pivot = null)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
    }
}
