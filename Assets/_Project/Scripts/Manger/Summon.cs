using UnityEngine;

public class Summon : MonoBehaviour
{
    float time;
    public float summonTime;
    public float summonRm;
    public GameObject[] bos;
    public int bossCount;

    [Header("刷怪位置")]
    [Tooltip("勾上：围着玩家刷（开放地图）。不勾：围着世界原点刷（旧行为）")]
    public bool spawnAroundPlayer = true;
    [Tooltip("离玩家多远刷。要大于半个屏幕，不然会凭空出现在视野里")]
    public float spawnRadius = 12f;

    [Header("不限量")]
    [Tooltip("勾上：不看回合配额，一直刷（开放地图用）")]
    public bool endless = false;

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
            // 开放地图：不看配额，一直刷
            if (!endless && RoundSpawnDone)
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
        if (enemy == null) return;

        if (spawnAroundPlayer && GameManager.instance.player != null)
        {
            // 围着玩家，在「刷怪半径」那一圈上随机取一点
            Vector2 center = GameManager.instance.player.transform.position;
            float ang = Random.Range(0f, Mathf.PI * 2f);
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            enemy.transform.position = center + dir * spawnRadius;
        }
        else
        {
            enemy.transform.position = Random.insideUnitCircle * summonRm;
        }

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
