// 《真实幻想》敌人：三种行为，一套代码。
//   蠕虫 Chaser —— 直线追
//   木马 Ranged —— 保持距离、放子弹
//   炸弹 Bomber —— 冲到身边自爆
//
// 外观全用圆点叠出来，不依赖贴图。

using UnityEngine;

public enum TFEnemyKind { Chaser, Ranged, Bomber }

public class TFEnemy : MonoBehaviour
{
    [Header("类型")]
    public TFEnemyKind kind = TFEnemyKind.Chaser;

    /// <summary>下一次能被刀打中的时间。刀每帧都在扫，
    /// 靠这个冷却把"每帧一次"变成"每 hitInterval 一次"。</summary>
    [HideInInspector] public float nextHitTime;

    [Header("数值")]
    public int maxHp = 3;
    public float moveSpeed = 1.6f;
    public int contactDamage = 12;
    public float bodyRadius = 0.42f;

    [Header("远程（木马专用）")]
    public float keepDistance = 4.2f;
    public float fireCooldown = 2.0f;
    public float bulletSpeed = 5f;

    [Header("自爆（炸弹专用）")]
    public float fuseDistance = 2.2f;
    public float fuseTime = 0.9f;
    public float blastRadius = 2.4f;
    public int blastDamage = 28;

    public int Hp { get; private set; }

    SpriteRenderer body;
    SpriteRenderer glow;
    Transform camTr;

    float nextFire;
    float nextHitAllowed;
    float fuseStarted = -1f;
    bool dead;

    Vector2 knockDir;
    float knockUntil;

    // ------------------------------------------------------------------
    void Awake()
    {
        Hp = maxHp;
        BuildLook();
    }

    void Start()
    {
        if (Camera.main != null) camTr = Camera.main.transform;
    }

    void BuildLook()
    {
        Color main, halo;
        float size;

        switch (kind)
        {
            case TFEnemyKind.Ranged:
                main = new Color(0.78f, 0.45f, 1f, 1f);
                halo = new Color(0.78f, 0.45f, 1f, 0.18f);
                size = 0.95f;
                break;
            case TFEnemyKind.Bomber:
                main = new Color(1f, 0.62f, 0.18f, 1f);
                halo = new Color(1f, 0.62f, 0.18f, 0.18f);
                size = 1.05f;
                break;
            default:
                main = new Color(1f, 0.28f, 0.30f, 1f);
                halo = new Color(1f, 0.28f, 0.30f, 0.16f);
                size = 0.9f;
                break;
        }

        glow = TFArt.Circle(transform, "Halo", size * 2.1f, halo);
        body = TFArt.Circle(transform, "Body", size, main);
        body.transform.localScale = Vector3.one * size;
    }

    /// <summary>由 TFGame 在生成时调用。</summary>
    public void Setup(TFEnemyKind k, int hp, float speed)
    {
        kind = k;
        maxHp = hp;
        Hp = hp;
        moveSpeed = speed;
    }

    // ------------------------------------------------------------------
    void Update()
    {
        if (dead) return;

        var player = TFGame.Instance != null ? TFGame.Instance.Player : null;
        if (player == null || player.IsDead) return;

        float dt = Time.deltaTime;
        Vector3 pp = player.transform.position;
        Vector3 p = transform.position;

        // 被击退时优先处理
        if (Time.time < knockUntil)
        {
            p += (Vector3)(knockDir * (1.8f / 0.16f) * dt);
        }
        else
        {
            Vector3 toPlayer = pp - p;
            float dist = toPlayer.magnitude;
            Vector3 dir = dist > 0.001f ? toPlayer / dist : Vector3.zero;

            switch (kind)
            {
                case TFEnemyKind.Chaser:
                    p += dir * moveSpeed * dt;
                    break;

                case TFEnemyKind.Ranged:
                    if (dist > keepDistance + 0.4f) p += dir * moveSpeed * dt;
                    else if (dist < keepDistance - 0.6f) p -= dir * moveSpeed * 0.7f * dt;

                    if (dist < 7f && Time.time >= nextFire)
                    {
                        nextFire = Time.time + fireCooldown;
                        Fire(dir);
                    }
                    break;

                case TFEnemyKind.Bomber:
                    if (fuseStarted < 0f)
                    {
                        p += dir * moveSpeed * dt;
                        if (dist <= fuseDistance)
                        {
                            fuseStarted = Time.time;
                            body.color = new Color(1f, 0.95f, 0.6f, 1f);
                        }
                    }
                    else if (Time.time - fuseStarted >= fuseTime)
                    {
                        Explode(player);
                        return;
                    }
                    else
                    {
                        // 引信期间发白抖动
                        float t = (Time.time - fuseStarted) / fuseTime;
                        body.color = Color.Lerp(new Color(1f, 0.95f, 0.6f), Color.white, t);
                        p += dir * moveSpeed * 0.25f * dt;
                    }
                    break;
            }
        }

        transform.position = p;

        // 接触伤害
        if (Vector2.Distance(transform.position, pp) < bodyRadius + 0.45f)
        {
            player.TakeDamage(contactDamage);
        }
    }

    void Fire(Vector3 dir)
    {
        var go = new GameObject("EnemyBullet");
        go.transform.position = transform.position + dir * 0.6f;
        var b = go.AddComponent<TFEnemyBullet>();
        b.Init(dir * bulletSpeed, 10);
    }

    void Explode(TFPlayer player)
    {
        dead = true;

        // 范围伤害
        if (player != null &&
            Vector2.Distance(transform.position, player.transform.position) <= blastRadius)
        {
            player.TakeDamage(blastDamage);
        }

        if (TFGame.Instance != null) TFGame.Instance.OnEnemyKilled(transform.position);
        Destroy(gameObject);
    }

    // ------------------------------------------------------------------
    /// <summary>被弧光砍中。返回 true 表示这一下致死。</summary>
    public bool Hit(int damage, Vector2 fromDir)
    {
        if (dead) return false;
        if (Time.time < nextHitAllowed) return false;

        nextHitAllowed = Time.time + 0.12f;
        Hp -= damage;

        knockDir = fromDir;
        knockUntil = Time.time + 0.14f;

        StartCoroutine(FlashWhite());

        if (Hp <= 0)
        {
            dead = true;
            if (TFGame.Instance != null) TFGame.Instance.OnEnemyKilled(transform.position);
            Destroy(gameObject);
            return true;
        }

        return false;
    }

    System.Collections.IEnumerator FlashWhite()
    {
        Color before = body.color;
        body.color = Color.white;
        yield return new WaitForSeconds(0.07f);
        if (body != null) body.color = before;
    }
}
