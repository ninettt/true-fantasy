// 板上一块积木的可拖动视图。
//
// 拖的时候：自己先藏起来，另建一个「影子」跟着鼠标走；
// 松手：影子销毁、自己恢复、对齐回格子。
//
// 早先的版本是让积木自己跟手，但它和格子同色、又可能被别的层盖住，
// 看上去就像「拖着一块空气」。用一个独立在顶层的影子就不会有这个问题。

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Image))]
public class TFPlacedDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    TFBuildBoardUI board;
    TFBuildBoardUI.PlacedBlock block;
    RectTransform rt;
    Canvas canvas;

    Vector2 grabOffset;      // 按下时，指针相对这块左上角的偏移
    GameObject ghost;        // 拖动期间跟着鼠标的影子
    bool dragging;

    public void Bind(TFBuildBoardUI owner, TFBuildBoardUI.PlacedBlock target)
    {
        board = owner;
        block = target;
    }

    void Awake()
    {
        rt = transform as RectTransform;
        canvas = GetComponentInParent<Canvas>();

        var img = GetComponent<Image>();
        if (img != null)
        {
            img.raycastTarget = true;
        }
    }

    public void OnBeginDrag(PointerEventData e)
    {
        if (board == null || block == null) return;

        dragging = true;
        board.LiftBlock(block);

        // 抓取偏移：指针相对这块左上角的位置
        Vector2 local;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                board.boardRoot, e.position, null, out local))
        {
            grabOffset = local - rt.anchoredPosition;
        }

        BuildGhost();
        MoveGhost(e);

        // 自己藏起来，只有影子在动
        gameObject.SetActive(false);
    }

    public void OnDrag(PointerEventData e)
    {
        if (!dragging) return;
        MoveGhost(e);
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (!dragging) { dragging = false; return; }
        dragging = false;

        KillGhost();

        if (block == null) return;

        int w, h;
        TFBuildBoardUI.Bounds(block.Def, block.Rotation, out w, out h);

        Vector2 local;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                board.boardRoot, e.position, null, out local))
        {
            float cx = local.x / board.cellSize;
            float cy = -local.y / board.cellSize;

            int ox = Mathf.RoundToInt(cx - w / 2f);
            int oy = Mathf.RoundToInt(cy - h / 2f);

            board.DropBlock(new Vector2Int(ox, oy));
        }
        else
        {
            board.DropBlock(new Vector2Int(block.OriginX, block.OriginY));
        }

        gameObject.SetActive(true);
        board.SyncBlockView(block, rt);
    }

    public void OnPointerClick(PointerEventData e)
    {
        // 右键 = 拿回手牌
        if (e.button == PointerEventData.InputButton.Right && board != null && block != null)
            board.ReturnToHand(block);
    }

    // ------------------------------------------------------------------

    void BuildGhost()
    {
        if (board == null || block == null) return;

        int w, h;
        TFBuildBoardUI.Bounds(block.Def, block.Rotation, out w, out h);

        float cell = board.cellSize;

        ghost = new GameObject("PlacedGhost", typeof(RectTransform), typeof(Image));
        var grt = ghost.transform as RectTransform;

        var parent = board.dragLayer != null ? board.dragLayer : canvas.transform;
        grt.SetParent(parent, false);

        grt.anchorMin = new Vector2(0.5f, 0.5f);
        grt.anchorMax = new Vector2(0.5f, 0.5f);
        grt.pivot = new Vector2(0.5f, 0.5f);
        grt.sizeDelta = new Vector2(w * cell, h * cell);
        grt.localScale = Vector3.one * 1.05f;

        var img = ghost.GetComponent<Image>();
        Color c = board.StatColor(block.Def.Stat);
        c.a = 0.75f;
        img.color = c;
        img.raycastTarget = false;
    }

    void MoveGhost(PointerEventData e)
    {
        if (ghost == null) return;

        var parentRt = ghost.transform.parent as RectTransform;
        if (parentRt == null) return;

        Vector2 local;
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
    }
}
