// 《真实幻想》核心手感测试 —— 第二版：加上"打中"的反馈
//
// 场景里只需要：一个正交相机 + 一个挂着本脚本的空物体。
// 所有画面都在运行时用代码搭出来，不依赖任何美术资源。
//
// 操作：WASD / 方向键移动，鼠标控制弧光朝向。
// 弧光扫到红点会把它们推开，并冒一个白色火花。

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class TFCoreTest : MonoBehaviour
{
    [Header("主角")]
    public float coreSize = 0.55f;
    public float moveSpeed = 5.5f;

    [Header("弧光")]
    public float bladeRadius = 2.3f;
    public float bladeArcDeg = 78f;
    public float bladeWidth = 0.16f;

    [Header("敌人")]
    public int enemyCount = 3;
    public float enemySpeed = 1.1f;
    public float enemySpawnRadius = 6.5f;

    [Header("打击")]
    public float hitInterval = 0.28f;   // 同一个敌人多久能被再打一次
    public float knockDistance = 0.9f;  // 被推开多远
    public float knockTime = 0.16f;     // 推开用多久
    public float flashTime = 0.09f;     // 闪白多久

    [Header("生死")]
    public int enemyMaxHp = 3;          // 敌人几下打死
    public float respawnDelay = 3f;     // 死后多久重生

    // ---- 内部 ----
    class Enemy
    {
        public Transform tr;
        public SpriteRenderer sr;
        public float nextHit;
        public float knockUntil;
        public Vector2 knockDir;
        public float flashUntil;
        public int hp;
        public int maxHp;
        public float deadUntil;
    }

    Transform core;
    Transform blade;
    Transform camTr;
    LineRenderer line;
    Material glowMat;

    readonly List<Enemy> enemies = new List<Enemy>();
    readonly List<Transform> sparks = new List<Transform>();
    readonly List<SpriteRenderer> sparkSr = new List<SpriteRenderer>();
    int sparkCursor;

    Vector2 aimDir = Vector2.right;
    Vector2 moveDir;
    int kills;

    // ------------------------------------------------------------------
    void Start()
    {
        glowMat = new Material(Shader.Find("Sprites/Default"));

        if (Camera.main != null) camTr = Camera.main.transform;

        BuildCore();
        BuildBlade();
        BuildGrid();
        BuildSparkPool();
        SpawnEnemies();
    }

    // ------------------------------------------------------------------
    void BuildCore()
    {
        core = new GameObject("Core").transform;
        core.SetParent(transform, false);

        AddCircle(core, "Halo", 0f, coreSize * 2.2f, new Color(0.25f, 0.75f, 1f, 0.10f));
        AddCircle(core, "Outer", 0f, coreSize * 1.6f, new Color(0.35f, 0.85f, 1f, 0.22f));
        AddCircle(core, "Mid", 0f, coreSize * 1.05f, new Color(0.55f, 0.95f, 1f, 0.60f));
        AddCircle(core, "Hot", 0f, coreSize * 0.45f, new Color(1f, 1f, 1f, 0.95f));
    }

    void BuildBlade()
    {
        var go = new GameObject("Blade");
        go.transform.SetParent(transform, false);
        blade = go.transform;

        line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = false;
        line.numCapVertices = 4;
        line.numCornerVertices = 4;
        line.material = glowMat;
        line.textureMode = LineTextureMode.Stretch;

        int seg = 22;
        line.positionCount = seg + 1;
        for (int i = 0; i <= seg; i++)
        {
            float t = i / (float)seg;
            float a = Mathf.Lerp(-bladeArcDeg * 0.5f, bladeArcDeg * 0.5f, t) * Mathf.Deg2Rad;
            line.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * bladeRadius);
        }

        // 刀从中间最亮往两头衰减
        var g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.5f, 0.98f, 1f), 0f),
                new GradientColorKey(Color.white, 0.5f),
                new GradientColorKey(new Color(0.5f, 0.98f, 1f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.25f, 0f),
                new GradientAlphaKey(1f, 0.5f),
                new GradientAlphaKey(0.25f, 1f)
            });
        line.colorGradient = g;

        var w = new AnimationCurve();
        w.AddKey(0f, 0.12f);
        w.AddKey(0.5f, 1f);
        w.AddKey(1f, 0.12f);
        line.widthCurve = w;
        line.widthMultiplier = bladeWidth;
    }

    void BuildGrid()
    {
        var gridGo = new GameObject("Grid");
        // 注意：不要挂到主角下面，否则主角一动网格跟着动
        gridGo.transform.position = Vector3.zero;

        float extent = 22f;
        float step = 1.5f;
        int n = Mathf.RoundToInt(extent * 2f / step);
        var thin = new Color(0.10f, 0.35f, 0.42f, 0.35f);

        for (int i = 0; i <= n; i++)
        {
            float p = -extent + i * step;

            var h = new GameObject("h");
            h.transform.SetParent(gridGo.transform, false);
            var lr = h.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.SetPosition(0, new Vector3(-extent, p, 0f));
            lr.SetPosition(1, new Vector3(extent, p, 0f));
            lr.material = glowMat;
            lr.startColor = lr.endColor = thin;
            lr.startWidth = lr.endWidth = 0.02f;

            var v = new GameObject("v");
            v.transform.SetParent(gridGo.transform, false);
            var lr2 = v.AddComponent<LineRenderer>();
            lr2.useWorldSpace = true;
            lr2.positionCount = 2;
            lr2.SetPosition(0, new Vector3(p, -extent, 0f));
            lr2.SetPosition(1, new Vector3(p, extent, 0f));
            lr2.material = glowMat;
            lr2.startColor = lr2.endColor = thin;
            lr2.startWidth = lr2.endWidth = 0.02f;
        }
    }

    void BuildSparkPool()
    {
        for (int i = 0; i < 14; i++)
        {
            var go = new GameObject("Spark");
            // 火花也不挂到主角下面，用世界坐标
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = MakeDot();
            sr.color = Color.clear;
            sparks.Add(go.transform);
            sparkSr.Add(sr);
        }
    }

    void SpawnEnemies()
    {
        for (int i = 0; i < enemyCount; i++)
        {
            float a = (i / (float)enemyCount) * Mathf.PI * 2f + 0.7f;
            var go = new GameObject("Enemy_" + i);
            // 关键：不要 SetParent 到主角身上，否则敌人会跟着主角一起动
            go.transform.position = new Vector3(
                Mathf.Cos(a) * enemySpawnRadius,
                Mathf.Sin(a) * enemySpawnRadius, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = MakeDot();
            sr.color = new Color(1f, 0.28f, 0.30f, 1f);
            go.transform.localScale = Vector3.one * 0.85f;

            enemies.Add(new Enemy
            {
                tr = go.transform,
                sr = sr,
                hp = enemyMaxHp,
                maxHp = enemyMaxHp
            });
        }
    }

    // ------------------------------------------------------------------
    void Update()
    {
        float dt = Time.deltaTime;

        // ---- 移动（新输入系统，项目用的是 Input System package） ----
        moveDir = Vector2.zero;
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveDir.x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveDir.x += 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveDir.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveDir.y -= 1f;
        }

        if (moveDir.sqrMagnitude > 0.001f)
        {
            moveDir.Normalize();
            transform.position += (Vector3)(moveDir * moveSpeed * dt);
        }

        // ---- 朝向：鼠标 ----
        var mouse = Mouse.current;
        if (mouse != null && Camera.main != null)
        {
            Vector2 sp = mouse.position.ReadValue();
            Vector3 m = Camera.main.ScreenToWorldPoint(new Vector3(sp.x, sp.y, 0f));
            Vector2 toMouse = (Vector2)(m - transform.position);
            if (toMouse.sqrMagnitude > 0.01f) aimDir = toMouse.normalized;
        }

        float aimAngle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
        blade.rotation = Quaternion.Euler(0f, 0f, aimAngle - bladeArcDeg * 0.5f);

        // 呼吸感
        float pulse = 1f + Mathf.Sin(Time.time * 3.2f) * 0.10f;
        core.localScale = Vector3.one * pulse;
        line.widthMultiplier = bladeWidth * (1f + Mathf.Sin(Time.time * 6f) * 0.12f);

        // ---- 敌人 ----
        Vector3 corePos = transform.position;
        foreach (var e in enemies) UpdateEnemy(e, corePos, dt);

        // ---- 弧光命中 ----
        CheckHits();

        // ---- 火花淡出 ----
        for (int i = 0; i < sparks.Count; i++)
        {
            var c = sparkSr[i].color;
            if (c.a > 0.01f)
            {
                c.a = Mathf.MoveTowards(c.a, 0f, dt * 9f);
                sparkSr[i].color = c;
                sparks[i].localScale *= 1f + dt * 4f;
            }
        }
    }

    void LateUpdate()
    {
        // 相机跟随（保持 z 不变）
        if (camTr != null)
        {
            Vector3 p = transform.position;
            camTr.position = new Vector3(p.x, p.y, camTr.position.z);
        }
    }

    void UpdateEnemy(Enemy e, Vector3 corePos, float dt)
    {
        // 死了就等重生
        if (e.deadUntil > 0f)
        {
            if (Time.time < e.deadUntil) return;

            e.hp = e.maxHp;
            e.deadUntil = 0f;
            e.nextHit = 0f;
            e.tr.gameObject.SetActive(true);
            e.tr.position = RandomRingPos();
            return;
        }

        Vector3 p = e.tr.position;

        if (Time.time < e.knockUntil)
        {
            p += (Vector3)(e.knockDir * (knockDistance / knockTime) * dt);
        }
        else
        {
            Vector3 toCore = corePos - p;
            if (toCore.sqrMagnitude > 0.0001f)
            {
                p += toCore.normalized * enemySpeed * dt;
            }
        }

        e.tr.position = p;

        bool flashing = Time.time < e.flashUntil;
        Color baseColor = Color.Lerp(
            new Color(0.55f, 0.10f, 0.12f, 1f),   // 快死：暗红
            new Color(1f, 0.28f, 0.30f, 1f),      // 满血：亮红
            e.hp / (float)Mathf.Max(1, e.maxHp));

        e.sr.color = flashing ? Color.white : baseColor;
    }

    Vector3 RandomRingPos()
    {
        float a = Random.Range(0f, Mathf.PI * 2f);
        return new Vector3(Mathf.Cos(a) * enemySpawnRadius, Mathf.Sin(a) * enemySpawnRadius, 0f);
    }

    void Die(Enemy e)
    {
        Vector3 pos = e.tr.position;
        for (int i = 0; i < 5; i++)
        {
            SpawnSpark(pos + (Vector3)(Random.insideUnitCircle * 0.5f));
        }

        e.deadUntil = Time.time + respawnDelay;
        e.tr.gameObject.SetActive(false);
        kills++;
    }

    void CheckHits()
    {
        Vector3 corePos = transform.position;

        foreach (var e in enemies)
        {
            if (Time.time < e.nextHit) continue;

            Vector2 toE = (Vector2)(e.tr.position - corePos);
            float dist = toE.magnitude;

            // 半径要落在弧光的圈上（给一点容差，不然贴脸打不到）
            if (dist > bladeRadius + 0.75f) continue;
            if (dist < 0.35f) continue;

            float ang = Vector2.SignedAngle(aimDir, toE);
            if (Mathf.Abs(ang) > bladeArcDeg * 0.5f + 6f) continue;

            // 命中
            e.nextHit = Time.time + hitInterval;
            e.knockDir = toE.normalized;
            e.knockUntil = Time.time + knockTime;
            e.flashUntil = Time.time + flashTime;
            e.hp--;

            if (e.hp <= 0)
            {
                Die(e);
                continue;
            }

            SpawnSpark(e.tr.position);
        }
    }

    void SpawnSpark(Vector3 pos)
    {
        if (sparks.Count == 0) return;

        int i = sparkCursor;
        sparkCursor = (sparkCursor + 1) % sparks.Count;

        sparks[i].position = pos;
        sparks[i].localScale = Vector3.one * 0.55f;
        var c = sparkSr[i].color;
        c.a = 1f;
        sparkSr[i].color = c;
    }

    // ------------------------------------------------------------------
    GUIStyle labelStyle;

    void OnGUI()
    {
        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 26,
                fontStyle = FontStyle.Bold
            };
        }

        labelStyle.normal.textColor = new Color(0.55f, 0.92f, 1f);
        GUI.Label(new Rect(28f, 20f, 600f, 44f), "已清除  " + kills, labelStyle);

        labelStyle.normal.textColor = new Color(0.55f, 0.92f, 1f, 0.55f);
        GUI.Label(new Rect(28f, 56f, 600f, 30f), "WASD 移动　鼠标转向　弧光砍", labelStyle);
    }

    Transform AddCircle(Transform parent, string name, float radius, float scale, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localScale = Vector3.one * scale;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = MakeDot();
        sr.color = color;
        return go.transform;
    }

    static Sprite cachedDot;

    static Sprite MakeDot()
    {
        if (cachedDot != null) return cachedDot;

        const int S = 64;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        var px = new Color32[S * S];
        float r = S * 0.5f;

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float dx = x - r + 0.5f;
                float dy = y - r + 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / r;

                float a = d >= 1f ? 0f : Mathf.Pow(1f - d, 1.6f);
                px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }

        tex.SetPixels32(px);
        tex.Apply(false, false);

        cachedDot = Sprite.Create(
            tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f),
            S, 0, SpriteMeshType.FullRect);
        return cachedDot;
    }
}
