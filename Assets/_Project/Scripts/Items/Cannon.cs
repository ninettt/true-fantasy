using UnityEngine;

public class Cannon : MonoBehaviour
{
    public GameObject ball;
    Transform firePoint;
    public GameObject fireEffect;
    Player player;
    public float timer;
    public float maxtimer;
    Vector3 maxfire;
    float firetime;
    public float maxtime;
    
    void Awake()
    {
        firePoint = ball.transform;
        player = GameManager.instance.player;
        maxfire = firePoint.localScale;
    }
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (fireEffect.activeSelf)
        {
            firetime += Time.deltaTime;
            if (firetime > maxtime)
            {
                fireEffect.SetActive(false);
                firetime = 0f;
            }
        }
        
        if (timer == maxtimer && player.button == 1)
            {
                fireEffect.SetActive(true);
            }
        if (player.button == 1)
        {
            timer += Time.deltaTime;
            if (timer > maxtimer)
            {
                timer = maxtimer;
            }
            firePoint.localScale = timer / maxtimer * maxfire;
        }
        else
        {
            timer = 0f;
            firePoint.localScale = new Vector3(0, 0, 0);
        }
    }
}
