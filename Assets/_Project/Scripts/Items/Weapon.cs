using UnityEngine;

public class Weapon : MonoBehaviour
{
    Player player;
    SpriteRenderer sprite;
    public int Id;
    public int prefabs;
    public float speed;
    public float timer;


    void Start()
    {
        sprite = GetComponent<SpriteRenderer>();
        player = GameManager.instance.player;
    }


    void Update()
    {
        timer += Time.deltaTime;
        if (player.button == 1 && timer > speed)
        {
            timer = 0;
            Fire();
            
        }
    }

    private void FixedUpdate()
    {
        
    }

    private void LateUpdate()
    {
        sprite.flipY = player.sprite.flipX;
    }

    void Fire()
    {
        Transform bullet = GameManager.instance.pool.Get(0).transform;
        bullet.position = transform.position;
        bullet.rotation = Quaternion.FromToRotation(Vector2.up, player.eye.eyeDir);
        bullet.GetComponent<Bullet>().Init(player.eye.eyeDir, player.per, player.rebound);
    }

}
