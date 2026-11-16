using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Player : MonoBehaviour
{
    public Slider healthSlider;

    public Vector2 inputVec;
    public float speed;
    public float damage;
    public int DashLv;
    public Eye eye;
    public float button;
    public float DamTime;
    public float knockTime;
    public float LastDamTime;
    public float Health;
    public float MaxHealth;

    public CircleCollider2D PickUp;
    public float PickRm;

    Rigidbody2D rid;
   public SpriteRenderer sprite;
    


    private void Awake()
    {
        rid = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        Health = MaxHealth;
    }

    private void Update()
    {
        PickUp.radius = PickRm;
    }

    private void FixedUpdate()
    {
        if ((GameManager.instance.gameTime - LastDamTime) < knockTime)
            return;
        rid.linearVelocity = inputVec * speed;
    }

    private void LateUpdate()
    {
        sprite.flipX = eye.world.x < transform.position.x;
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Enemy"))
        {
            Enemy enemy = collision.gameObject.GetComponent<Enemy>();
            if ((GameManager.instance.gameTime - LastDamTime) < DamTime)
                return;
            Health -= enemy.damage;
            healthSlider.value = (float)Health / MaxHealth;
            if (Health > 0)
            {
                Vector2 knockDir = (transform.position - enemy.transform.position).normalized;
                rid.linearVelocity = knockDir * enemy.knock;
                LastDamTime = GameManager.instance.gameTime;
            }
            else
            {
                GameManager.instance.Over();
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Data"))
        {
            collision.GetComponent<Data>().Fly = true;
        }
    }

    void OnMove(InputValue input)
    {
        inputVec = input.Get<Vector2>();
    }
 void OnButton(InputValue input)
    {
        button = input.Get<float>();
    }
}
