// 《真实幻想》构筑板原型（形状拼图）。
//
// 只做一件事：把带属性的积木摆进正方形格子，摆上去立刻加属性，
// 格子有限所以必须取舍。不接战斗，纯验证手感。
//
// 操作：
//   · 按住手牌拖到板上，松手放下
//   · 按住板上已有的积木，可以再拖走改位置
//   · 右键点已摆的积木，拿回手牌
//
// 拖动时积木的中心跟着鼠标，不按"抓了哪一格"对齐。
// 用菜单「True Fantasy / 建构筑板场景」生成场景后 Play。
//
// 结构（2026-12-07 按外部评审意见调整）：
//   · 形状统一走 GetCells(def, rot)，rot 恒 0，接口已按四朝向写好
//   · grid 存稳定 id，删中间一块不需要全表重编号
//   · BlockDef 只存定义，显示名与总值全部派生
//   · 拿起已放置的块时先从 grid 清掉占位，这样它不会跟自己碰撞

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class TFBuildBoard : MonoBehaviour
{
    // ---- 板面（硬编码，规则稳定后再抽 BoardConfig）----
    const int N = 6;
    const float Cell = 88f;
    const float BoardX = 120f;
    const float BoardY = 170f;

    const float HandX = BoardX + N * Cell + 56;
    const float HandY = BoardY;
    const float HandW = 264f;
    const float HandH = 66f;
    const float HandStep = 74f;

    /// <summary>松手时允许鼠标超出板子多少格。</summary>
    const float DropSlack = 1.2f;

    // ---- 状态 ----
    readonly int[,] grid = new int[N, N];   // 0 = 空；否则是 PlacedBlock.Id
    readonly List<PlacedBlock> placed = new List<PlacedBlock>();
    readonly List<BlockDef> hand = new List<BlockDef>();
    int nextId = 1;

    // 拖动状态：手牌与已放置互斥
    int dragIndex = -1;                 // >=0 表示正拖着手牌里的第几块
    PlacedBlock dragPlaced;             // 非空表示正拖着板上的一块
    Vector2Int dragPlacedHome;          // 它原来的位置（放不回去就还原）

    string toast = "";
    float toastUntil;

    float sumDamage, sumAttackSpeed, sumHealth, sumMove;

    // ------------------------------------------------------------------
    class BlockDef
    {
        public Vector2Int[] BaseCells;
        public StatKind Stat;
        public float PerCell;
        public Color Color;

        public int Size { get { return BaseCells.Length; } }
        public string DisplayName { get { return StatName(Stat) + " ×" + Size; } }
        public float TotalValue { get { return PerCell * Size; } }
    }

    class PlacedBlock
    {
        public int Id;
        public BlockDef Def;
        public int OriginX, OriginY;
        public int Rotation;
    }

    enum StatKind { Damage, AttackSpeed, Health, Move }

    // ==================================================================
    // 形状
    // ==================================================================
    static Vector2Int[] GetCells(BlockDef def, int rot)
    {
        rot = ((rot % 4) + 4) % 4;
        if (rot == 0) return def.BaseCells;

        int n = def.BaseCells.Length;
        var result = new Vector2Int[n];

        for (int i = 0; i < n; i++)
        {
            Vector2Int c = def.BaseCells[i];
            Vector2Int q;

            if (rot == 1) q = new Vector2Int(c.y, -c.x);
            else if (rot == 2) q = new Vector2Int(-c.x, -c.y);
            else q = new Vector2Int(-c.y, c.x);

            result[i] = q;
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

    /// <summary>这块在某个朝向下的外接矩形（格）。</summary>
    static void Bounds(BlockDef def, int rot, out int w, out int h)
    {
        w = 1; h = 1;
        foreach (var c in GetCells(def, rot))
        {
            if (c.x + 1 > w) w = c.x + 1;
            if (c.y + 1 > h) h = c.y + 1;
        }
    }

    // ==================================================================
    void Start()
    {
        for (int i = 0; i < 6; i++) hand.Add(MakeRandomBlock());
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

    static BlockDef MakeRandomBlock()
    {
        var shape = ShapePool[Random.Range(0, ShapePool.Length)];
        var stat = (StatKind)Random.Range(0, 4);

        float per;
        Color col;

        if (stat == StatKind.Damage) { per = 8f; col = new Color(1f, 0.45f, 0.45f); }
        else if (stat == StatKind.AttackSpeed) { per = 6f; col = new Color(1f, 0.82f, 0.4f); }
        else if (stat == StatKind.Health) { per = 10f; col = new Color(0.5f, 1f, 0.72f); }
        else { per = 4f; col = new Color(0.8f, 0.7f, 1f); }

        return new BlockDef { BaseCells = shape, Stat = stat, PerCell = per, Color = col };
    }

    static string StatName(StatKind s)
    {
        if (s == StatKind.Damage) return "伤害";
        if (s == StatKind.AttackSpeed) return "攻速";
        if (s == StatKind.Health) return "生命";
        return "移速";
    }

    static string StatUnit(StatKind s) { return s == StatKind.Health ? " 点" : "%"; }

    // ==================================================================
    static Vector2 GuiMouse()
    {
        var m = Mouse.current;
        if (m == null) return new Vector2(-1, -1);
        Vector2 sp = m.position.ReadValue();
        return new Vector2(sp.x, Screen.height - sp.y);
    }

    Rect HandRect(int i) { return new Rect(HandX, HandY + i * HandStep, HandW, HandH); }

    static int CellIndexX(float guiX) { return Mathf.FloorToInt((guiX - BoardX) / Cell); }
    static int CellIndexY(float guiY) { return Mathf.FloorToInt((guiY - BoardY) / Cell); }

    void Update()
    {
        var m = Mouse.current;
        if (m == null) return;

        Vector2 gp = GuiMouse();

        // ---- 按下 ----
        if (m.leftButton.wasPressedThisFrame && dragIndex < 0 && dragPlaced == null)
        {
            bool grabbed = false;

            // ① 先看是不是从手牌抓起
            for (int i = 0; i < hand.Count; i++)
            {
                if (!HandRect(i).Contains(gp)) continue;
                dragIndex = i;
                grabbed = true;
                break;
            }

            // ② 再看是不是抓起板上已有的
            if (!grabbed)
            {
                int gx = CellIndexX(gp.x), gy = CellIndexY(gp.y);
                if (In(gx, gy) && grid[gx, gy] != 0)
                {
                    var p = placed.Find(q => q.Id == grid[gx, gy]);
                    if (p != null) LiftBlock(p);
                }
            }
        }

        // ---- 松开 ----
        if (m.leftButton.wasReleasedThisFrame)
        {
            if (dragIndex >= 0)
            {
                TryDropFromHand(gp);
                dragIndex = -1;
            }
            else if (dragPlaced != null)
            {
                TryDropFromBoard(gp);
            }
        }
    }

    static bool In(int x, int y) { return x >= 0 && y >= 0 && x < N && y < N; }

    // ==================================================================
    // 拿起板上的一块：先清掉它占的格子，剩下的交给拖动
    // ==================================================================
    void LiftBlock(PlacedBlock p)
    {
        dragPlaced = p;
        dragPlacedHome = new Vector2Int(p.OriginX, p.OriginY);

        foreach (var c in GetCells(p.Def, p.Rotation))
        {
            int x = p.OriginX + c.x, y = p.OriginY + c.y;
            if (In(x, y)) grid[x, y] = 0;
        }
    }

    /// <summary>鼠标位置 → 这块的原点（按中心对齐）。</summary>
    bool DropOriginCentered(Vector2 mouse, BlockDef def, int rot, out int ox, out int oy)
    {
        ox = oy = -1;

        int w, h;
        Bounds(def, rot, out w, out h);

        float cx = (mouse.x - BoardX) / Cell;
        float cy = (mouse.y - BoardY) / Cell;

        ox = Mathf.RoundToInt(cx - w / 2f);
        oy = Mathf.RoundToInt(cy - h / 2f);

        return cx > -DropSlack && cy > -DropSlack && cx < N + DropSlack && cy < N + DropSlack;
    }

    void TryDropFromHand(Vector2 mouse)
    {
        var def = hand[dragIndex];

        int ox, oy;
        if (!DropOriginCentered(mouse, def, 0, out ox, out oy)) return;

        if (CanPlace(def, 0, ox, oy)) DoPlace(def, 0, ox, oy);
        else Toast("放不下");
    }

    void TryDropFromBoard(Vector2 mouse)
    {
        var p = dragPlaced;
        dragPlaced = null;

        int ox, oy;
        bool legal = false;

        if (DropOriginCentered(mouse, p.Def, p.Rotation, out ox, out oy))
            legal = CanPlace(p.Def, p.Rotation, ox, oy);

        if (legal)
        {
            p.OriginX = ox;
            p.OriginY = oy;
        }
        else
        {
            // 放不回去就还到原处
            p.OriginX = dragPlacedHome.x;
            p.OriginY = dragPlacedHome.y;
        }

        Stamp(p);
        RecomputeSummary();
    }

    // ==================================================================
    bool CanPlace(BlockDef def, int rot, int ox, int oy)
    {
        foreach (var c in GetCells(def, rot))
        {
            int x = ox + c.x, y = oy + c.y;
            if (!In(x, y)) return false;
            if (grid[x, y] != 0) return false;
        }
        return true;
    }

    void DoPlace(BlockDef def, int rot, int ox, int oy)
    {
        var block = new PlacedBlock
        {
            Id = nextId++,
            Def = def,
            OriginX = ox,
            OriginY = oy,
            Rotation = rot
        };

        Stamp(block);
        placed.Add(block);
        hand.Remove(def);
        RecomputeSummary();
    }

    /// <summary>把这块的形状写进 grid。</summary>
    void Stamp(PlacedBlock p)
    {
        foreach (var c in GetCells(p.Def, p.Rotation))
        {
            int x = p.OriginX + c.x, y = p.OriginY + c.y;
            if (In(x, y)) grid[x, y] = p.Id;
        }
    }

    /// <summary>右键：拿回手牌。</summary>
    void ReturnToHandAt(int gx, int gy)
    {
        if (!In(gx, gy)) return;

        int id = grid[gx, gy];
        if (id == 0) return;

        int index = placed.FindIndex(p => p.Id == id);
        if (index < 0) { grid[gx, gy] = 0; return; }

        var block = placed[index];

        foreach (var c in GetCells(block.Def, block.Rotation))
        {
            int x = block.OriginX + c.x, y = block.OriginY + c.y;
            if (In(x, y)) grid[x, y] = 0;
        }

        placed.RemoveAt(index);
        hand.Add(block.Def);
        RecomputeSummary();
    }

    void RecomputeSummary()
    {
        sumDamage = sumAttackSpeed = sumHealth = sumMove = 0f;

        foreach (var p in placed)
        {
            float v = p.Def.TotalValue;

            if (p.Def.Stat == StatKind.Damage) sumDamage += v;
            else if (p.Def.Stat == StatKind.AttackSpeed) sumAttackSpeed += v;
            else if (p.Def.Stat == StatKind.Health) sumHealth += v;
            else sumMove += v;
        }
    }

    void Toast(string msg)
    {
        toast = msg;
        toastUntil = Time.unscaledTime + 1.4f;
    }

    // ==================================================================
    GUIStyle big, mid, small, tiny;
    Texture2D px;

    void EnsureStyles()
    {
        if (big != null) return;

        big = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold };
        mid = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
        small = new GUIStyle(GUI.skin.label) { fontSize = 15 };
        tiny = new GUIStyle(GUI.skin.label) { fontSize = 13 };

        px = new Texture2D(1, 1);
        px.SetPixel(0, 0, Color.white);
        px.Apply();
    }

    void OnGUI()
    {
        EnsureStyles();

        big.normal.textColor = new Color(0.55f, 0.92f, 1f);
        GUI.Label(new Rect(BoardX, 62, 700, 44), "构 筑 板", big);

        small.normal.textColor = new Color(0.6f, 0.75f, 0.85f);
        GUI.Label(new Rect(BoardX, 108, 820, 24),
            "拖手牌放上板；按住板上的积木可以再拖走改位置；右键把它拿回手上", small);

        DrawBoard();
        DrawHand();
        DrawStats();
        DrawDragging();

        if (Time.unscaledTime < toastUntil)
        {
            mid.normal.textColor = new Color(1f, 0.55f, 0.5f);
            GUI.Label(new Rect(BoardX, BoardY + N * Cell + 14, 400, 30), toast, mid);
        }
    }

    void DrawBoard()
    {
        GUI.color = new Color(0.06f, 0.09f, 0.14f, 0.95f);
        GUI.DrawTexture(new Rect(BoardX - 6, BoardY - 6, N * Cell + 12, N * Cell + 12), px);
        GUI.color = Color.white;

        for (int x = 0; x < N; x++)
        {
            for (int y = 0; y < N; y++)
            {
                var r = new Rect(BoardX + x * Cell, BoardY + y * Cell, Cell - 2, Cell - 2);
                int id = grid[x, y];

                if (id != 0)
                {
                    var p = placed.Find(q => q.Id == id);
                    var color = p != null ? p.Def.Color : new Color(0.5f, 0.5f, 0.5f);

                    GUI.color = color;
                    GUI.DrawTexture(r, px);
                    GUI.color = Color.white;

                    if (p != null)
                    {
                        tiny.normal.textColor = new Color(0f, 0f, 0f, 0.72f);
                        GUI.Label(new Rect(r.x + 4, r.y + 2, r.width - 8, 18), p.Def.DisplayName, tiny);
                    }
                }
                else
                {
                    GUI.color = new Color(0.13f, 0.17f, 0.23f, 0.9f);
                    GUI.DrawTexture(r, px);
                    GUI.color = Color.white;
                }
            }
        }

        // 拖动中的落点预览
        BlockDef previewDef = null;
        int previewRot = 0;

        if (dragIndex >= 0 && dragIndex < hand.Count)
        {
            previewDef = hand[dragIndex];
            previewRot = 0;
        }
        else if (dragPlaced != null)
        {
            previewDef = dragPlaced.Def;
            previewRot = dragPlaced.Rotation;
        }

        if (previewDef != null)
        {
            int ox, oy;
            if (DropOriginCentered(GuiMouse(), previewDef, previewRot, out ox, out oy))
            {
                bool ok = CanPlace(previewDef, previewRot, ox, oy);

                GUI.color = ok ? new Color(0.4f, 1f, 0.7f, 0.42f)
                               : new Color(1f, 0.35f, 0.35f, 0.42f);

                foreach (var c in GetCells(previewDef, previewRot))
                {
                    int gx = ox + c.x, gy = oy + c.y;
                    if (!In(gx, gy)) continue;
                    GUI.DrawTexture(new Rect(BoardX + gx * Cell, BoardY + gy * Cell,
                        Cell - 2, Cell - 2), px);
                }
                GUI.color = Color.white;
            }
        }

        // 右键拿回手牌
        var mm = Mouse.current;
        if (mm != null && mm.rightButton.wasPressedThisFrame)
            ReturnToHandAt(CellIndexX(GuiMouse().x), CellIndexY(GuiMouse().y));
    }

    void DrawHand()
    {
        mid.normal.textColor = new Color(0.55f, 0.92f, 1f);
        GUI.Label(new Rect(HandX, HandY - 32, 300, 26), "手上的积木（" + hand.Count + "）", mid);

        for (int i = 0; i < hand.Count; i++)
        {
            var def = hand[i];
            var r = HandRect(i);
            bool dragging = (i == dragIndex);

            GUI.color = dragging
                ? new Color(0.12f, 0.16f, 0.22f, 0.95f)
                : new Color(0.07f, 0.10f, 0.15f, 0.95f);
            GUI.DrawTexture(r, px);
            GUI.color = Color.white;

            GUI.color = def.Color;
            GUI.DrawTexture(new Rect(r.x, r.y, 4, r.height), px);
            GUI.color = Color.white;

            mid.normal.textColor = def.Color;
            GUI.Label(new Rect(r.x + 14, r.y + 8, 210, 24), def.DisplayName, mid);

            small.normal.textColor = new Color(0.75f, 0.85f, 0.92f);
            GUI.Label(new Rect(r.x + 14, r.y + 34, 230, 22),
                "+" + Mathf.Round(def.TotalValue) + StatUnit(def.Stat) + "　" + def.Size + " 格", small);
        }
    }

    void DrawStats()
    {
        float sx = HandX;
        float sy = HandY + 6 * HandStep + 24;

        mid.normal.textColor = new Color(0.55f, 0.92f, 1f);
        GUI.Label(new Rect(sx, sy, 300, 26), "当前属性", mid);

        int used = 0;
        for (int x = 0; x < N; x++)
            for (int y = 0; y < N; y++)
                if (grid[x, y] != 0) used++;

        small.normal.textColor = new Color(0.8f, 0.88f, 0.95f);
        GUI.Label(new Rect(sx, sy + 30, 300, 22), "已用格子 " + used + " / " + (N * N), small);
        GUI.Label(new Rect(sx, sy + 54, 300, 22), "伤害　+" + Mathf.Round(sumDamage) + "%", small);
        GUI.Label(new Rect(sx, sy + 78, 300, 22), "攻速　+" + Mathf.Round(sumAttackSpeed) + "%", small);
        GUI.Label(new Rect(sx, sy + 102, 300, 22), "生命　+" + Mathf.Round(sumHealth) + " 点", small);
        GUI.Label(new Rect(sx, sy + 126, 300, 22), "移速　+" + Mathf.Round(sumMove) + "%", small);

        tiny.normal.textColor = new Color(0.5f, 0.62f, 0.72f);
        GUI.Label(new Rect(sx, sy + 160, 320, 56),
            "拖手牌 → 放上板\n拖板上的块 → 改位置\n右键 → 拿回手上", tiny);
    }

    void DrawDragging()
    {
        BlockDef def = null;
        int rot = 0;

        if (dragIndex >= 0 && dragIndex < hand.Count) { def = hand[dragIndex]; }
        else if (dragPlaced != null) { def = dragPlaced.Def; rot = dragPlaced.Rotation; }

        if (def == null) return;

        // 中心对齐鼠标
        int w, h;
        Bounds(def, rot, out w, out h);

        Vector2 gp = GuiMouse();
        Vector2 blockTopLeft = gp - new Vector2(w * Cell / 2f, h * Cell / 2f);

        foreach (var c in GetCells(def, rot))
        {
            var r = new Rect(blockTopLeft.x + c.x * Cell, blockTopLeft.y + c.y * Cell,
                Cell - 2, Cell - 2);

            GUI.color = new Color(def.Color.r, def.Color.g, def.Color.b, 0.85f);
            GUI.DrawTexture(r, px);
            GUI.color = Color.white;
        }
    }
}
