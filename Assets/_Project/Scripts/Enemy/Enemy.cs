using Unity.Mathematics;
using UnityEngine;

public class Enemy : MonoBehaviour
{

    Rigidbody2D rid;
    SpriteRenderer sprite;
    public float speed;
    public float maxhealth;
    public float health;
    public float damage;
    public float knock;



    private void Awake()
    {
        rid = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        health = maxhealth;
    }


    void Update()
    {
        
    }

    private void FixedUpdate()
    {
        Vector2 dir = (GameManager.instance.player.transform.position - transform.position).normalized;
        rid.linearVelocity = dir * speed;
    }

    private void LateUpdate()
    {
        sprite.flipX = GameManager.instance.player.transform.position.x < transform.position.x;
    }

    public void TakeDamage(float damage)
    {
        health -= damage * AIModifiers.DamageMul;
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
}
