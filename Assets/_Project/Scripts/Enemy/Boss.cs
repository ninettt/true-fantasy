using UnityEngine;

public class Boss : MonoBehaviour
{
    Transform player;
    SpriteRenderer sprite;
    Rigidbody2D rid;
    public float health;
    public float MaxHealth;
    public float damage;
    public float knock;
    public float speed;
    public float attackspeed;
    public float waittime;
    public float Hitcount;
    public float Hittime;
    public float WaitHittime;
    public bool isHit;
    
    void Start()
    {
        health = MaxHealth;
        player = GameObject.FindGameObjectWithTag("Player").transform;
        sprite = GetComponent<SpriteRenderer>();
        rid = GetComponent<Rigidbody2D>();
    }


    void Update()
    {
        if (Hitcount <= 0 && !isHit)
        {
            waittime += Time.deltaTime;
        }
        if (waittime > attackspeed)
        {
            waittime = 0;
            Hitcount = Random.Range(1, 5);   
        }
        if (Hitcount > 0)
        {
            if (isHit)
            return;
            Hittime += Time.deltaTime;
            if (Hittime >= WaitHittime)
            {
                Hittime = 0;
                Hitcount--;
                StartHit();
            }
        }
    }

    void FixedUpdate()
    {
        if(!isHit)
        {
            Vector3 direction = player.position - transform.position;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
            sprite.flipY = player.position.x < transform.position.x;
        }
        else
        {
            rid.AddForce(transform.right * speed);
        }
    }

    public void StartHit()
    {
        isHit = true;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isHit)
        {
            if (collision.gameObject.CompareTag("Wall"))
            {
                isHit = false;
                rid.linearVelocity = Vector2.zero;
            }
        }
    }

    public void TakeDamage(float damage)
    {
        health -= damage;
        if (health <= 0)
        {
            GameManager.instance.PauseGame();
            gameObject.SetActive(false);
        }
    }
}
