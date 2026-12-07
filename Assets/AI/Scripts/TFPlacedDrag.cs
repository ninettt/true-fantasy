// 板上一块积木的可拖动视图。
// 每个已放置的块在 boardRoot 下有一个这样的对象，覆盖它占的格子区域，
// 按住它就能整体拖走改位置。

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

        // 这一层只负责接点击，不参与渲染
        var img = GetComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0f);
        img.raycastTarget = true;
    }

    public void OnBeginDrag(PointerEventData e)
    {
        if (board == null || block == null) return;

        dragging = true;
        board.LiftBlock(block);

        // 整块跟着手走
        Vector2 local;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                board.boardRoot, e.position, null, out local))
        {
            grabOffset = local - rt.anchoredPosition;
        }
    }

    public void OnDrag(PointerEventData e)
    {
        if (!dragging || board == null) return;

        Vector2 local;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                board.boardRoot, e.position, null, out local))
        {
            rt.anchoredPosition = local - grabOffset;
        }
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (!dragging || board == null) { dragging = false; return; }
        dragging = false;

        if (block == null) return;

        int w, h;
        TFBuildBoardUI.Bounds(block.Def, block.Rotation, out w, out h);

        Vector2 local;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                board.boardRoot, e.position, null, out local))
        {
            // 这块的中心落在哪一格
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
    }

    public void OnPointerClick(PointerEventData e)
    {
        // 右键 = 拿回手牌
        if (e.button == PointerEventData.InputButton.Right && board != null && block != null)
            board.ReturnToHand(block);
    }
}
