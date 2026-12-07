// 《真实幻想》主循环：建场景、刷怪、波次、判输赢。
//
// 一局：活过 N 波就赢；血空了就输。
// 场景里只要有一个挂着本脚本的空物体（用菜单「True Fantasy / 建垂直切片场景」生成）。

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class TFGame : MonoBehaviour
{
    public static TFGame Instance { get; private set; }

    public enum State { Waiting, Playing, Upgrade, Won, Lost }

    [Header("玩家")]
    public int startHealth = 100;

    [Header("波次")]
    public int totalWaves = 5;
    public float waveDuration = 22f;      // 每波持续多久
    public float waveBreak = 2.5f;        // 波与波之间喘口气
    public int baseCount = 6;             // 第一波几个
    public int countStep = 3;             // 每波多几个
    public int maxAlive = 45;             // 场上最多同时存在

    [Header("敌人强度")]
    public int baseHp = 3;
    public float baseSpeed = 1.6f;
    public float hpStepPerWave = 1f;
    public float speedStepPerWave = 0.10f;

    [Header("场地")]
    public float spawnRadius = 13f;

    // ---- 运行时 ----
    public TFPlayer Player { get; private set; }
    public State CurrentState { get; private set; } = State.Waiting;
    public int Wave { get; private set; }
    public float BreakLeft;
    public float WaveTimeLeft { get; private set; }
    public float Elapsed { get; private set; }
    public int Kills { get; private set; }

    readonly List<TFEnemy> alive = new List<TFEnemy>();

    Transform gridRoot;
    float nextSpawnAllowed;
    float breakUntil;
    int spawnedThisWave;

    // ------------------------------------------------------------------
    void Awake()
    {
        Instance = this;
        TFSound.Init(gameObject);
        BuildWorld();
    }

    void Start()
    {
        // 不直接开打：先停在"起始房"，等玩家按键。
        CurrentState = State.Waiting;
    }

    /// <summary>玩家在起始房按了 E。</summary>
    void StartRun()
    {
        Time.timeScale = 1f;
        Wave = 0;
        TFSound.Play(TFSound.Kind.Start);
        CurrentState = State.Playing;
        StartWave(1);
    }

    void BuildWorld()
    {
        // 网格地面
        gridRoot = new GameObject("Grid").transform;
        gridRoot.position = Vector3.zero;

        const float extent = 26f;
        const float step = 1.5f;
        int n = Mathf.RoundToInt(extent * 2f / step);
        var thin = new Color(0.10f, 0.35f, 0.42f, 0.30f);

        for (int i = 0; i <= n; i++)
        {
            float p = -extent + i * step;

            var h = new GameObject("h");
            h.transform.SetParent(gridRoot, false);
            var lr = h.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.SetPosition(0, new Vector3(-extent, p, 0f));
            lr.SetPosition(1, new Vector3(extent, p, 0f));
            lr.material = TFArt.LineMat;
            lr.startColor = lr.endColor = thin;
            lr.startWidth = lr.endWidth = 0.02f;

            var v = new GameObject("v");
            v.transform.SetParent(gridRoot, false);
            var lr2 = v.AddComponent<LineRenderer>();
            lr2.useWorldSpace = true;
            lr2.positionCount = 2;
            lr2.SetPosition(0, new Vector3(p, -extent, 0f));
            lr2.SetPosition(1, new Vector3(p, extent, 0f));
            lr2.material = TFArt.LineMat;
            lr2.startColor = lr2.endColor = thin;
            lr2.startWidth = lr2.endWidth = 0.02f;
        }

        // 玩家
        var pgo = new GameObject("Player");
        pgo.transform.position = Vector3.zero;
        Player = pgo.AddComponent<TFPlayer>();
        Player.maxHealth = startHealth;
    }

    // ------------------------------------------------------------------
    void Update()
    {
        // ---------- 起始房：等按键 ----------
        if (CurrentState == State.Waiting)
        {
            var kb0 = Keyboard.current;
            if (kb0 != null && kb0.eKey.wasPressedThisFrame) StartRun();
            return;
        }

        // ---------- 三选一：等选择 ----------
        if (CurrentState == State.Upgrade)
        {
            var kb1 = Keyboard.current;
            if (kb1 != null)
            {
                if (kb1.digit1Key.wasPressedThisFrame) PickUpgrade(0);
                else if (kb1.digit2Key.wasPressedThisFrame) PickUpgrade(1);
                else if (kb1.digit3Key.wasPressedThisFrame) PickUpgrade(2);
            }
            return;
        }

        if (CurrentState != State.Playing) return;

        Elapsed += Time.deltaTime;

        // 清理死掉的引用
        alive.RemoveAll(e => e == null);

        // 弧光扫一圈
        BladeSweep();

        // 波间歇
        if (breakUntil > Time.time)
        {
            // 注意：这里绝对不能写 WaveTimeLeft。
            // 上一版把 break 的剩余时间塞进了 WaveTimeLeft，
            // 结果每波只活 2.5 秒就跳下一波。
            BreakLeft = breakUntil - Time.time;
            return;
        }
        BreakLeft = 0f;

        WaveTimeLeft -= Time.deltaTime;

        // 本波还要刷多少
        int quota = baseCount + (Wave - 1) * countStep;
        if (spawnedThisWave < quota &&
            alive.Count < maxAlive &&
            Time.time >= nextSpawnAllowed)
        {
            SpawnOne();
            spawnedThisWave++;
            nextSpawnAllowed = Time.time + 0.28f;
        }

        // 本波结束
        if (WaveTimeLeft <= 0f)
        {
            if (Wave >= totalWaves)
            {
                // 最后一波：等场上清空才判定胜利
                if (alive.Count == 0) Win();
            }
            else
            {
                // 波间不再直接开打，先给三选一。
                // 一定要把时间冻住：敌人和子弹的 Update 不受本脚本管，
                // 光 return 是拦不住它们的。
                Time.timeScale = 0f;
                RollUpgrades();
                CurrentState = State.Upgrade;
            }
        }

        // 清理跑太远的（防止越积越多）
        foreach (var e in alive)
        {
            if (e == null) continue;
            if (Vector2.Distance(e.transform.position, Player.transform.position) > 34f)
            {
                Destroy(e.gameObject);
            }
        }
    }

    // ------------------------------------------------------------------
    // ------------------------------------------------------------------
    // 升级三选一

    /// <summary>本轮的三个选项（存的是 id，见 UpgradeName）。</summary>
    public readonly List<int> UpgradeChoices = new List<int>();

    public static string UpgradeName(int id)
    {
        switch (id)
        {
            case 0: return "过载弹头";
            case 1: return "加速线圈";
            case 2: return "冗余内存";
            case 3: return "延展力场";
            default: return "轻量化";
        }
    }

    public static string UpgradeDesc(int id)
    {
        switch (id)
        {
            case 0: return "伤害 +20%";
            case 1: return "攻速 +15%";
            case 2: return "血上限 +15\n并回满这部分";
            case 3: return "弧光半径 +0.2";
            default: return "移动速度 +10%";
        }
    }

    static Color UpgradeColor(int id)
    {
        switch (id)
        {
            case 0: return new Color(1f, 0.45f, 0.45f);
            case 1: return new Color(1f, 0.82f, 0.4f);
            case 2: return new Color(0.5f, 1f, 0.72f);
            case 3: return new Color(0.5f, 0.85f, 1f);
            default: return new Color(0.8f, 0.7f, 1f);
        }
    }

    public static Color UpgradeTint(int id) { return UpgradeColor(id); }

    void RollUpgrades()
    {
        var pool = new List<int> { 0, 1, 2, 3, 4 };

        // 洗牌
        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int t = pool[i]; pool[i] = pool[j]; pool[j] = t;
        }

        UpgradeChoices.Clear();
        for (int i = 0; i < 3; i++) UpgradeChoices.Add(pool[i]);
    }

    void PickUpgrade(int index)
    {
        if (index < 0 || index >= UpgradeChoices.Count) return;

        ApplyUpgrade(UpgradeChoices[index]);
        TFSound.Play(TFSound.Kind.Pick);

        Time.timeScale = 1f;
        CurrentState = State.Playing;
        StartWave(Wave + 1);
    }

    void ApplyUpgrade(int id)
    {
        if (Player == null) return;

        switch (id)
        {
            case 0: Player.damageMul += 0.20f; break;
            case 1: Player.attackSpeedMul += 0.15f; break;
            case 2: Player.AddMaxHealth(15); break;
            case 3: Player.bladeRadius += 0.20f; break;
            case 4: Player.speedMul += 0.10f; break;
        }
    }

    void StartWave(int wave)
    {
        Wave = wave;
        spawnedThisWave = 0;
        WaveTimeLeft = waveDuration;
        breakUntil = Time.time + (wave > 1 ? waveBreak : 0f);
        nextSpawnAllowed = Time.time + 0.3f;
    }

    void SpawnOne()
    {
        // 波数越高，越可能出现远程和自爆
        float r = Random.value;
        TFEnemyKind kind = TFEnemyKind.Chaser;

        float rangedChance = Mathf.Clamp01(0.10f + Wave * 0.06f);
        float bomberChance = Mathf.Clamp01(0.05f + Wave * 0.05f);

        if (r < rangedChance) kind = TFEnemyKind.Ranged;
        else if (r < rangedChance + bomberChance) kind = TFEnemyKind.Bomber;

        int hp = baseHp + Mathf.RoundToInt((Wave - 1) * hpStepPerWave);
        float speed = baseSpeed + (Wave - 1) * speedStepPerWave;
        if (kind == TFEnemyKind.Bomber) speed *= 1.25f;
        if (kind == TFEnemyKind.Ranged) speed *= 0.85f;

        var go = new GameObject("Enemy_" + kind);
        go.transform.position = RingPos();
        var e = go.AddComponent<TFEnemy>();
        e.Setup(kind, hp, speed);

        alive.Add(e);
    }

    Vector3 RingPos()
    {
        // 从屏幕外一圈刷，但不要正好在玩家背后贴脸
        float a = Random.Range(0f, Mathf.PI * 2f);
        float r = Random.Range(spawnRadius * 0.75f, spawnRadius);
        return Player.transform.position + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
    }

    // ------------------------------------------------------------------
    void BladeSweep()
    {
        if (Player == null || Player.IsDead) return;

        int dmg = Mathf.Max(1, Mathf.RoundToInt(Player.bladeDamage * Player.damageMul));
        float interval = Player.EffectiveInterval;

        for (int i = 0; i < alive.Count; i++)
        {
            var e = alive[i];
            if (e == null) continue;

            // 刀每帧扫一次，靠每个敌人自己的冷却节流，
            // 这样升级攻速才真的变快。
            if (Time.time < e.nextHitTime) continue;

            Vector2 dir;
            if (Player.TryHit(e.transform.position, out dir))
            {
                e.nextHitTime = Time.time + interval;
                TFSound.Play(TFSound.Kind.Hit, 0.8f);
                e.Hit(dmg, dir);
            }
        }
    }

    public void OnEnemyKilled(Vector3 pos)
    {
        Kills++;
        TFSound.Play(TFSound.Kind.Kill, 0.9f);

        for (int i = 0; i < 3; i++)
        {
            var spark = TFArt.Circle(null, "Spark", 0.5f, new Color(0.7f, 0.95f, 1f, 0.9f));
            spark.transform.position = pos + (Vector3)(Random.insideUnitCircle * 0.4f);
            Destroy(spark.gameObject, 0.12f);
        }
    }

    public void OnPlayerDied()
    {
        Time.timeScale = 1f;
        if (CurrentState != State.Playing) return;
        CurrentState = State.Lost;
        Player.transform.position = Vector3.zero;
    }

    void Win()
    {
        Time.timeScale = 1f;
        if (CurrentState != State.Playing) return;
        CurrentState = State.Won;
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }
}
