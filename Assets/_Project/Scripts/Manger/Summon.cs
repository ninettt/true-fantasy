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
            int id = SpawnRandom();
            if (id != -1)
            {
                Spawn(id);
            }
            else
            {
                Debug.Log("啥都没有");
            }
        }
    }

    void Spawn(int id)
    {
        GameObject enemy = GameManager.instance.pool.Enemy(id);
        enemy.transform.position = Random.insideUnitCircle * summonRm;
        enemy.GetComponent<Enemy>().Init();
    }

    public int SpawnRandom()
    {
        int total = 0;
        foreach (GameObject enemy in GameManager.instance.pool.enemyPrefabs)
        {
            Enemy e = enemy.GetComponent<Enemy>();
            total += e.weight;
        }
        int roll = Random.Range(0, total);
        int current = 0;
        foreach (GameObject enemy in GameManager.instance.pool.enemyPrefabs)
        {      
            Enemy e = enemy.GetComponent<Enemy>();
            current += e.weight;
            if (roll < current) return e.Id;
        }
        return -1;
    }
}
