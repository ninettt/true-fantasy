// 敌人子弹：直线飞行，打到玩家就消失。极简。

using UnityEngine;

public class TFEnemyBullet : MonoBehaviour
{
    Vector2 velocity;
    int damage;
    float dieAt;

    SpriteRenderer sr;

    public void Init(Vector2 vel, int dmg)
    {
        velocity = vel;
        damage = dmg;
        dieAt = Time.time + 6f;

        sr = TFArt.Circle(transform, "Dot", 0.34f, new Color(1f, 0.55f, 0.75f, 0.95f));
    }

    void Update()
    {
        if (Time.time >= dieAt)
        {
            Destroy(gameObject);
            return;
        }

        transform.position += (Vector3)(velocity * Time.deltaTime);

        var game = TFGame.Instance;
        if (game == null || game.Player == null) return;

        var player = game.Player;
        if (player.IsDead) return;

        if (Vector2.Distance(transform.position, player.transform.position) < 0.5f)
        {
            player.TakeDamage(damage);
            Destroy(gameObject);
        }
    }
}
