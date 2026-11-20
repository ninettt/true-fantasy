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



    private void Awake()
    {
        rid = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        player = GameManager.instance.player.transform;
    }

    private void Start()
    {
        health = maxhealth;
    }


    void Update()
    {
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

    public void TakeDamage(float damage)
    {
        health -= damage;
        if (health <= 0)
        {
            GameManager.instance.pool.Get(2).transform.position = transform.position;
            gameObject.SetActive(false);
        }
    }

    public void Init()
    {
        health = maxhealth;
    }

    void Fire()
    {
        Transform bullet = GameManager.instance.pool.Get(1).transform;
        bullet.position = transform.position;
        bullet.rotation = Quaternion.FromToRotation(Vector2.up, (player.position - transform.position).normalized);
        bullet.GetComponent<Bullet>().Init((player.position - transform.position).normalized);
    }
}
