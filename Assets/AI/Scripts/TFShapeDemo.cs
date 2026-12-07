// 积木摆放 · 可叠层 · 带属性
//
// 规则：
//   1. 形状是一串相对坐标
//   2. 每一格最多叠 maxStack 块
//   3. 每块积木按「格数 × 每格加成」提供属性
//
// 点手牌选中 → 点格子放下 → 右键拿起最上面那块

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class TFShapeDemo : MonoBehaviour
{
    // ---------------- 可调参数 ----------------

    [Header("棋盘")]
    [Tooltip("场地边长（改这个会清空已有积木）")]
    [Range(3, 8)] public int boardSize = 5;

    [Tooltip("一格最多叠几块")]
    [Range(1, 5)] public int maxStack = 3;

    [Header("布局")]
    public float cell = 72f;
    public float boardX = 120f;
    public float boardY = 150f;

    [Header("手牌")]
    public float handX = 620f;
    public float handY = 150f;
    public float handStep = 84f;

    [Header("属性加成（每格）")]
    public float perCellDamage = 3f;        // 每格 +3% 伤害
    public float perCellAttackSpeed = 2f;   // 每格 +2% 攻速
    public float perCellHealth = 8f;        // 每格 +8 点生命
    public float perCellMove = 1.5f;        // 每格 +1.5% 移速

    [Header("外观")]
    public Color fullColor = new Color(1f, 0.85f, 0.35f);
    public Color okColor = new Color(0.4f, 1f, 0.7f, 0.4f);
    public Color badColor = new Color(1f, 0.35f, 0.35f, 0.4f);

    [Header("开关")]
    [Tooltip("勾上就是常显；用 Tab 键可以随时切换")]
    public bool visibleWhenStart = false;

    [Tooltip("打开时是否暂停游戏（Time.timeScale = 0）")]
    public bool pauseGameWhileOpen = true;


    // ---------------- 属性类型 ----------------

    public enum Stat { Damage, AttackSpeed, Health, Move }

    static readonly string[] StatNames = { "伤害", "攻速", "生命", "移速" };


    // ---------------- 形状 ----------------

    class Shape
    {
        public string Name;
        public Vector2Int[] Cells;
        public Stat Kind;
        public Color Tint;

        public Shape(string n, Vector2Int[] c, Stat k, Color t)
        {
            Name = n; Cells = c; Kind = k; Tint = t;
        }
    }

    static readonly Shape[] AllShapes = new Shape[]
    {
        new Shape("单格", new Vector2Int[]{ new Vector2Int(0,0) },
                  Stat.Move, new Color(0.90f, 0.80f, 0.35f)),

        new Shape("两格", new Vector2Int[]{ new Vector2Int(0,0), new Vector2Int(1,0) },
                  Stat.AttackSpeed, new Color(0.35f, 0.85f, 0.95f)),

        new Shape("直角", new Vector2Int[]{ new Vector2Int(0,0), new Vector2Int(0,1), new Vector2Int(1,1) },
                  Stat.Health, new Color(0.45f, 0.85f, 0.55f)),

        new Shape("田字", new Vector2Int[]{ new Vector2Int(0,0), new Vector2Int(1,0), new Vector2Int(0,1), new Vector2Int(1,1) },
                  Stat.Damage, new Color(0.90f, 0.40f, 0.42f)),
    };


    // ---------------- 状态 ----------------

    List<int>[,] grid;
    int nextId = 1;
    int gridSize = -1;

    class Placed
    {
        public int Id;
        public int ShapeIndex;
        public Vector2Int Origin;
    }

    readonly List<Placed> placed = new List<Placed>();

    int[] hand = new int[4];
    int selected = -1;

    // 汇总后的属性
    /// <summary>当前棋盘上四类属性的合计（百分比用「几」表示：12 = +12%）。外部系统直接读这些。</summary>
    [Header("当前加成（运行时只读，不要手动改）")]
    [Tooltip("伤害加成，单位是百分比。12 表示 +12%")]
    public float sumDamage;
    [Tooltip("攻速加成，单位是百分比")]
    public float sumAttackSpeed;
    [Tooltip("生命加成，单位是点数，不是百分比")]
    public int sumHealth;
    [Tooltip("移速加成，单位是百分比")]
    public float sumMove;

    // —— 给战斗系统用的倍率（直接乘在原值上） ——
    public float DamageMul => 1f + sumDamage / 100f;
    public float AttackSpeedMul => 1f + sumAttackSpeed / 100f;
    public float MoveMul => 1f + sumMove / 100f;
    public int   BonusHealth => sumHealth;

    // —— 单例，方便别处直接拿 ——
    public static TFShapeDemo Instance;


    void Start()
    {
        EnsureGrid();
        hand[0] = 0;
        hand[1] = 1;
        hand[2] = 2;
        hand[3] = 3;

        Instance = this;
        visible = visibleWhenStart;
        if (visible) ApplyPause();
    }

    bool visible;

    void Toggle()
    {
        visible = !visible;
        if (visible) ApplyPause();
        else ReleasePause();
    }

    void ApplyPause()
    {
        if (pauseGameWhileOpen) Time.timeScale = 0f;
    }

    void ReleasePause()
    {
        if (pauseGameWhileOpen) Time.timeScale = 1f;
    }

    void OnDisable()
    {
        ReleasePause();
    }

    void EnsureGrid()
    {
        if (grid != null && gridSize == boardSize) return;

        grid = new List<int>[boardSize, boardSize];
        for (int x = 0; x < boardSize; x++)
            for (int y = 0; y < boardSize; y++)
                grid[x, y] = new List<int>();

        gridSize = boardSize;
        placed.Clear();
        selected = -1;
        RecalcStats();
    }

    void OnValidate()
    {
        if (Application.isPlaying && grid != null && gridSize != boardSize)
            EnsureGrid();
    }


    // ---------------- 属性计算 ----------------

    float PerCell(Stat s)
    {
        switch (s)
        {
            case Stat.Damage: return perCellDamage;
            case Stat.AttackSpeed: return perCellAttackSpeed;
            case Stat.Health: return perCellHealth;
            default: return perCellMove;
        }
    }

    // 一块积木提供的加成 = 格数 × 每格值
    float ValueOf(Shape s) { return s.Cells.Length * PerCell(s.Kind); }

    // 全量重算：放一块、拿一块都调它
    void RecalcStats()
    {
        sumDamage = sumAttackSpeed = sumMove = 0f; sumHealth = 0;

        foreach (var p in placed)
        {
            var s = AllShapes[p.ShapeIndex];
            float v = ValueOf(s);

            switch (s.Kind)
            {
                case Stat.Damage: sumDamage += v; break;
                case Stat.AttackSpeed: sumAttackSpeed += v; break;
                case Stat.Health: sumHealth += Mathf.RoundToInt(v); break;
                case Stat.Move: sumMove += v; break;
            }
        }
    }


    // ---------------- 核心规则 ----------------

    bool CanPlace(int shapeIndex, Vector2Int origin, out string why)
    {
        why = "";

        foreach (var c in AllShapes[shapeIndex].Cells)
        {
            int x = origin.x + c.x;
            int y = origin.y + c.y;

            if (x < 0 || x >= boardSize || y < 0 || y >= boardSize) { why = "出界"; return false; }
            if (grid[x, y].Count >= maxStack) { why = "这格叠满了"; return false; }
        }
        return true;
    }

    bool CanPlace(int shapeIndex, Vector2Int origin)
    {
        string _;
        return CanPlace(shapeIndex, origin, out _);
    }


    void PlaceShape(int shapeIndex, Vector2Int origin)
    {
        if (!CanPlace(shapeIndex, origin)) return;

        var p = new Placed { Id = nextId++, ShapeIndex = shapeIndex, Origin = origin };

        foreach (var c in AllShapes[shapeIndex].Cells)
            grid[origin.x + c.x, origin.y + c.y].Add(p.Id);

        placed.Add(p);
        RecalcStats();
    }

    void LiftTop(int x, int y)
    {
        if (x < 0 || x >= boardSize || y < 0 || y >= boardSize) return;

        var stack = grid[x, y];
        if (stack.Count == 0) return;

        int id = stack[stack.Count - 1];
        var p = placed.Find(q => q.Id == id);
        if (p == null) return;

        foreach (var c in AllShapes[p.ShapeIndex].Cells)
            grid[p.Origin.x + c.x, p.Origin.y + c.y].Remove(id);

        placed.Remove(p);
        RecalcStats();

        for (int i = 0; i < hand.Length; i++)
            if (hand[i] < 0) { hand[i] = p.ShapeIndex; break; }
    }


    // ---------------- 输入 ----------------

    Vector2 MouseGui()
    {
        Vector2 sp = Mouse.current.position.ReadValue();
        return new Vector2(sp.x, Screen.height - sp.y);
    }

    void Update()
    {
        if (Mouse.current == null) return;

        // Tab 开关
        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
        {
            Toggle();
            return;
        }

        if (!visible) return;

        EnsureGrid();

        Vector2 m = MouseGui();

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            for (int i = 0; i < hand.Length; i++)
            {
                if (hand[i] < 0) continue;
                if (HandRect(i).Contains(m)) { selected = (selected == i ? -1 : i); return; }
            }

            if (selected >= 0)
            {
                int cx = Mathf.FloorToInt((m.x - boardX) / cell);
                int cy = Mathf.FloorToInt((m.y - boardY) / cell);

                if (cx >= 0 && cx < boardSize && cy >= 0 && cy < boardSize
                    && CanPlace(hand[selected], new Vector2Int(cx, cy)))
                {
                    PlaceShape(hand[selected], new Vector2Int(cx, cy));
                    hand[selected] = -1;
                    selected = -1;
                }
            }
        }

        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            int cx = Mathf.FloorToInt((m.x - boardX) / cell);
            int cy = Mathf.FloorToInt((m.y - boardY) / cell);
            LiftTop(cx, cy);
        }
    }


    // ---------------- 绘制 ----------------

    Rect HandRect(int i) { return new Rect(handX, handY + i * handStep, 240, 70); }

    GUIStyle title, small, tiny, statStyle, big;
    Texture2D px;

    void EnsureStyles()
    {
        if (px == null) { px = new Texture2D(1, 1); px.SetPixel(0, 0, Color.white); px.Apply(); }
        if (title == null) title = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold };
        if (small == null) small = new GUIStyle(GUI.skin.label) { fontSize = 15 };
        if (tiny == null) tiny = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.UpperRight };
        if (statStyle == null) statStyle = new GUIStyle(GUI.skin.label) { fontSize = 17 };
        if (big == null) big = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
    }

    void Fill(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, px);
        GUI.color = Color.white;
    }

    void StatRow(float x, float y, string label, float value, string unit, Color tint)
    {
        Fill(new Rect(x, y + 4, 4, 20), tint);
        GUI.Label(new Rect(x + 12, y, 120, 26), label, statStyle);
        GUI.Label(new Rect(x + 120, y, 200, 26), "+" + Mathf.Round(value) + unit, big);
    }

    void OnGUI()
    {
        EnsureStyles();

        if (!visible) return;

        EnsureGrid();

        // 整屏暗底，盖住后面的游戏画面
        Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.02f, 0.03f, 0.05f, 0.88f));

        GUI.Label(new Rect(boardX, 62, 700, 40), "积木摆放 · 可叠 " + maxStack + " 层", title);
        GUI.Label(new Rect(boardX, 100, 780, 24), "点手牌选中 → 点格子放下 → 右键拿走最上面一块　（Tab 关闭）", small);

        float by = boardY;
        float hx = handX;
        float hy = handY;

        Fill(new Rect(boardX - 6, by - 6, boardSize * cell + 12, boardSize * cell + 12), new Color(0.06f, 0.09f, 0.14f, 1f));

        // 场地
        for (int y = 0; y < boardSize; y++)
        {
            for (int x = 0; x < boardSize; x++)
            {
                var r = new Rect(boardX + x * cell, by + y * cell, cell - 3, cell - 3);
                var stack = grid[x, y];

                if (stack.Count == 0)
                {
                    Fill(r, new Color(0.13f, 0.17f, 0.23f, 0.9f));
                    continue;
                }

                int topId = stack[stack.Count - 1];
                var p = placed.Find(q => q.Id == topId);
                Color tint = p != null ? AllShapes[p.ShapeIndex].Tint : Color.gray;

                float k = 0.45f + 0.55f * (stack.Count / (float)Mathf.Max(1, maxStack));
                Fill(r, new Color(tint.r * k, tint.g * k, tint.b * k, 1f));

                if (stack.Count > 1)
                {
                    GUI.color = stack.Count >= maxStack ? fullColor : Color.white;
                    GUI.Label(new Rect(r.x, r.y + 2, r.width - 6, 20), "×" + stack.Count, tiny);
                    GUI.color = Color.white;
                }
            }
        }

        // 落点预览
        if (selected >= 0)
        {
            Vector2 m = MouseGui();
            int cx = Mathf.FloorToInt((m.x - boardX) / cell);
            int cy = Mathf.FloorToInt((m.y - by) / cell);

            if (cx >= 0 && cx < boardSize && cy >= 0 && cy < boardSize)
            {
                string why;
                bool ok = CanPlace(hand[selected], new Vector2Int(cx, cy), out why);

                foreach (var c in AllShapes[hand[selected]].Cells)
                {
                    int gx = cx + c.x, gy = cy + c.y;
                    if (gx < 0 || gx >= boardSize || gy < 0 || gy >= boardSize) continue;
                    var r = new Rect(boardX + gx * cell, by + gy * cell, cell - 3, cell - 3);
                    Fill(r, ok ? okColor : badColor);
                }

                if (!ok && why != "")
                    GUI.Label(new Rect(boardX, by + boardSize * cell + 14, 400, 24), "放不下：" + why, small);
            }
        }

        // 手牌
        GUI.Label(new Rect(hx, hy - 34, 300, 26), "手牌", small);
        for (int i = 0; i < hand.Length; i++)
        {
            var r = HandRect(i);

            if (hand[i] < 0)
            {
                Fill(r, new Color(0.10f, 0.13f, 0.18f, 0.7f));
                GUI.Label(new Rect(r.x + 14, r.y + 22, 200, 24), "（空）", small);
                continue;
            }

            var s = AllShapes[hand[i]];
            Fill(r, selected == i ? new Color(0.20f, 0.30f, 0.40f, 1f) : new Color(0.14f, 0.19f, 0.26f, 1f));
            Fill(new Rect(r.x, r.y, 4, r.height), s.Tint);

            GUI.Label(new Rect(r.x + 14, r.y + 6, 200, 24), s.Name, small);
            GUI.Label(new Rect(r.x + 14, r.y + 28, 220, 22),
                s.Cells.Length + " 格 · " + StatNames[(int)s.Kind] + " +" + Mathf.Round(ValueOf(s)) +
                (s.Kind == Stat.Health ? "" : "%"), small);
        }

        // 属性面板
        float sx = hx;
        float sy = hy + 4 * handStep + 16;

        Fill(new Rect(sx - 8, sy - 10, 340, 176), new Color(0.10f, 0.13f, 0.18f, 0.95f));
        GUI.Label(new Rect(sx, sy, 300, 28), "当前属性", big);

        StatRow(sx, sy + 34, "伤害", sumDamage, "%", AllShapes[3].Tint);
        StatRow(sx, sy + 64, "攻速", sumAttackSpeed, "%", AllShapes[1].Tint);
        StatRow(sx, sy + 94, "生命", sumHealth, "", AllShapes[2].Tint);
        StatRow(sx, sy + 124, "移速", sumMove, "%", AllShapes[0].Tint);

        // 底部统计
        int layerSum = 0, fullCells = 0;
        for (int x = 0; x < boardSize; x++)
            for (int y = 0; y < boardSize; y++)
            {
                layerSum += grid[x, y].Count;
                if (grid[x, y].Count >= maxStack) fullCells++;
            }

        float fy = by + boardSize * cell + 14;
        GUI.Label(new Rect(boardX, fy, 460, 24),
            "总层数 " + layerSum + " / " + (boardSize * boardSize * maxStack) +
            "　叠满 " + fullCells + " 格　放下 " + placed.Count + " 块", small);
    }
}
