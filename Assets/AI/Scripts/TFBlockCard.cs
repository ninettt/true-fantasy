// 手牌卡片：显示一块积木，并处理拖拽。
//
// 拖起来的时候，跟手的不是这张卡片本身，而是一个按积木真实形状拼出来的
// 「影子」——和 BuildTest 里那个跟随鼠标的方块组合是一样的东西。

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class TFBlockCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public Image background;
    public Image stripe;
    public TMP_Text titleText;
    public TMP_Text valueText;

    TFBuildBoardUI board;
    int index;
    RectTransform rt;
    Canvas canvas;
    CanvasGroup group;
    GameObject ghost;

    public void Bind(TFBuildBoardUI owner, int cardIndex, TFBuildBoardUI.BlockDef def)
    {
        board = owner;
        index = cardIndex;

        if (titleText) { titleText.text = def.DisplayName; titleText.color = def.Color; }
        if (valueText) valueText.text = def.ValueText + "　" + def.Size + " 格";
        if (stripe) stripe.color = def.Color;
    }

    void Awake()
    {
        rt = transform as RectTransform;
        canvas = GetComponentInParent<Canvas>();
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
    }

    public void OnBeginDrag(PointerEventData e)
    {
        if (board == null || canvas == null) return;

        var def = board.GetHandBlock(index);
        if (def == null) return;

        board.dragCardIndex = index;
        board.dragPlaced = null;

        // 卡片留在原地，变半透明表示"正在被拖"
        group.alpha = 0.35f;
        group.blocksRaycasts = false;

        BuildGhost(def);
        MoveGhost(e);
    }

    public void OnDrag(PointerEventData e)
    {
        if (board == null || board.dragCardIndex != index) return;
        MoveGhost(e);
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (board == null || board.dragCardIndex != index) return;

        var def = board.GetHandBlock(index);
        int ox, oy;

        if (def != null && board.ScreenToOrigin(e.position, def, 0, out ox, out oy))
            board.PlaceFromHand(index, ox, oy);

        board.dragCardIndex = -1;

        group.alpha = 1f;
        group.blocksRaycasts = true;

        KillGhost();
        board.RefreshAll();
    }

    // ------------------------------------------------------------------

    void BuildGhost(TFBuildBoardUI.BlockDef def)
    {
        KillGhost();

        int w, h;
        TFBuildBoardUI.Bounds(def, 0, out w, out h);

        float cell = board.cellSize;

        ghost = new GameObject("DragGhost", typeof(RectTransform));
        var grt = ghost.transform as RectTransform;
        grt.SetParent(board.dragLayer != null ? board.dragLayer : canvas.transform, false);
        grt.anchorMin = new Vector2(0.5f, 0.5f);
        grt.anchorMax = new Vector2(0.5f, 0.5f);
        grt.pivot = new Vector2(0.5f, 0.5f);
        grt.sizeDelta = new Vector2(w * cell, h * cell);
        grt.localScale = Vector3.one * 1.04f;   // 稍微放大一点，看起来"被拿起来了"

        Color baseColor = board.StatColor(def.Stat);

        var cells = TFBuildBoardUI.GetCells(def, 0);
        foreach (var c in cells)
        {
            var g = new GameObject("g", typeof(RectTransform), typeof(Image));
            var gr = g.transform as RectTransform;
            gr.SetParent(grt, false);

            gr.anchorMin = new Vector2(0f, 1f);
            gr.anchorMax = new Vector2(0f, 1f);
            gr.pivot = new Vector2(0f, 1f);
            gr.sizeDelta = new Vector2(cell - 4f, cell - 4f);
            gr.anchoredPosition = new Vector2(c.x * cell + 2f, -(c.y * cell + 2f));

            var img = g.GetComponent<Image>();
            var col = baseColor;
            col.a = 0.82f;
            img.color = col;
            img.raycastTarget = false;
        }
    }

    void MoveGhost(PointerEventData e)
    {
        if (ghost == null) return;

        Vector2 local;
        var parentRt = ghost.transform.parent as RectTransform;
        if (parentRt == null) return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRt, e.position, null, out local))
        {
            (ghost.transform as RectTransform).anchoredPosition = local;
        }
    }

    void KillGhost()
    {
        if (ghost != null) Destroy(ghost);
        ghost = null;
    }

    void OnDisable()
    {
        KillGhost();
        if (group != null)
        {
            group.alpha = 1f;
            group.blocksRaycasts = true;
        }
    }
}
