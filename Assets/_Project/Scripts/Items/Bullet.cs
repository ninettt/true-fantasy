using UnityEngine;

public class Bullet : MonoBehaviour
{
    public string targetTag;
    public float damage;
    public int per;
    public int intPer;
    public float speed;
    public int rebound;
    public int intRebound;


    Rigidbody2D rigid;

    private void Awake()
    {
        rigid = GetComponent<Rigidbody2D>();
    }

    public void Update()
    {
        if (Vector2.Distance(transform.position, GameManager.instance.player.transform.position) > 40f)
        {
            gameObject.SetActive(false);
        }
    }

    public void Init(Vector2 dir)
    {
        
        per = intPer;
        rebound = intRebound;

        if (per >= 0)
        {
            rigid.linearVelocity = dir * speed;
        }
    }
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag(targetTag))
        {
            per--;
            if (collision.CompareTag("Enemy"))
            collision.GetComponent<Enemy>().TakeDamage(damage);
            else if (collision.CompareTag("Player"))
            collision.GetComponent<Player>().TakeDamage(damage);

            if (per < 0)
            {
                rigid.linearVelocity = Vector2.zero;
                gameObject.SetActive(false);
            }
            return;
        }

        
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Wall"))
        {
            rebound--;
            if (rebound < 0)
            {
                rigid.linearVelocity = Vector2.zero;
                gameObject.SetActive(false);
                return;
            }
            rigid.linearVelocity = Vector2.Reflect(-collision.relativeVelocity.normalized, collision.GetContact(0).normal) * speed;
            transform.up = rigid.linearVelocity;
        }
    }
}
