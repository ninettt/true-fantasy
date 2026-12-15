using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Unity.Cinemachine;

public class Player : MonoBehaviour
{
    public CinemachineCamera cmCamera;
    public GameObject cannon;
    public TFShapeDemo tfShapeDemo;
    public SpriteRenderer sprite;
    public SpriteRenderer weaponSprite;
    public Slider healthSlider;
    public Eye eye;
    public CircleCollider2D PickUp;
    Rigidbody2D rid;
    [Header("输入")]
    public Vector2 inputVec;
    public float button;
    public bool dashTriggered;
    [Header("属性")]
    public float MaxHealth;
    public float tureHealth;
    public float Health;
    public float speed;
    public float damage;
    public int DashLv;
    public int per;
    public int rebound;
    public int splitCount;
    public float tracking;
    public int chain;
    public float Dashtime;
    public float Dashspeed;
    public float DashWait;
    [Header("状态")]
    public float DamTime;
    public float LastDamTime;
    public float LastDashTime;
    public float knockTime;
    public float PickRm;
    public bool isDashing;
    public float AtDashTime;
    [Header("缩放设置")]
    public int bigger;   // 目标尺寸
    public float smoothTime;  // 平滑时间（越小越快，0.5秒左右手感最好）    
    private float currentVelocity = 0;
    private float currentSize;
    private float targetSize;
    private float newSize;

    private void Awake()
    {
        rid = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        Health = tureHealth;
        targetSize = cmCamera.Lens.OrthographicSize + bigger;
    }

    private void Update()
    {
        MaxHealth = tfShapeDemo.BonusHealth + tureHealth;
        LastDamTime += Time.deltaTime;
        if (dashTriggered)
        print("ccc");
        AtDashTime = Mathf.Max(AtDashTime - Time.deltaTime, 0);
        if (DashLv > 0 && AtDashTime > 0)
            isDashing = true;
        else
        {
            isDashing = false;
            if(DashLv > 0 && dashTriggered && (GameManager.instance.gameTime - LastDashTime) > DashWait)
            {
                AtDashTime = Dashtime;
                LastDashTime = GameManager.instance.gameTime;
            }
        }
        PickUp.radius = PickRm;
        dashTriggered = false;

        if (cannon.activeSelf)
        {
            newSize = Mathf.SmoothDamp(cmCamera.Lens.OrthographicSize, targetSize, ref currentVelocity, smoothTime);
            cmCamera.Lens.OrthographicSize = newSize;   
        }
        else
        {
            newSize = Mathf.SmoothDamp(cmCamera.Lens.OrthographicSize, targetSize - bigger, ref currentVelocity, smoothTime);
            cmCamera.Lens.OrthographicSize = newSize;
        }
    }

    private void FixedUpdate()
    {

        if (LastDamTime < knockTime && GameManager.instance.Game)
            return;
        rid.linearVelocity = inputVec * speed * GameManager.instance.tfShapeDemo.MoveMul * (isDashing ? Dashspeed : 1);
    }

    private void LateUpdate()
    {
        sprite.flipX = eye.world.x < transform.position.x;
    }

    public void TakeDamage(float damage ,Vector2 knockDir = default(Vector2), float knock = 0)
    {
        if (LastDamTime < DamTime)
                return;
            Health -= damage;
            healthSlider.value = (float)Health / MaxHealth;
            if (Health > 0)
            {
                if (knock > 0)
                {
                    rid.linearVelocity = knockDir * knock;
                }
                LastDamTime = 0;
            }
            else
            {
                GameManager.instance.Over();
            }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Enemy"))
        {
            Enemy enemy = collision.gameObject.GetComponent<Enemy>();
            Vector2 knockDir = (transform.position - enemy.transform.position).normalized;
            TakeDamage(enemy.damage , knockDir, enemy.knock);
        }
        if (collision.gameObject.CompareTag("Boss"))
        {
            Boss boss = collision.gameObject.GetComponent<Boss>();
            Vector2 knockDir = (transform.position - boss.transform.position).normalized;
            TakeDamage(boss.damage , knockDir, boss.knock);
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
    void OnDashButton(InputValue input)
    {
    if (input.Get<float>() > 0)
        {
            dashTriggered = true;
        }
    }
    void OnCannonButton(InputValue input)
    {
        if (input.Get<float>() > 0)
        {
            cannon.SetActive(!cannon.activeSelf);
        }
    }
}
