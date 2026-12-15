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
        
        bool charging = player.button > 0.5f;
        if (timer >= maxtimer && !charging)
            {
                GameManager.instance.cameraShake.Shake(maxtime, 1f);
                fireEffect.SetActive(true);
            }
        if (charging)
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

        GameManager.instance.cameraShake.SetContinuous(fireEffect.activeSelf);
    }

    void OnDisable()
    {
        if (GameManager.instance != null && GameManager.instance.cameraShake != null)
            GameManager.instance.cameraShake.SetContinuous(false);
    }
}
