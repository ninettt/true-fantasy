// 构筑板 —— Canvas(UGUI) 版本。
//
// 和 OnGUI 版的区别：所有视觉元素都是场景里真实存在的对象，
// 打开 Hierarchy 就能选中、改颜色、改尺寸、换图。
//
// 数据规则和 OnGUI 版一致（四规则：形状固定 / 不越界 / 不重叠 / 立即生效）。
//
// 结构由菜单「True Fantasy / 建构筑板(Canvas)」一次性生成。

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TFBuildBoardUI : MonoBehaviour
{
    public const int N = 6;

    [Header("场景引用（由生成器赋值）")]
    public RectTransform boardRoot;          // 6×6 格子容器
    public RectTransform dragLayer;          // 拖动时的临时父层
    public GameObject blockViewPrefab;       // 板上的积木对象（预制体）
    public Image[] cells = new Image[N * N]; // 行优先：index = y * N + x
    public TFBlockCard[] cards;              // 手牌槽位（固定 6 个）
    public TMP_Text[] statTexts;             // 0 已用 / 1 伤害 / 2 攻速 / 3 生命 / 4 移速
    public TMP_Text hintText;

    [Header("数值")]
    public float cellSize = 88f;
    public float perCellDamage = 8f;
    public float perCellAttackSpeed = 6f;
    public float perCellHealth = 10f;
    public float perCellMove = 4f;

    // ---- 数据 ----
    public enum StatKind { Damage, AttackSpeed, Health, Move }

    public class BlockDef
    {
        public Vector2Int[] BaseCells;
        public StatKind Stat;
        public float PerCell;
        public Color Color;

        public int Size { get { return BaseCells.Length; } }
        public string DisplayName { get { return StatName(Stat) + " ×" + Size; } }
        public float TotalValue { get { return PerCell * Size; } }
        public string ValueText { get { return "+" + Mathf.Round(TotalValue) + (Stat == StatKind.Health ? " 点" : "%"); } }
    }

    public class PlacedBlock
    {
        public int Id;
        public BlockDef Def;
        public int OriginX, OriginY;
        public int Rotation;
    }

    readonly int[,] grid = new int[N, N];
    readonly List<PlacedBlock> placed = new List<PlacedBlock>();
    readonly List<BlockDef> hand = new List<BlockDef>();
    int nextId = 1;

    // ---- 拖动状态（由 TFBlockDrag 调用）----
    [System.NonSerialized] public int dragCardIndex = -1;
    [System.NonSerialized] public PlacedBlock dragPlaced;
    [System.NonSerialized] public Vector2Int dragPlacedHome;
    [System.NonSerialized] public RectTransform dragGhost;

    // ==================================================================
    public static string StatName(StatKind s)
    {
        if (s == StatKind.Damage) return "伤害";
        if (s == StatKind.AttackSpeed) return "攻速";
        if (s == StatKind.Health) return "生命";
        return "移速";
    }

    static readonly Vector2Int[][] ShapePool =
    {
        new[] { new Vector2Int(0,0) },
        new[] { new Vector2Int(0,0), new Vector2Int(1,0) },
        new[] { new Vector2Int(0,0), new Vector2Int(1,0), new Vector2Int(2,0) },
        new[] { new Vector2Int(0,0), new Vector2Int(0,1), new Vector2Int(1,1) },
        new[] { new Vector2Int(0,0), new Vector2Int(1,0), new Vector2Int(0,1), new Vector2Int(1,1) },
        new[] { new Vector2Int(0,0), new Vector2Int(1,0), new Vector2Int(2,0), new Vector2Int(1,1) },
    };

    // ==================================================================
    void Start()
    {
        for (int i = 0; i < 6; i++) hand.Add(MakeRandomBlock());
        RefreshAll();
    }

    BlockDef MakeRandomBlock()
    {
        var shape = ShapePool[Random.Range(0, ShapePool.Length)];
        var stat = (StatKind)Random.Range(0, 4);

        float per;
        Color col;

        if (stat == StatKind.Damage) { per = perCellDamage; col = new Color(1f, 0.45f, 0.45f); }
        else if (stat == StatKind.AttackSpeed) { per = perCellAttackSpeed; col = new Color(1f, 0.82f, 0.4f); }
        else if (stat == StatKind.Health) { per = perCellHealth; col = new Color(0.5f, 1f, 0.72f); }
        else { per = perCellMove; col = new Color(0.8f, 0.7f, 1f); }

        return new BlockDef { BaseCells = shape, Stat = stat, PerCell = per, Color = col };
    }

    // ==================================================================
    // 形状
    // ==================================================================
    public static Vector2Int[] GetCells(BlockDef def, int rot)
    {
        rot = ((rot % 4) + 4) % 4;
        if (rot == 0) return def.BaseCells;

        int n = def.BaseCells.Length;
        var result = new Vector2Int[n];

        for (int i = 0; i < n; i++)
        {
            Vector2Int c = def.BaseCells[i];
            if (rot == 1) result[i] = new Vector2Int(c.y, -c.x);
            else if (rot == 2) result[i] = new Vector2Int(-c.x, -c.y);
            else result[i] = new Vector2Int(-c.y, c.x);
        }

        int minX = int.MaxValue, minY = int.MaxValue;
        for (int i = 0; i < n; i++)
        {
            if (result[i].x < minX) minX = result[i].x;
            if (result[i].y < minY) minY = result[i].y;
        }
        for (int i = 0; i < n; i++)
            result[i] = new Vector2Int(result[i].x - minX, result[i].y - minY);

        return result;
    }

    public static void Bounds(BlockDef def, int rot, out int w, out int h)
    {
        w = 1; h = 1;
        foreach (var c in GetCells(def, rot))
        {
            if (c.x + 1 > w) w = c.x + 1;
            if (c.y + 1 > h) h = c.y + 1;
        }
    }

    public static bool In(int x, int y) { return x >= 0 && y >= 0 && x < N && y < N; }

    // ==================================================================
    // 规则
    // ==================================================================
    public bool CanPlace(BlockDef def, int rot, int ox, int oy)
    {
        foreach (var c in GetCells(def, rot))
        {
            int x = ox + c.x, y = oy + c.y;
            if (!In(x, y)) return false;
            if (grid[x, y] != 0) return false;
        }
        return true;
    }

    public PlacedBlock PlaceFromHand(int cardIndex, int ox, int oy)
    {
        if (cardIndex < 0 || cardIndex >= hand.Count) return null;

        var def = hand[cardIndex];
        if (!CanPlace(def, 0, ox, oy)) return null;

        var block = new PlacedBlock { Id = nextId++, Def = def, OriginX = ox, OriginY = oy, Rotation = 0 };
        Stamp(block);
        placed.Add(block);
        hand.RemoveAt(cardIndex);
        RefreshAll();
        return block;
    }

    public void LiftBlock(PlacedBlock p)
    {
        dragPlaced = p;
        dragPlacedHome = new Vector2Int(p.OriginX, p.OriginY);

        foreach (var c in GetCells(p.Def, p.Rotation))
        {
            int x = p.OriginX + c.x, y = p.OriginY + c.y;
            if (In(x, y)) grid[x, y] = 0;
        }

        RefreshGrid();
    }

    public bool DropBlock(Vector2Int target)
    {
        if (dragPlaced == null) return false;

        var p = dragPlaced;
        dragPlaced = null;

        bool legal = CanPlace(p.Def, p.Rotation, target.x, target.y);

        if (legal)
        {
            p.OriginX = target.x;
            p.OriginY = target.y;
        }
        else
        {
            p.OriginX = dragPlacedHome.x;
            p.OriginY = dragPlacedHome.y;
        }

        Stamp(p);
        RefreshGrid();
        RefreshStats();
        return legal;
    }

    /// <summary>把一块的视图对齐到它在数据里的位置（拖动结束用，避免重建整个板）。</summary>
    public void SyncBlockView(PlacedBlock p, RectTransform rt)
    {
        if (p == null || rt == null) return;

        int w, h;
        Bounds(p.Def, p.Rotation, out w, out h);

        rt.sizeDelta = new Vector2(w * cellSize, h * cellSize);
        rt.anchoredPosition = new Vector2(p.OriginX * cellSize, -p.OriginY * cellSize);
    }

    public void Stamp(PlacedBlock p)
    {
        foreach (var c in GetCells(p.Def, p.Rotation))
        {
            int x = p.OriginX + c.x, y = p.OriginY + c.y;
            if (In(x, y)) grid[x, y] = p.Id;
        }
    }

    public void ReturnToHand(PlacedBlock block)
    {
        if (block == null) return;

        int index = placed.IndexOf(block);
        if (index >= 0) placed.RemoveAt(index);

        foreach (var c in GetCells(block.Def, block.Rotation))
        {
            int x = block.OriginX + c.x, y = block.OriginY + c.y;
            if (In(x, y)) grid[x, y] = 0;
        }

        hand.Add(block.Def);
        RefreshAll();
    }

    public PlacedBlock BlockAtCell(int x, int y)
    {
        if (!In(x, y)) return null;
        int id = grid[x, y];
        if (id == 0) return null;
        return placed.Find(p => p.Id == id);
    }

    public BlockDef GetHandBlock(int i)
    {
        if (i < 0 || i >= hand.Count) return null;
        return hand[i];
    }

    public List<PlacedBlock> PlacedBlocks { get { return placed; } }

    /// <summary>把一个已放置块在板面上的像素矩形算出来（给拖动用的幽灵对象定位）。</summary>
    public Rect CellRect(int ox, int oy, int w, int h)
    {
        return new Rect(ox * cellSize, -oy * cellSize, w * cellSize, h * cellSize);
    }

    // ==================================================================
    // 视图
    // ==================================================================
    public void RefreshAll()
    {
        RefreshGrid();
        RefreshHand();
        RefreshStats();
        RefreshPlacedViews();
    }

    /// <summary>为每个已放置的块生成/更新一个可拖动视图。</summary>
    void RefreshPlacedViews()
    {
        if (boardRoot == null) return;

        // 清掉旧的
        var old = new List<GameObject>();
        for (int i = boardRoot.childCount - 1; i >= 0; i--)
        {
            var child = boardRoot.GetChild(i);
            if (child.GetComponent<TFPlacedDrag>() != null) old.Add(child.gameObject);
        }
        for (int i = 0; i < old.Count; i++)
        {
            if (old[i] == null) continue;
#if UNITY_EDITOR
            if (!Application.isPlaying) DestroyImmediate(old[i]);
            else Destroy(old[i]);
#else
            Destroy(old[i]);
#endif
        }

        if (blockViewPrefab == null) return;

        foreach (var p in placed)
        {
            int w, h;
            Bounds(p.Def, p.Rotation, out w, out h);

            var go = Instantiate(blockViewPrefab, boardRoot);
            go.name = "Block_" + p.Id;

            var rt = go.transform as RectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(w * cellSize, h * cellSize);
            rt.anchoredPosition = new Vector2(p.OriginX * cellSize, -p.OriginY * cellSize);

            // 整块一个颜色，不是一个格子一个色
            var img = go.GetComponent<Image>();
            if (img != null)
            {
                Color c = StatColor(p.Def.Stat);
                c.a = 0.82f;
                img.color = c;
                img.raycastTarget = true;
            }

            var drag = go.GetComponent<TFPlacedDrag>();
            if (drag == null) drag = go.AddComponent<TFPlacedDrag>();
            drag.Bind(this, p);
        }
    }

    public Color StatColor(StatKind s)
    {
        switch (s)
        {
            case StatKind.Damage: return new Color(1f, 0.45f, 0.40f);
            case StatKind.AttackSpeed: return new Color(0.40f, 0.90f, 1f);
            case StatKind.Health: return new Color(0.55f, 1f, 0.62f);
            default: return new Color(1f, 0.86f, 0.40f);
        }
    }

    void RefreshGrid()
    {
        if (cells == null) return;

        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                int i = y * N + x;
                if (i >= cells.Length || cells[i] == null) continue;

                int id = grid[x, y];
                var img = cells[i];

                // 格子只画底色，不染成积木的颜色。
                // 以前按 id 染色，导致积木和格子同色、拖动时糊成一团看不出边界。
                if (id != 0)
                    img.color = new Color(0.10f, 0.13f, 0.18f, 0.95f);
                else
                    img.color = new Color(0.13f, 0.17f, 0.23f, 0.9f);
            }
        }
    }

    void RefreshHand()
    {
        if (cards == null) return;

        for (int i = 0; i < cards.Length; i++)
        {
            var card = cards[i];
            if (card == null) continue;

            bool has = i < hand.Count;
            card.gameObject.SetActive(has);

            if (!has) continue;

            card.Bind(this, i, hand[i]);
        }
    }

    void RefreshStats()
    {
        float d = 0, a = 0, h = 0, m = 0;

        foreach (var p in placed)
        {
            float v = p.Def.TotalValue;

            if (p.Def.Stat == StatKind.Damage) d += v;
            else if (p.Def.Stat == StatKind.AttackSpeed) a += v;
            else if (p.Def.Stat == StatKind.Health) h += v;
            else m += v;
        }

        int used = 0;
        for (int x = 0; x < N; x++)
            for (int y = 0; y < N; y++)
                if (grid[x, y] != 0) used++;

        if (statTexts != null && statTexts.Length >= 5)
        {
            if (statTexts[0]) statTexts[0].text = "已用格子　" + used + " / " + (N * N);
            if (statTexts[1]) statTexts[1].text = "伤害　+" + Mathf.Round(d) + "%";
            if (statTexts[2]) statTexts[2].text = "攻速　+" + Mathf.Round(a) + "%";
            if (statTexts[3]) statTexts[3].text = "生命　+" + Mathf.Round(h) + " 点";
            if (statTexts[4]) statTexts[4].text = "移速　+" + Mathf.Round(m) + "%";
        }
    }

    // ==================================================================
    // 坐标换算：屏幕点 → 板面格子
    // ==================================================================
    public bool ScreenToCell(Vector2 screen, out int cx, out int cy, out Vector2 local)
    {
        cx = cy = -1;
        local = Vector2.zero;

        if (boardRoot == null) return false;

        var cam = GetCanvasCamera();
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(boardRoot, screen, cam, out local))
            return false;

        // boardRoot 的 pivot 在左上角，local 的 y 向下为负
        float fx = local.x / cellSize;
        float fy = -local.y / cellSize;

        cx = Mathf.FloorToInt(fx);
        cy = Mathf.FloorToInt(fy);

        return true;
    }

    Camera GetCanvasCamera()
    {
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return null;
        if (canvas.renderMode == RenderMode.ScreenSpaceOverlay) return null;
        return canvas.worldCamera;
    }

    /// <summary>积木左上角应该落在哪一格（按中心对齐）。</summary>
    public bool ScreenToOrigin(Vector2 screen, BlockDef def, int rot, out int ox, out int oy)
    {
        ox = oy = -1;

        int w, h;
        Bounds(def, rot, out w, out h);

        int cx, cy;
        Vector2 local;
        if (!ScreenToCell(screen, out cx, out cy, out local)) return false;

        // 鼠标所在格的浮点坐标
        float fx = local.x / cellSize;
        float fy = -local.y / cellSize;

        ox = Mathf.RoundToInt(fx - w / 2f);
        oy = Mathf.RoundToInt(fy - h / 2f);

        return true;
    }
}
