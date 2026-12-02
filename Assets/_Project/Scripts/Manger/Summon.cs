using UnityEngine;

public class Summon : MonoBehaviour
{
    float time;
    public float summonTime;
    public float summonRm;
    public GameObject[] bos;
    public int bossCount;

    [Header("扇区配额（回合制）")]
    [Tooltip("第 1 回合刷几个")]
    public int baseQuota = 8;
    [Tooltip("每过一回合多刷几个（难度曲线）")]
    public int quotaGrowPerRound = 2;
    [Tooltip("当前这回合的配额（运行时算出来的，别手改）。<= 0 表示无限刷")]
    public int roundQuota = 8;
    [Tooltip("本回合已经刷了多少（运行时看，别手改）")]
    public int spawnedThisRound;

    /// <summary>本回合是否已经刷满配额</summary>
    public bool RoundSpawnDone
    {
        get { return roundQuota > 0 && spawnedThisRound >= roundQuota; }
    }

    /// <summary>每回合开始 / 清空之后调用，重新开始计数</summary>
    public void ResetRound()
    {
        spawnedThisRound = 0;
        time = 0f;

        // 难度曲线：第 1 回合 baseQuota 个，之后每回合 +quotaGrowPerRound
        int r = 1;
        if (GameManager.instance != null) r = Mathf.Max(1, GameManager.instance.round);
        roundQuota = baseQuota + (r - 1) * quotaGrowPerRound;
    }

    void Start()
    {
        ResetRound();
    }

    private void Awake()
    {
       
    }

    
    void Update()
    {
        if (!GameManager.instance.Game)
        return;
        if (!GameManager.instance.boss)
        {
            // 刷满配额就停手，等玩家清场
            if (RoundSpawnDone)
                return;

            time += Time.deltaTime;
            if (time > summonTime)
            {
                time = 0;
                int id = SpawnRandom();
                if (id != -1)
                {
                    Spawn(id);
                    spawnedThisRound++;
                }
                else
                {
                    Debug.Log("啥都没有");
                }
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

    public void SummonBoss(int index)
    {
        Instantiate(bos[index], transform);
        bossCount++;
    }
}
