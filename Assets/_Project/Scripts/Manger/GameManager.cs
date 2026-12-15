using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public TextMeshProUGUI dataText;
    public TextMeshProUGUI timer;
    public TextMeshProUGUI roundText;
    public GameObject timeUI;
    public GameObject restPanel;
    public GameObject winPanel;
    public GameObject characterUI;
    public static GameManager instance;
    public TFShapeDemo tfShapeDemo;


    public int round;
    public int maxRound;
    public float gameTime;
    public float winTime;
    public float onlyTime;
    public float upTime;
    public float nextUpTime;
    public int data;
    
    public int[] bossRound;
    public bool boss;
    public bool Game;
    public Player player;
    public SpriteRenderer playerSprite;
    public PoolManager pool;
    public UpGradePool upgradePool;
    public Summon summon;
    public CameraShake cameraShake;

    [Header("扇区模式")]
    [Tooltip("开启：每个回合靠「清空敌人」进升级。关闭：回到原来的「撑时间」玩法")]
    public bool useSectorMode = true;

    [Header("闸门")]
    [Tooltip("清空后自动打开、下一回合自动关上的门（可以留空）")]
    public SectorGate gate;

    [Header("起始房")]
    [Tooltip("玩家每局从这里出发（对齐起始房的 Spawn 子物体）")]
    public Transform startSpawn;
    
    void Awake()
    {
        instance = this;
        if (cameraShake == null) cameraShake = GetComponent<CameraShake>();
        if (cameraShake == null) cameraShake = gameObject.AddComponent<CameraShake>();
    }

    void Start()
    {
        
    }

    
    void Update()
    {
        if (!Game)
        return;
        boss = System.Array.IndexOf(bossRound, round) >= 0;

        if (boss)
        {
            timeUI.gameObject.SetActive(false);
            return;
        }

        if (useSectorMode)
        {
            // ---- 扇区模式：刷满配额 + 场上清空 → 进升级 ----
            timeUI.gameObject.SetActive(false);
            if (summon != null && summon.RoundSpawnDone &&
                pool != null && pool.CountActiveEnemies() <= 0)
            {
                PauseGame();
            }
            return;
        }

        // ---- 旧玩法：撑时间 ----
        timeUI.gameObject.SetActive(true);
        gameTime += Time.deltaTime;
        if (gameTime >= nextUpTime)
        {
            onlyTime = Mathf.Max((winTime - gameTime),0);
            nextUpTime = gameTime + upTime;
            timer.SetText("{0:00}:{1:00}.{2:00}", Mathf.FloorToInt(onlyTime / 60f), Mathf.FloorToInt(onlyTime % 60f), Mathf.FloorToInt((onlyTime * 100f) % 100f));
        }
        if (gameTime >= winTime)
        {
            PauseGame();
        }
    }

    public void DataText()
    {
        dataText.text = GameManager.instance.data.ToString();
    }

    public void PauseGame()
    {
        // 已经在暂停里就别再触发一次（扇区模式下 Update 每帧都在判清空）
        if (Time.timeScale == 0f) return;

        gameTime = 0;
        Time.timeScale = 0f;        
        if (round < maxRound)
        {
            upgradePool.OnGet();
            tfShapeDemo.Toggle();
            tfShapeDemo.RefreshHand();
            if (gate != null) gate.Open();   // 这间清空了，开门
        }
        else
        {
            SaveRunRecord();
            winPanel.SetActive(true);
        }
    }

    public void ResumeGame()
    {
        Time.timeScale = 1f; 
        round += 1;
        restPanel.SetActive(false);
        roundText.text = "round " + round;
        nextUpTime = 0;
        player.LastDamTime = 0;
        player.dashTriggered = false;
        player.AtDashTime = 0;
        player.LastDashTime = 0;
        boss = System.Array.IndexOf(bossRound, round) >= 0;

        // 扇区模式：新回合重新开始刷怪计数
        if (summon != null) summon.ResetRound();
        if (gate != null) gate.Close();   // 新的一间，先关门

        if (boss)
        summon.SummonBoss(summon.bossCount);
    }

    public void Again()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void HomePage()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(0);
    }

    public void Over()
    {
        if (Time.timeScale == 0f) return;   // 死亡时每帧都可能被调，只处理一次

        Time.timeScale = 0f;
        SaveRunRecord();
        if (winPanel != null) winPanel.SetActive(true);
    }

    /// <summary>
    /// 记录这一局。起始房要用的「它坏到第几阶段」就靠 totalRuns。
    /// </summary>
    void SaveRunRecord()
    {
        int best = PlayerPrefs.GetInt("bestRound", 0);
        if (round > best) PlayerPrefs.SetInt("bestRound", round);

        PlayerPrefs.SetInt("totalRuns", PlayerPrefs.GetInt("totalRuns", 0) + 1);
        PlayerPrefs.Save();
    }

    public static int BestRound { get { return PlayerPrefs.GetInt("bestRound", 0); } }
    public static int TotalRuns { get { return PlayerPrefs.GetInt("totalRuns", 0); } }
    public void Jump()
    {
            summon.spawnedThisRound = summon.roundQuota;
    }

    
}
