using UnityEngine;

public class Bullet : MonoBehaviour
{
    public string targetTag;
    public float damage;
    public int per;
    public float speed;
    public int rebound;
    public int split;
    [Tooltip("命中后还能跳几次（链式）")]
    public int chain;

    [Header("分裂")]
    [Tooltip("分裂出来的子弹沿新方向推出去多远（避免生在敌人碰撞体内部）")]
    public float splitOffset = 0.15f;
    [Tooltip("分裂后忽略原来那只目标的时间（秒）")]
    public float splitIgnoreTime = 0.08f;

    [Header("追踪")]
    [Tooltip("每帧最多转多少度（0 = 不追踪）。由玩家属性传入")]
    public float trackingTurnSpeed;
    [Tooltip("找目标的最大半径")]
    public float trackingRadius = 8f;

    Transform trackingTarget;
    float retargetTimer;
    static readonly Collider2D[] trackingHits = new Collider2D[16];

    Rigidbody2D rigid;

    // 缓存的飞行方向（碰撞前），用来算反弹
    Vector2 lastDir = Vector2.right;

    // 分裂保护：在 ignoreUntil 之前，忽略 ignoredCollider
    Collider2D ignoredCollider;
    float ignoreUntil;

    private void Awake()
    {
        rigid = GetComponent<Rigidbody2D>();
    }

    private void FixedUpdate()
    {
        // 每帧记下"我正在往哪飞"。
        // 撞墙时物理引擎会先改写 linearVelocity，所以不能在 OnCollision 里临时读。
        if (rigid.linearVelocity.sqrMagnitude > 0.0001f)
            lastDir = rigid.linearVelocity.normalized;
    }

    public void Update()
    {
        if (GameManager.instance == null || GameManager.instance.player == null) return;

        if (Vector2.Distance(transform.position, GameManager.instance.player.transform.position) > 40f)
        {
            gameObject.SetActive(false);
        }

        // 忽略时间结束后清掉引用
        if (ignoredCollider != null && Time.time > ignoreUntil)
            ignoredCollider = null;

        if (trackingTurnSpeed > 0f) DoTracking();
    }

    /// <summary>
    /// 追踪：朝最近的敌人缓慢转向。每 0.15 秒重新找一次目标，避免每帧扫描。
    /// </summary>
    void DoTracking()
    {
        if (rigid == null) return;

        retargetTimer -= Time.deltaTime;
        if (trackingTarget == null || retargetTimer <= 0f)
        {
            trackingTarget = FindNearestEnemy();
            retargetTimer = 0.15f;
        }

        if (trackingTarget == null) return;

        Vector2 cur = rigid.linearVelocity;
        if (cur.sqrMagnitude < 0.0001f) return;

        Vector2 want = ((Vector2)trackingTarget.position - (Vector2)transform.position).normalized;
        float maxTurn = trackingTurnSpeed * Time.deltaTime;
        float angle = Vector2.SignedAngle(cur.normalized, want);
        float turn = Mathf.Clamp(angle, -maxTurn, maxTurn);

        Vector2 dir = Quaternion.Euler(0f, 0f, turn) * cur.normalized;
        rigid.linearVelocity = dir * speed;
        transform.up = dir;
    }

    Transform FindNearestEnemy(Transform exclude = null)
    {
        int count = Physics2D.OverlapCircleNonAlloc(transform.position, trackingRadius, trackingHits);

        Transform best = null;
        float bestSqr = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = trackingHits[i];
            if (hit == null) continue;

            Transform t = hit.transform;
            if (!t.CompareTag("Enemy") && !t.CompareTag("Boss")) continue;
            if (t.gameObject == gameObject) continue;
            if (exclude != null && t == exclude) continue;

            float sqr = ((Vector2)t.position - (Vector2)transform.position).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                best = t;
            }
        }

        return best;
    }

    /// <summary>
    /// 发射。ignore / ignoreDuration 用于分裂后短暂忽略原目标。
    /// </summary>
    public void Init(Vector2 dir, int intPer = 0, int intRebound = 0, int splitCount = 0,
                     Collider2D ignore = null, float ignoreDuration = 0f, float tracking = 0f,
                     float dmg = -1f, int chainCount = 0)
    {
        split = splitCount;
        per = intPer;
        rebound = intRebound;
        chain = chainCount;

        // dmg < 0 表示沿用预制体上配的伤害
        if (dmg >= 0f) damage = dmg;

        trackingTurnSpeed = tracking;
        trackingTarget = null;
        retargetTimer = 0f;

        ignoredCollider = ignore;
        ignoreUntil = Time.time + ignoreDuration;

        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right;
        dir = dir.normalized;

        rigid.linearVelocity = dir * speed;
        transform.up = dir;   // 贴图朝向飞行方向
        lastDir = dir;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // 分裂出生瞬间：放过刚才那一个目标
        if (ignoredCollider != null && ignoredCollider == collision) return;

        bool isBoss = targetTag == "Enemy" && collision.CompareTag("Boss");
        if (!collision.CompareTag(targetTag) && !isBoss) return;

        if (targetTag == "Enemy" && split > 0)
        {
            split--;
            Split(collision);
        }

        if (targetTag == "Enemy" && chain > 0)
        {
            chain--;
            ChainTo(collision);
        }

        if (per > 0) per--;

        if (collision.CompareTag("Enemy"))
        {
            var enemy = collision.GetComponent<Enemy>();
            if (enemy != null) enemy.TakeDamage(damage, lastDir);
        }
        else if (collision.CompareTag("Player"))
        {
            var player = collision.GetComponent<Player>();
            if (player != null) player.TakeDamage(damage);
        }
        else if (collision.CompareTag("Boss"))
        {
            var boss = collision.GetComponent<Boss>();
            if (boss != null) boss.TakeDamage(damage);
        }

        if (per == 0)
        {
            rigid.linearVelocity = Vector2.zero;
            gameObject.SetActive(false);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (rebound < 0) return;
        if (!collision.gameObject.CompareTag("Wall")) return;

        rebound--;
        if (rebound < 0)
        {
            rigid.linearVelocity = Vector2.zero;
            gameObject.SetActive(false);
            return;
        }

        Vector2 normal = collision.GetContact(0).normal;
        Vector2 reflected = Vector2.Reflect(lastDir, normal);
        rigid.linearVelocity = reflected.normalized * speed;
        transform.up = rigid.linearVelocity;
        lastDir = rigid.linearVelocity.normalized;
    }

    /// <summary>
    /// 分裂：朝随机方向生成两颗，并短暂忽略刚撞到的目标。
    /// </summary>
    public void Split(Collider2D ignoreTarget = null)
    {
        for (int i = 0; i < 2; i++)
        {
            // 完全随机方向 0~360 度
            float ang = Random.Range(0f, 360f);
            Vector2 dir = (Vector2)(Quaternion.Euler(0f, 0f, ang) * Vector3.right);

            GameObject bullet = GameManager.instance.pool.Get(0);

            // 沿新方向推出去一点，不要生在敌人身体里
            bullet.transform.position = transform.position + (Vector3)(dir * splitOffset);
            bullet.transform.up = dir;

            var b = bullet.GetComponent<Bullet>();
            b.Init(dir, per, rebound, split, ignoreTarget, splitIgnoreTime, trackingTurnSpeed, damage, chain);
        }
    }

    /// <summary>
    /// 链式：命中后向最近的下一个敌人补一发，伤害打七折，并继承剩余链数。
    /// </summary>
    void ChainTo(Collider2D from)
    {
        if (GameManager.instance == null) return;

        Transform next = FindNearestEnemy(from != null ? from.transform : null);
        if (next == null) return;

        Vector2 dir = ((Vector2)next.position - (Vector2)transform.position).normalized;
        if (dir.sqrMagnitude < 0.0001f) return;

        GameObject go = GameManager.instance.pool.Get(0);
        go.transform.position = transform.position;

        var b = go.GetComponent<Bullet>();
        b.Init(dir, 0, 0, 0, from, 0.05f, 0f, damage * 0.7f, chain);
    }
}
