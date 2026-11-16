using UnityEngine;

public class Weapon : MonoBehaviour
{
    SpriteRenderer sprite;
    public int Id;
    public int prefabs;
    public float speed;
    public float timer;


    void Start()
    {
        sprite = GetComponent<SpriteRenderer>();
    }


    void Update()
    {
        timer += Time.deltaTime;
        if (GameManager.instance.player.button == 1 && timer > speed)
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
        sprite.flipY = GameManager.instance.player.sprite.flipX;
    }

    void Fire()
    {
        Transform bullet = GameManager.instance.pool.Get(0).transform;
        bullet.position = transform.position;
        bullet.rotation = Quaternion.FromToRotation(Vector2.up, GameManager.instance.player.eye.eyeDir);
        bullet.GetComponent<Bullet>().Init(GameManager.instance.player.eye.eyeDir);

    }

}
