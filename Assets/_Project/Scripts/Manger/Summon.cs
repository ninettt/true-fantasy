using UnityEngine;

public class Summon : MonoBehaviour
{
    
    
    float time;
    public float summonTime;
    public float summonRm;
    

    private void Awake()
    {
       
        
    }

    
    void Update()
    {
        

        time += Time.deltaTime;
        
        if (time > summonTime)
        {
            time = 0;
            Spawn();
        }
    }

    void Spawn()
    {
        GameObject enemy = GameManager.instance.pool.Get(1);
        enemy.transform.position = Random.insideUnitCircle * summonRm;
        enemy.GetComponent<Enemy>().Init();
    }
}
