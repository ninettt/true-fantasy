using Unity.Mathematics;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    public int Id;
    Transform player;
    Rigidbody2D rid;
    SpriteRenderer sprite;
    public float speed;
    public float maxhealth;
    public float health;
    public float damage;
    public float knock;
    public float firespeed;
    public float firetimer;
    public float distance;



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
        if (Id == 1)
        {
            firetimer += Time.deltaTime;
            if (firetimer > firespeed)
            {
                firetimer = 0;
                Fire();
            }
        }
    }

    private void FixedUpdate()
    {
        Vector2 dir = (player.position - transform.position).normalized;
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
        Transform bullet = GameManager.instance.pool.Get(3).transform;
        bullet.position = transform.position;
        bullet.rotation = Quaternion.FromToRotation(Vector2.up, (player.position - transform.position).normalized);
        bullet.GetComponent<Bullet>().Init((player.position - transform.position).normalized);
    }
}
