using UnityEngine;

public class Melee : MonoBehaviour
{
    public float timer;
    public float speed;
    public float damage;
    void Start()
    {
        
    }

    
    void Update()
    {
        timer += Time.deltaTime;
        if (GameManager.instance.player.button == 1 && timer > speed)
        {
            timer = 0;
            Attack();
            
            

        }
    }

    void Attack()
    {
        Transform melee =  GameManager.instance.pool.Effect(0).transform;
        melee.position = transform.position;
        melee.rotation = transform.rotation;
        melee.transform.Translate(0, -0.6f, 0, Space.Self);
        
    }

    //private Collider2D OnTriggerEnter2D(Collider2D collision)
    //{
    //    if (collision.CompareTag("Enemy"))
    //        return collision;
    //}
}
