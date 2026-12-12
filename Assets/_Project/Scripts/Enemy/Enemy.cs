using Unity.Mathematics;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    public int Id;
    public int weight;
    Transform player;
    Rigidbody2D rid;
    SpriteRenderer sprite;
    public Vector2 dir;
    public float speed;
    public float maxhealth;
    public float health;
    public float damage;
    public float knock;
    public float firespeed;
    public float firetimer;
    public float distance;
    public bool isBoom;
    public float boomRm;

    [Header("受击反馈")]
    [Tooltip("闪色持续多久")]
    public float flashTime = 0.08f;
    [Tooltip("受击时闪成什么颜色")]
    public Color flashColor = new Color(1f, 0.45f, 0.45f, 1f);
    [Tooltip("被推开的初速度")]
    public float knockForce = 5f;
    [Tooltip("这段时间内不追人，只后退（秒）")]
    public float knockTime = 0.12f;

    float flashTimer;
    float knockUntil;
    Vector2 knockVel;
    Color baseColor;
    bool hasBaseColor;


    private void Awake()
    {
        rid = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        player = GameManager.instance.player.transform;
        baseColor = sprite.color;
        hasBaseColor = true;
    }

    private void Start()
    {
        health = maxhealth;
    }


    void Update()
    {
        // 受击闪色恢复
        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f && hasBaseColor)
                sprite.color = baseColor;
        }

        switch (Id)
        {
            case 0:
                break;
            case 1:
            firetimer += Time.deltaTime;
            if (firetimer > firespeed)
            {
                firetimer = 0;
                Fire();
            }
                break;
            case 2:
            if (isBoom)
            {
                if (firetimer < firespeed)
                {
                    firetimer += Time.deltaTime;
                }
                else
                {
                    if (Vector2.Distance(transform.position, player.position) < boomRm)
                    {
                        GameManager.instance.player.TakeDamage(damage, dir, knock);
                    }
                    isBoom = false;
                    firetimer = 0;
                    gameObject.SetActive(false);
                }
            }
                break;
        }
    }

    private void FixedUpdate()
    {
        // 受击硬直：这段时间里只后退，不追人
        if (Time.time < knockUntil)
        {
            rid.linearVelocity = knockVel;
            return;
        }

        dir = (player.position - transform.position).normalized;
        switch (Id)
        {
            case 0:
                rid.linearVelocity = dir * speed;
                break;
            case 1:
                if (Vector2.Distance(transform.position, player.position) < distance)
                {
                    rid.linearVelocity = dir * -speed;
                }
                else
                {
                    rid.linearVelocity = Vector2.zero;
                }

                break;
            case 2:
                if (Vector2.Distance(transform.position, player.position) > distance && !isBoom)
                {
                    rid.linearVelocity = dir * speed;
                }
                else
                {
                    if (isBoom)
                    {
                        rid.linearVelocity = Vector2.zero;
                    }
                    else
                    {
                        isBoom = true;
                    }
                }
                break;
        }
    }

    private void LateUpdate()
    {
        sprite.flipX = player.position.x < transform.position.x;
    }

    public void TakeDamage(float damage, Vector2 hitDir = default)
    {
        health -= damage;

        // ① 闪色：受击瞬间染成 flashColor，flashTime 后由 Update 恢复
        if (hasBaseColor && sprite != null)
            sprite.color = flashColor;
        flashTimer = flashTime;

        // ② 击退：沿子弹方向推一下，knockTime 内不追人
        if (hitDir.sqrMagnitude > 0.0001f)
        {
            knockVel = hitDir.normalized * knockForce;
            knockUntil = Time.time + knockTime;
        }

        if (health <= 0)
        {
            GameManager.instance.pool.Get(2).transform.position = transform.position;
            // 回池前把颜色复原，否则下次复用它还是红的
            if (hasBaseColor && sprite != null) sprite.color = baseColor;
            flashTimer = 0f;
            knockUntil = 0f;
            gameObject.SetActive(false);
        }
    }

    public void Init()
    {
        health = maxhealth;
        flashTimer = 0f;
        knockUntil = 0f;
        if (hasBaseColor && sprite != null) sprite.color = baseColor;
    }

    void Fire()
    {
        Transform bullet = GameManager.instance.pool.Get(1).transform;
        bullet.position = transform.position;
        bullet.rotation = Quaternion.FromToRotation(Vector2.up, (player.position - transform.position).normalized);
        bullet.GetComponent<Bullet>().Init((player.position - transform.position).normalized);
    }
}
