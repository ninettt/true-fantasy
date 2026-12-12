using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class TFShapeDemoCanvasView : MonoBehaviour
{
    [Serializable] public class CellUI
    {
        public int x, y;
        public RectTransform rect;
        public Image image;
        public Text stack;
        public Button button;
    }

    [Serializable] public class HandUI
    {
        public RectTransform rect;
        public RectTransform glyphRoot;
        public Image background, accent;
        public Text title, value, description;
        public Image[] glyph;
        public Button button;
    }

    public Canvas canvas;
    public GameObject panel;
    public RectTransform board, handRoot, statsRoot, refreshButton, toggleButton;
    public Button refreshButtonComponent, toggleButtonComponent;
    public Text refreshButtonText, toggleButtonText, heading, error, footer;
    public CellUI[] cells;
    public HandUI[] hand;
    public Text[] stats;

    TFShapeDemo demo;
    readonly Dictionary<Button, UnityAction> wiredButtons = new Dictionary<Button, UnityAction>();

    public void Bind(TFShapeDemo demo)
    {
        this.demo = demo;
        CacheHierarchy();
        EnsureRefreshButton();
        EnsureToggleButton();
        WireMainButtons();
    }

    void CacheHierarchy()
    {
        if (canvas == null) canvas = GetComponent<Canvas>();
        if (panel == null) panel = transform.Find("Panel")?.gameObject;
        if (board == null) board = transform.Find("Panel/Board") as RectTransform;
        if (handRoot == null) handRoot = transform.Find("Panel/Hand") as RectTransform;
        if (statsRoot == null) statsRoot = transform.Find("Panel/Hand/StatsPanel") as RectTransform;
        if (heading == null) heading = FindText("Panel/Title");
        if (error == null) error = FindText("Panel/PlacementError");
        if (footer == null) footer = FindText("Panel/Footer");
        if (stats == null || stats.Length != 4)
        {
            stats = new Text[4];
            for (int i = 0; i < stats.Length; i++) stats[i] = FindText("Panel/Hand/StatsPanel/StatValue_" + i);
        }
        if (refreshButton == null) refreshButton = transform.Find("Panel/Hand/RefreshButton") as RectTransform;
        if (refreshButtonText == null && refreshButton != null) refreshButtonText = refreshButton.Find("Label")?.GetComponent<Text>();
        if (refreshButtonComponent == null && refreshButton != null) refreshButtonComponent = refreshButton.GetComponent<Button>();
        if (toggleButton == null) toggleButton = transform.Find("ToggleButton") as RectTransform;
        if (toggleButtonText == null && toggleButton != null) toggleButtonText = toggleButton.Find("Label")?.GetComponent<Text>();
        if (toggleButtonComponent == null && toggleButton != null) toggleButtonComponent = toggleButton.GetComponent<Button>();
    }

    Text FindText(string path) => transform.Find(path)?.GetComponent<Text>();

    public void SetVisible(bool visible)
    {
        if (panel != null) panel.SetActive(visible);
        if (toggleButtonText != null) toggleButtonText.text = visible ? "隐藏积木" : "打开积木";
    }

    public bool TryBoardCell(Vector2 screenPoint, out int x, out int y)
    {
        if (cells != null)
        {
            foreach (var cell in cells)
            {
                if (Contains(cell.rect, screenPoint)) { x = cell.x; y = cell.y; return true; }
            }
        }
        x = y = -1;
        return false;
    }

    bool Contains(RectTransform rect, Vector2 screenPoint)
    {
        if (rect == null) return false;
        Camera eventCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        return RectTransformUtility.RectangleContainsScreenPoint(rect, screenPoint, eventCamera);
    }

    public void EnsureBoardSize(int size, float cellSize)
    {
        CacheHierarchy();
        if (board == null) return;
        if (cells == null || cells.Length != size * size)
        {
            if (cells != null) foreach (var cell in cells) if (cell.rect != null) DestroyObject(cell.rect.gameObject);

            cells = new CellUI[size * size];
            board.sizeDelta = Vector2.one * (size * cellSize);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    cells[y * size + x] = CreateCell(x, y, cellSize);
        }

        foreach (var cell in cells) EnsureButton(cell.rect, ref cell.button);
        WireBoardButtons();
    }

    public void EnsureHandSize(int size, float handStep, float topY = 150f)
    {
        CacheHierarchy();
        if (handRoot == null) return;
        size = Mathf.Clamp(size, 1, 5);
        float slotStep = Mathf.Min(handStep, Mathf.Max(70f, (720f - topY - 192f) / size));

        if (hand == null || hand.Length != size)
        {
            if (hand != null) foreach (var slot in hand) if (slot.rect != null) DestroyObject(slot.rect.gameObject);
            hand = new HandUI[size];
            for (int i = 0; i < size; i++) hand[i] = CreateHandSlot(i, slotStep);
        }
        else
        {
            for (int i = 0; i < hand.Length; i++)
            {
                CacheGlyphs(ref hand[i]);
                EnsureDescription(ref hand[i]);
                EnsureButton(hand[i].rect, ref hand[i].button);
                if (hand[i].rect != null) hand[i].rect.anchoredPosition = new Vector2(0f, -i * slotStep);
            }
        }

        if (statsRoot != null)
        {
            statsRoot.anchoredPosition = new Vector2(0f, -(size * slotStep + 16f));
            statsRoot.sizeDelta = new Vector2(340f, 176f);
        }
        handRoot.sizeDelta = new Vector2(340f, size * slotStep + 210f);
        EnsureRefreshButton();
        WireHandButtons();
    }

    HandUI CreateHandSlot(int index, float handStep)
    {
        var card = MakeRect("Slot_" + index, handRoot, new Vector2(0f, index * handStep), new Vector2(240f, 70f));
        var background = AddImage(card, new Color(.14f, .19f, .26f, 1f));
        var accent = AddImage(MakeRect("Accent", card, Vector2.zero, new Vector2(4f, 70f)), Color.white);
        var title = AddText(MakeRect("ShapeName", card, new Vector2(14f, 6f), new Vector2(158f, 24f)), "", 15, FontStyle.Normal, TextAnchor.MiddleLeft);
        var value = AddText(MakeRect("ShapeValue", card, new Vector2(14f, 29f), new Vector2(165f, 22f)), "", 13, FontStyle.Normal, TextAnchor.MiddleLeft);
        var description = AddText(MakeRect("Description", card, new Vector2(14f, 50f), new Vector2(158f, 16f)), "", 11, FontStyle.Normal, TextAnchor.MiddleLeft);
        var glyphRoot = MakeRect("Glyph", card, new Vector2(178f, 12f), new Vector2(52f, 48f));
        var slot = new HandUI { rect = card, glyphRoot = glyphRoot, background = background, accent = accent, title = title, value = value, description = description };
        EnsureGlyphs(ref slot, 4);
        EnsureButton(slot.rect, ref slot.button);
        return slot;
    }

    void EnsureRefreshButton()
    {
        if (handRoot == null) return;
        if (refreshButton == null) refreshButton = handRoot.Find("RefreshButton") as RectTransform;
        if (refreshButton == null)
        {
            refreshButton = MakeRect("RefreshButton", handRoot, new Vector2(178f, -34f), new Vector2(112f, 28f));
            AddImage(refreshButton, new Color(.18f, .31f, .42f, 1f));
            refreshButtonText = AddText(MakeRect("Label", refreshButton, Vector2.zero, refreshButton.sizeDelta), "随机刷新", 13, FontStyle.Bold, TextAnchor.MiddleCenter);
        }
        else if (refreshButtonText == null)
        {
            refreshButtonText = refreshButton.Find("Label")?.GetComponent<Text>();
        }
        EnsureButton(refreshButton, ref refreshButtonComponent);
    }

    void EnsureToggleButton()
    {
        if (toggleButton == null) toggleButton = transform.Find("ToggleButton") as RectTransform;
        if (toggleButton == null)
        {
            toggleButton = MakeRect("ToggleButton", transform, Vector2.zero, new Vector2(132f, 38f));
            toggleButton.anchorMin = toggleButton.anchorMax = Vector2.one;
            toggleButton.pivot = Vector2.one;
            toggleButton.anchoredPosition = new Vector2(-16f, -16f);
            var image = AddImage(toggleButton, new Color(.18f, .31f, .42f, 1f));
            image.raycastTarget = true;
            toggleButtonText = AddText(MakeRect("Label", toggleButton, Vector2.zero, toggleButton.sizeDelta), "打开积木", 14, FontStyle.Bold, TextAnchor.MiddleCenter);
        }
        else if (toggleButtonText == null)
        {
            toggleButtonText = toggleButton.Find("Label")?.GetComponent<Text>();
        }
        EnsureButton(toggleButton, ref toggleButtonComponent);
    }

    void WireMainButtons()
    {
        if (demo == null) return;
        if (refreshButtonComponent != null && refreshButtonComponent.onClick.GetPersistentEventCount() == 0)
            Wire(refreshButtonComponent, demo.RefreshHand);
        if (toggleButtonComponent != null && toggleButtonComponent.onClick.GetPersistentEventCount() == 0)
            Wire(toggleButtonComponent, demo.Toggle);
    }

    void WireHandButtons()
    {
        if (!Application.isPlaying || demo == null || hand == null) return;
        for (int i = 0; i < hand.Length; i++)
        {
            int slot = i;
            Wire(hand[i].button, () => demo.SelectHandCard(slot));
        }
    }

    void WireBoardButtons()
    {
        if (!Application.isPlaying || demo == null || cells == null) return;
        foreach (var cell in cells)
        {
            int x = cell.x;
            int y = cell.y;
            Wire(cell.button, () => demo.PlaceSelectedAt(x, y));
        }
    }

    void Wire(Button button, UnityAction action)
    {
        if (!Application.isPlaying || button == null) return;
        UnityAction previous;
        if (wiredButtons.TryGetValue(button, out previous)) button.onClick.RemoveListener(previous);
        button.onClick.AddListener(action);
        wiredButtons[button] = action;
    }

    void OnDisable()
    {
        foreach (var entry in wiredButtons)
            if (entry.Key != null) entry.Key.onClick.RemoveListener(entry.Value);
        wiredButtons.Clear();
    }

    void OnEnable()
    {
        if (demo == null) return;
        CacheHierarchy();
        WireMainButtons();
        WireBoardButtons();
        WireHandButtons();
    }

    static void EnsureButton(RectTransform rect, ref Button button)
    {
        if (rect == null) return;
        if (button == null) button = rect.GetComponent<Button>();
        if (button == null) button = rect.gameObject.AddComponent<Button>();
        var image = rect.GetComponent<Image>();
        if (image != null)
        {
            image.raycastTarget = true;
            button.targetGraphic = image;
        }
    }

    CellUI CreateCell(int x, int y, float cellSize)
    {
        var rect = MakeRect("Cell_" + x + "_" + y, board, new Vector2(x * cellSize, y * cellSize), Vector2.one * (cellSize - 3f));
        var image = AddImage(rect, new Color(.13f, .17f, .23f, .9f));
        var labelRect = MakeRect("Stack", rect, Vector2.zero, new Vector2(36f, 18f));
        labelRect.anchorMin = labelRect.anchorMax = labelRect.pivot = Vector2.one;
        labelRect.anchoredPosition = new Vector2(-4f, -2f);
        var label = AddText(labelRect, "", 13, FontStyle.Normal, TextAnchor.UpperRight);
        return new CellUI { x = x, y = y, rect = rect, image = image, stack = label };
    }

    public void Refresh(TFShapeDemo demo, int selectedSlot, int hoverX, int hoverY, bool previewOk, string why)
    {
        if (demo == null) return;
        var selectedCard = demo.HandCardAt(selectedSlot);
        heading.text = "积木摆放 · 可叠 " + demo.MaxStack + " 层";
        error.text = selectedCard != null && hoverX >= 0 && !previewOk ? "放不下：" + why : "";

        foreach (var cell in cells)
        {
            int count = demo.StackCountAt(cell.x, cell.y);
            Color color = demo.StackTintAt(cell.x, cell.y);
            if (selectedCard != null && hoverX >= 0 && IsPreviewCell(selectedCard, cell.x - hoverX, cell.y - hoverY))
                color = Color.Lerp(color, previewOk ? demo.okColor : demo.badColor, .55f);
            cell.image.color = color;
            cell.stack.text = count > 1 ? "×" + count : "";
            cell.stack.color = count >= demo.MaxStack ? demo.fullColor : Color.white;
        }

        for (int i = 0; i < hand.Length; i++)
        {
            var card = demo.HandCardAt(i);
            var slot = hand[i];
            bool empty = card == null;
            int shapeCount = card != null && card.cells != null ? card.cells.Count : 0;
            slot.background.color = selectedSlot == i ? new Color(.20f, .30f, .40f, 1f)
                : empty ? new Color(.10f, .13f, .18f, .7f) : new Color(.14f, .19f, .26f, 1f);
            slot.title.text = empty ? "（空）" : card.displayName;
            slot.value.text = empty ? "" : shapeCount + " 格 · " + TFShapeDemo.StatName(card.stat) +
                " +" + Mathf.Round(TFShapeDemo.CardValue(card)) + (card.stat == TFShapeDemo.Stat.Health ? "" : "%");
            slot.description.text = empty ? "" : card.description;
            slot.accent.gameObject.SetActive(!empty);
            if (empty || shapeCount == 0)
            {
                foreach (var glyph in slot.glyph) glyph.gameObject.SetActive(false);
                continue;
            }

            slot.accent.color = card.tint;
            EnsureGlyphs(ref hand[i], shapeCount);
            slot = hand[i];
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            foreach (var offset in card.cells)
            {
                minX = Mathf.Min(minX, offset.x);
                minY = Mathf.Min(minY, offset.y);
                maxX = Mathf.Max(maxX, offset.x);
                maxY = Mathf.Max(maxY, offset.y);
            }
            float step = Mathf.Min(13f, 52f / (maxX - minX + 1), 48f / (maxY - minY + 1));
            float glyphSize = Mathf.Max(3f, step - 1f);
            float spanX = (maxX - minX) * step + glyphSize;
            float spanY = (maxY - minY) * step + glyphSize;
            float startX = (52f - spanX) * .5f;
            float startY = (48f - spanY) * .5f;
            for (int j = 0; j < slot.glyph.Length; j++)
            {
                bool active = j < card.cells.Count;
                slot.glyph[j].gameObject.SetActive(active);
                if (!active) continue;
                var rect = slot.glyph[j].rectTransform;
                rect.sizeDelta = Vector2.one * glyphSize;
                rect.anchoredPosition = new Vector2(startX + (card.cells[j].x - minX) * step,
                    -(startY + (card.cells[j].y - minY) * step));
                slot.glyph[j].color = card.tint;
            }
        }

        stats[0].text = "+" + Mathf.Round(demo.sumDamage) + "%";
        stats[1].text = "+" + Mathf.Round(demo.sumAttackSpeed) + "%";
        stats[2].text = "+" + demo.sumHealth;
        stats[3].text = "+" + Mathf.Round(demo.sumMove) + "%";
        footer.text = "总层数 " + demo.TotalLayers + " / " + (demo.BoardSize * demo.BoardSize * demo.MaxStack) +
                      "　叠满 " + demo.FullCellCount + " 格　放下 " + demo.PlacedCount + " 块";
    }

    void CacheGlyphs(ref HandUI slot)
    {
        if (slot.glyphRoot == null && slot.rect != null) slot.glyphRoot = slot.rect.Find("Glyph") as RectTransform;
        if (slot.glyph == null) slot.glyph = new Image[0];
        if (slot.glyph.Length == 0 && slot.glyphRoot != null)
        {
            var found = new List<Image>();
            for (int i = 0; i < slot.glyphRoot.childCount; i++)
            {
                var image = slot.glyphRoot.GetChild(i).GetComponent<Image>();
                if (image != null) found.Add(image);
            }
            slot.glyph = found.ToArray();
        }
    }

    void EnsureDescription(ref HandUI slot)
    {
        if (slot.description == null && slot.rect != null)
        {
            var label = slot.rect.Find("Description") as RectTransform;
            if (label == null) label = MakeRect("Description", slot.rect, new Vector2(14f, 50f), new Vector2(158f, 16f));
            slot.description = AddText(label, "", 11, FontStyle.Normal, TextAnchor.MiddleLeft);
        }
    }

    void EnsureGlyphs(ref HandUI slot, int count)
    {
        CacheGlyphs(ref slot);
        if (slot.glyphRoot == null) return;
        var glyphs = new List<Image>(slot.glyph);
        while (glyphs.Count < count)
        {
            int i = glyphs.Count;
            var rect = MakeRect("Cell_" + i, slot.glyphRoot, Vector2.zero, new Vector2(12f, 12f));
            glyphs.Add(AddImage(rect, Color.white));
        }
        slot.glyph = glyphs.ToArray();
    }

    static bool IsPreviewCell(TFShapeCardData card, int x, int y)
    {
        if (card.cells == null) return false;
        foreach (var cell in card.cells) if (cell == new Vector2Int(x, y)) return true;
        return false;
    }

    static RectTransform MakeRect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(position.x, -position.y);
        rect.sizeDelta = size;
        return rect;
    }

    static Image AddImage(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static Text AddText(RectTransform rect, string value, int fontSize, FontStyle style, TextAnchor alignment)
    {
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

    static void DestroyObject(GameObject go)
    {
        if (Application.isPlaying) Destroy(go);
        else DestroyImmediate(go);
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
