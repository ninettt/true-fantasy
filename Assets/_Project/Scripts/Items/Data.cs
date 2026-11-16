using UnityEngine;

public class Data : MonoBehaviour
{
    

    public bool Fly;
    public float speed;
    float flyTime;
    Transform playerTra;
    
    void Start()
    {
        playerTra = GameManager.instance.player.transform;
    }

    
    void Update()
    {
        
    }

    private void FixedUpdate()
    {
        if (Fly)
        {
            transform.position = Vector3.MoveTowards(transform.position, playerTra.position, speed * Time.deltaTime);
            speed += Time.deltaTime;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            Fly = false;
            speed = 0;
            GameManager.instance.data += 1;
            gameObject.SetActive(false);
            GameManager.instance.DataText();
        }
    }
}
