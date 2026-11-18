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
            if (GameManager.instance.round == 1)
            Spawn(0);
            else
            Spawn(Random.Range(0, 2));
        }
    }

    void Spawn(int id)
    {
        GameObject enemy = GameManager.instance.pool.Enemy(id);
        enemy.transform.position = Random.insideUnitCircle * summonRm;
        enemy.GetComponent<Enemy>().Init();
    }
}
