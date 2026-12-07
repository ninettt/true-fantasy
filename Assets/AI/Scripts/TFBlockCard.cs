// 手牌卡片：显示一块积木，并处理拖拽。
// 挂在 Prefab / 场景里的 Card_0..5 上。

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
    Transform originalParent;
    int originalSibling;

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
    }

    public void OnBeginDrag(PointerEventData e)
    {
        if (board == null || canvas == null) return;

        originalParent = rt.parent;
        originalSibling = rt.GetSiblingIndex();

        // 拖到顶层，避免被手牌容器裁掉
        rt.SetParent(canvas.transform, true);
        rt.SetAsLastSibling();

        var cg = GetComponent<CanvasGroup>();
        if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;

        board.dragCardIndex = index;
        board.dragPlaced = null;

        MoveToPointer(e);
    }

    public void OnDrag(PointerEventData e)
    {
        if (board == null || board.dragCardIndex != index) return;
        MoveToPointer(e);
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (board == null || board.dragCardIndex != index) return;

        int ox, oy;
        var def = board.GetHandBlock(index);

        bool placedOk = false;
        if (def != null && board.ScreenToOrigin(e.position, def, 0, out ox, out oy))
            placedOk = board.PlaceFromHand(index, ox, oy) != null;

        board.dragCardIndex = -1;

        var cg = GetComponent<CanvasGroup>();
        if (cg != null) cg.blocksRaycasts = true;

        // 放回手牌容器（不管成没成功，容器会按数据重排）
        rt.SetParent(originalParent, false);
        rt.SetSiblingIndex(originalSibling);

        board.RefreshAll();
    }

    void MoveToPointer(PointerEventData e)
    {
        Vector2 local;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvas.transform as RectTransform, e.position, null, out local))
        {
            rt.anchoredPosition = local - new Vector2(rt.rect.width * 0.5f, -rt.rect.height * 0.5f);
        }
    }
}
