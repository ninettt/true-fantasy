// 积木摆放逻辑：从卡片池抽取积木、放到棋盘、汇总属性。
// 操作：点击手牌选中，点击棋盘放下，右键拿起最上层积木，按 Tab 显示/隐藏界面。

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class TFShapeDemo : MonoBehaviour
{
    Player player;
    // =====================================================================
    // Inspector 设置：平时主要调整这一组
    // =====================================================================

    [Header("常用调整 / 棋盘规则")]
    [Tooltip("棋盘边长。运行时修改会清空棋盘上的积木。")]
    [Range(3, 8)] public int boardSize;

    [Tooltip("同一格最多叠放的积木层数。")]
    [Range(1, 5)] public int maxStack;

    [Header("常用调整 / 卡片与手牌")]
    [Tooltip("把 TFShapeCardData 卡片资产拖到列表。每张卡的 Copies 和 Draw Weight 决定抽取概率。")]
    public List<TFShapeCardData> cardPool = new List<TFShapeCardData>();

    [Tooltip("开局手牌槽数量。每种积木的总份数在对应卡片资产的 Copies 中设置。")]
    [Range(1, 5)] public int handSize;

    [Header("常用调整 / 显示与暂停")]
    [Tooltip("勾选后开局显示界面；不勾选时开局隐藏，按 Tab 显示或隐藏。")]
    public bool visibleWhenStart = false;

    [Tooltip("界面显示时是否暂停游戏。关闭界面会恢复 Time.timeScale 为 1。")]
    public bool pauseGameWhileOpen = true;

    // =====================================================================
    // Inspector 设置：只有要改画面排布或颜色时再调整
    // =====================================================================

    [Header("按需调整 / 界面布局")]
    [Tooltip("棋盘单格大小，以及棋盘在 Canvas 上的位置（参考分辨率坐标）。")]
    public float cell = 72f;
    public float boardX = 120f;
    public float boardY = 150f;

    [Tooltip("手牌区域在 Canvas 上的位置和卡片行距（参考分辨率坐标）。")]
    public float handX = 620f;
    public float handY = 150f;
    public float handStep = 84f;

    [Header("按需调整 / 界面颜色")]
    [Tooltip("棋盘格叠满时的数字颜色。")]
    public Color fullColor = new Color(1f, 0.85f, 0.35f);
    [Tooltip("选中积木可以放下时的预览颜色。")]
    public Color okColor = new Color(0.4f, 1f, 0.7f, 0.4f);
    [Tooltip("选中积木不能放下时的预览颜色。")]
    public Color badColor = new Color(1f, 0.35f, 0.35f, 0.4f);


    // =====================================================================
    // 运行时属性汇总：自动计算，通常只查看，不要手动填写
    // =====================================================================

    public enum Stat { Damage, AttackSpeed, Health, Move }

    /// <summary>棋盘上积木提供的属性合计；百分比属性以 12 表示 +12%。</summary>
    [Header("运行时结果 / 自动计算")]
    [Tooltip("伤害加成百分比。12 表示 +12%。")]
    public float sumDamage;
    [Tooltip("攻速加成百分比。")]
    public float sumAttackSpeed;
    [Tooltip("生命加成点数，不是百分比。")]
    public int sumHealth;
    [Tooltip("移速加成百分比。")]
    public float sumMove;

    // 战斗系统可直接读取的倍率：原值 × 倍率。
    public float DamageMul => 1f + sumDamage / 100f;
    public float AttackSpeedMul => 1f + sumAttackSpeed / 100f;
    public float MoveMul => 1f + sumMove / 100f;
    public int BonusHealth => sumHealth;


    // =====================================================================
    // 程序内部状态：自动维护，不要在 Inspector 或其他脚本里修改
    // =====================================================================

    // 单例入口，其他系统可用 TFShapeDemo.Instance 读取当前演示对象。
    public static TFShapeDemo Instance;

    [SerializeField, Tooltip("由 Canvas 生成菜单自动绑定。不要手动更换。")]
    TFShapeDemoCanvasView canvasView;

    // 每个格子记录目前叠放的积木编号；格子索引范围是 0 到 boardSize-1。
    List<int>[,] grid;
    int nextId = 1;
    int gridSize = -1;

    class Placed
    {
        public int Id;
        public TFShapeCardData Card;
        public Vector2Int Origin;
    }

    readonly List<Placed> placed = new List<Placed>();

    // hand 是当前手牌；remainingCopies 是尚未抽到手牌或放到棋盘上的库存。
    TFShapeCardData[] hand;
    readonly Dictionary<TFShapeCardData, int> remainingCopies = new Dictionary<TFShapeCardData, int>();
    int selected = -1;
    bool visible;


    // =====================================================================
    // 给界面和其他脚本读取的状态
    // =====================================================================

    public int BoardSize => boardSize;
    public int MaxStack => maxStack;
    public int PlacedCount => placed.Count;
    public int HandCount => hand != null ? hand.Length : Mathf.Clamp(handSize, 1, 5);

    public TFShapeCardData HandCardAt(int slot) =>
        hand != null && slot >= 0 && slot < hand.Length ? hand[slot] : null;

    public static string StatName(Stat stat)
    {
        switch (stat)
        {
            case Stat.Damage: return "伤害";
            case Stat.AttackSpeed: return "攻速";
            case Stat.Health: return "生命";
            default: return "移速";
        }
    }

    // 卡片总加成 = 形状格数 × 卡片资产里的每格加成。
    public static float CardValue(TFShapeCardData card) =>
        card == null || card.cells == null ? 0f : card.cells.Count * card.valuePerCell;

    public int StackCountAt(int x, int y)
    {
        if (grid == null || x < 0 || x >= boardSize || y < 0 || y >= boardSize) return 0;
        return grid[x, y].Count;
    }

    public Color StackTintAt(int x, int y)
    {
        int count = StackCountAt(x, y);
        if (count == 0) return new Color(.13f, .17f, .23f, .9f);

        int topId = grid[x, y][count - 1];
        var p = placed.Find(q => q.Id == topId);
        Color tint = p != null && p.Card != null ? p.Card.tint : Color.gray;
        float brightness = .45f + .55f * (count / (float)Mathf.Max(1, maxStack));
        return new Color(tint.r * brightness, tint.g * brightness, tint.b * brightness, 1f);
    }

    public int TotalLayers
    {
        get
        {
            int total = 0;
            if (grid == null) return total;
            for (int x = 0; x < boardSize; x++)
                for (int y = 0; y < boardSize; y++)
                    total += grid[x, y].Count;
            return total;
        }
    }

    public int FullCellCount
    {
        get
        {
            int total = 0;
            if (grid == null) return total;
            for (int x = 0; x < boardSize; x++)
                for (int y = 0; y < boardSize; y++)
                    if (grid[x, y].Count >= maxStack) total++;
            return total;
        }
    }


    // =====================================================================
    // Unity 生命周期与界面开关
    // =====================================================================

    void Start()
    {
        player = GameManager.instance.player;
        // 找到子对象上的 Canvas 界面并绑定本脚本。
        if (canvasView == null) canvasView = GetComponentInChildren<TFShapeDemoCanvasView>(true);
        if (canvasView == null) Debug.LogWarning("请在 Hierarchy 中为 TFShapeDemo 生成 Canvas。", this);
        if (canvasView != null) canvasView.Bind(this);

        // Inspector 卡片池为空时，尝试读取 Resources/ShapeCards 下的卡片资产。
        if (cardPool == null) cardPool = new List<TFShapeCardData>();
        bool hasCard = false;
        foreach (var card in cardPool) if (card != null) { hasCard = true; break; }
        if (!hasCard) cardPool.AddRange(Resources.LoadAll<TFShapeCardData>("ShapeCards"));

        // 按库存初始化随机手牌和棋盘。
        handSize = Mathf.Clamp(handSize, 1, 5);
        hand = new TFShapeCardData[handSize];
        ResetInventory();
        for (int i = 0; i < hand.Length; i++) hand[i] = DrawCard();

        EnsureGrid();
        if (canvasView != null) canvasView.EnsureHandSize(hand.Length, handStep, handY);

        Instance = this;
        visible = visibleWhenStart;
        if (canvasView != null) canvasView.SetVisible(visible);
        if (visible) ApplyPause();
    }

    // Tab 调用此方法切换界面。外部脚本若要控制界面，应通过公开接口扩展这里，
    // 不要直接改 canvasView，否则显示状态和暂停状态会不同步。
    public void Toggle()
    {
        if (canvasView == null) return;
        visible = !visible;
        canvasView.SetVisible(visible);
        if (visible) ApplyPause();
        else 
        {
            player.healthSlider.value = (float)player.Health / player.MaxHealth;
            GameManager.instance.ResumeGame();
            ReleasePause();
        }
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
        visible = false;
        if (canvasView != null) canvasView.SetVisible(false);
        ReleasePause();
    }

    void OnValidate()
    {
        // 运行时改棋盘边长时重建棋盘；旧积木会清空。
        if (Application.isPlaying && grid != null && gridSize != boardSize)
            EnsureGrid();
    }


    // =====================================================================
    // 卡片库存与随机抽取
    // =====================================================================

    void ResetInventory()
    {
        remainingCopies.Clear();
        foreach (var card in UniqueCards())
            remainingCopies[card] = Mathf.Max(0, card.copies);
    }

    List<TFShapeCardData> UniqueCards()
    {
        var result = new List<TFShapeCardData>();
        if (cardPool == null) return result;
        foreach (var card in cardPool)
            if (card != null && !result.Contains(card)) result.Add(card);
        return result;
    }

    // 每次抽取的权重 = 卡片 Draw Weight × 该卡剩余份数。
    TFShapeCardData DrawCard()
    {
        float total = 0f;
        foreach (var card in UniqueCards())
        {
            int copies;
            if (card.drawWeight > 0f && remainingCopies.TryGetValue(card, out copies) && copies > 0)
                total += card.drawWeight * copies;
        }
        if (total <= 0f) return null;

        float roll = Random.value * total;
        foreach (var card in UniqueCards())
        {
            int copies;
            if (card.drawWeight <= 0f || !remainingCopies.TryGetValue(card, out copies) || copies <= 0) continue;
            roll -= card.drawWeight * copies;
            if (roll > 0f) continue;
            remainingCopies[card] = copies - 1;
            return card;
        }
        return null;
    }

    void ReturnToInventory(TFShapeCardData card)
    {
        if (card == null) return;
        int copies;
        remainingCopies.TryGetValue(card, out copies);
        remainingCopies[card] = copies + 1;
    }

    // 刷新时先返还手牌，再按当前剩余库存重新抽取；棋盘上的积木不返还。
    public void RefreshHand()
    {
        if (hand == null) return;
        for (int i = 0; i < hand.Length; i++) ReturnToInventory(hand[i]);
        for (int i = 0; i < hand.Length; i++) hand[i] = DrawCard();
        selected = -1;
    }

    public void SelectHandCard(int slot)
    {
        if (hand == null || slot < 0 || slot >= hand.Length || hand[slot] == null) return;
        selected = selected == slot ? -1 : slot;
    }

    public void PlaceSelectedAt(int x, int y)
    {
        if (hand == null || selected < 0 || selected >= hand.Length || hand[selected] == null) return;
        var card = hand[selected];
        if (!CanPlace(card, new Vector2Int(x, y))) return;
        PlaceShape(card, new Vector2Int(x, y));
        hand[selected] = null;
        selected = -1;
    }


    // =====================================================================
    // 棋盘、摆放规则和属性计算
    // =====================================================================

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
        if (canvasView != null) canvasView.EnsureBoardSize(boardSize, cell);
    }

    void RecalcStats()
    {
        sumDamage = sumAttackSpeed = sumMove = 0f;
        sumHealth = 0;

        foreach (var p in placed)
        {
            var card = p.Card;
            if (card == null) continue;
            float value = CardValue(card);

            switch (card.stat)
            {
                case Stat.Damage: sumDamage += value; break;
                case Stat.AttackSpeed: sumAttackSpeed += value; break;
                case Stat.Health: sumHealth += Mathf.RoundToInt(value); break;
                case Stat.Move: sumMove += value; break;
            }
        }
    }

    bool CanPlace(TFShapeCardData card, Vector2Int origin, out string why)
    {
        why = "";
        if (card == null || card.cells == null || card.cells.Count == 0)
        {
            why = "卡片没有形状";
            return false;
        }

        for (int i = 0; i < card.cells.Count; i++)
        {
            var c = card.cells[i];
            for (int j = 0; j < i; j++)
                if (card.cells[j] == c) { why = "形状坐标有重复"; return false; }

            int x = origin.x + c.x;
            int y = origin.y + c.y;
            if (x < 0 || x >= boardSize || y < 0 || y >= boardSize) { why = "出界"; return false; }
            if (grid[x, y].Count >= maxStack) { why = "这格叠满了"; return false; }
        }
        return true;
    }

    bool CanPlace(TFShapeCardData card, Vector2Int origin)
    {
        string _;
        return CanPlace(card, origin, out _);
    }

    void PlaceShape(TFShapeCardData card, Vector2Int origin)
    {
        if (!CanPlace(card, origin)) return;

        var p = new Placed { Id = nextId++, Card = card, Origin = origin };
        foreach (var c in card.cells)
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

        foreach (var c in p.Card.cells)
            grid[p.Origin.x + c.x, p.Origin.y + c.y].Remove(id);

        placed.Remove(p);
        RecalcStats();

        // 拿起的积木回到第一个空手牌槽；手牌已满时放回库存。
        for (int i = 0; i < hand.Length; i++)
            if (hand[i] == null) { hand[i] = p.Card; return; }
        ReturnToInventory(p.Card);
    }


    // =====================================================================
    // 鼠标输入与界面刷新：通常不需要调整
    // =====================================================================

    void Update()
    {
        if (!visible || canvasView == null) return;
        EnsureGrid();

        int hoverX = -1;
        int hoverY = -1;
        bool previewOk = false;
        string why = "";
        Vector2 pointer = Vector2.zero;

        if (Mouse.current != null)
        {
            pointer = Mouse.current.position.ReadValue();

            if (Mouse.current.rightButton.wasPressedThisFrame
                && canvasView.TryBoardCell(pointer, out int liftX, out int liftY))
            {
                LiftTop(liftX, liftY);
            }

            if (canvasView.TryBoardCell(pointer, out hoverX, out hoverY) && selected >= 0 && selected < hand.Length && hand[selected] != null)
                previewOk = CanPlace(hand[selected], new Vector2Int(hoverX, hoverY), out why);
        }

        canvasView.Refresh(this, selected, hoverX, hoverY, previewOk, why);
    }

    void OnGUI()
    {
        if (canvasView == null) return;
        Event e = Event.current;
        if (e.type != EventType.KeyDown || e.keyCode != KeyCode.Tab) return;
        Toggle();
        e.Use();
    }
}
