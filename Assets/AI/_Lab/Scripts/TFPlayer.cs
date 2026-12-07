// 《真实幻想》玩家：一颗光球 + 一道弧光。
// 负责移动、瞄准、挥砍、受伤、死亡。
// 敌人怎么刷、波次怎么走，全在 TFGame 里。

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class TFPlayer : MonoBehaviour
{
    [Header("移动")]
    public float moveSpeed = 5.5f;

    [Header("身体")]
    public float coreSize = 0.55f;
    public int maxHealth = 100;

    [Header("弧光")]
    public float bladeRadius = 2.3f;
    public float bladeArcDeg = 78f;
    public float bladeWidth = 0.16f;
    public float hitInterval = 0.28f;
    public int bladeDamage = 1;
    public float knockDistance = 0.9f;
    public float knockTime = 0.16f;

    [Header("受伤")]
    public float invincibleTime = 0.9f;
    public int contactDamage = 12;

    // ---- 运行时 ----
    public int Health { get; private set; }
    public bool IsDead { get; private set; }

    /// <summary>伤害加成倍率，升级会改它。</summary>
    public float damageMul = 1f;
    /// <summary>速度倍率，升级会改它。</summary>
    public float speedMul = 1f;
    /// <summary>攻速倍率：>1 就是挥得更快。升级会改它。</summary>
    public float attackSpeedMul = 1f;

    /// <summary>实际挥砍间隔（考虑攻速加成）。</summary>
    public float EffectiveInterval => hitInterval / Mathf.Max(0.2f, attackSpeedMul);

    Transform core;
    Transform blade;
    LineRenderer line;
    Transform camTr;

    Vector2 aimDir = Vector2.right;
    float invincibleUntil;
    float flashUntil;

    readonly List<Renderer> coreRenderers = new List<Renderer>();

    public Vector2 AimDir => aimDir;
    public float BladeRadius => bladeRadius;
    public float BladeArc => bladeArcDeg;

    // ------------------------------------------------------------------
    void Awake()
    {
        Health = maxHealth;
        BuildCore();
        BuildBlade();
    }

    void Start()
    {
        if (Camera.main != null) camTr = Camera.main.transform;
    }

    void BuildCore()
    {
        core = new GameObject("Core").transform;
        core.SetParent(transform, false);

        var halo = TFArt.Circle(core, "Halo", coreSize * 2.2f, new Color(0.25f, 0.75f, 1f, 0.10f));
        var outer = TFArt.Circle(core, "Outer", coreSize * 1.6f, new Color(0.35f, 0.85f, 1f, 0.22f));
        var mid = TFArt.Circle(core, "Mid", coreSize * 1.05f, new Color(0.55f, 0.95f, 1f, 0.60f));
        var hot = TFArt.Circle(core, "Hot", coreSize * 0.45f, new Color(1f, 1f, 1f, 0.95f));

        coreRenderers.Add(halo);
        coreRenderers.Add(outer);
        coreRenderers.Add(mid);
        coreRenderers.Add(hot);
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
        line.material = TFArt.LineMat;
        line.textureMode = LineTextureMode.Stretch;

        const int seg = 22;
        line.positionCount = seg + 1;
        for (int i = 0; i <= seg; i++)
        {
            float t = i / (float)seg;
            float a = Mathf.Lerp(-bladeArcDeg * 0.5f, bladeArcDeg * 0.5f, t) * Mathf.Deg2Rad;
            line.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * bladeRadius);
        }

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

    // ------------------------------------------------------------------
    void Update()
    {
        if (IsDead) return;

        float dt = Time.deltaTime;

        var kb = Keyboard.current;
        Vector2 mv = Vector2.zero;
        if (kb != null)
        {
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) mv.x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) mv.x += 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) mv.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) mv.y -= 1f;
        }

        if (mv.sqrMagnitude > 0.001f)
        {
            mv.Normalize();
            transform.position += (Vector3)(mv * moveSpeed * speedMul * dt);
        }

        var mouse = Mouse.current;
        if (mouse != null && Camera.main != null)
        {
            Vector2 sp = mouse.position.ReadValue();
            Vector3 w = Camera.main.ScreenToWorldPoint(new Vector3(sp.x, sp.y, 0f));
            Vector2 to = (Vector2)(w - transform.position);
            if (to.sqrMagnitude > 0.01f) aimDir = to.normalized;
        }

        float ang = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
        blade.rotation = Quaternion.Euler(0f, 0f, ang - bladeArcDeg * 0.5f);

        float pulse = 1f + Mathf.Sin(Time.time * 3.2f) * 0.10f;
        core.localScale = Vector3.one * pulse;
        line.widthMultiplier = bladeWidth * (1f + Mathf.Sin(Time.time * 6f) * 0.12f);

        // 受伤闪红，无敌时整体半透明
        bool invincible = Time.time < invincibleUntil;
        float alpha = invincible ? (Mathf.Sin(Time.time * 32f) > 0f ? 0.35f : 1f) : 1f;
        bool red = Time.time < flashUntil;

        foreach (var r in coreRenderers)
        {
            var c = r.sharedMaterial != null ? Color.white : Color.white;
            c = red ? new Color(1f, 0.4f, 0.45f, alpha) : new Color(1f, 1f, 1f, alpha);
            r.GetComponent<SpriteRenderer>().color = c;
        }
    }

    void LateUpdate()
    {
        if (camTr != null)
        {
            Vector3 p = transform.position;
            camTr.position = new Vector3(p.x, p.y, camTr.position.z);
        }
    }

    // ------------------------------------------------------------------
    public bool TryHit(Vector3 enemyPos, out Vector2 dirToEnemy)
    {
        dirToEnemy = ((Vector2)(enemyPos - transform.position)).normalized;

        Vector2 toE = (Vector2)(enemyPos - transform.position);
        float dist = toE.magnitude;
        if (dist > bladeRadius + 0.75f) return false;
        if (dist < 0.35f) return false;

        float ang = Vector2.SignedAngle(aimDir, toE);
        return Mathf.Abs(ang) <= bladeArcDeg * 0.5f + 6f;
    }

    public void TakeDamage(int amount)
    {
        if (IsDead) return;
        if (Time.time < invincibleUntil) return;

        Health -= amount;
        invincibleUntil = Time.time + invincibleTime;
        flashUntil = Time.time + 0.14f;
        TFSound.Play(TFSound.Kind.Hurt, 0.85f);

        if (Health <= 0)
        {
            Health = 0;
            IsDead = true;
            if (TFGame.Instance != null) TFGame.Instance.OnPlayerDied();
        }
    }

    public void Heal(int amount)
    {
        Health = Mathf.Min(maxHealth, Health + amount);
    }

    public void AddMaxHealth(int amount)
    {
        maxHealth += amount;
        Health = Mathf.Min(maxHealth, Health + amount);
    }

    /// <summary>开局用：连当前血量一起设。</summary>
    public void SetMaxHealth(int value)
    {
        maxHealth = Mathf.Max(1, value);
        Health = maxHealth;
    }
}
