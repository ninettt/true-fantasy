using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public TextMeshProUGUI dataText;
    public TextMeshProUGUI timer;
    public TextMeshProUGUI roundText;
    public GameObject restPanel;
    public GameObject winPanel;
    public static GameManager instance;


    public int round;
    public int maxRound;
    public float gameTime;
    public float winTime;
    public float onlyTime;
    public float upTime;
    public float nextUpTime;
    public int data;
    

    public Player player;
    public PoolManager pool;
    public UpGradePool upgradePool;
    
    void Awake()
    {
        instance = this;
    }

    
    void Update()
    {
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
        gameTime = 0;
        Time.timeScale = 0f;        
        if (round < maxRound)
        {
            upgradePool.OnGet();
            restPanel.SetActive(true);
        }
        else
        winPanel.SetActive(true);
    }

    public void ResumeGame()
    {
        Time.timeScale = 1f; 
        restPanel.SetActive(false);
        round += 1;
        roundText.text = "round " + round;
        nextUpTime = 0;
        player.LastDamTime = 0;
        player.dashTriggered = false;
        player.AtDashTime = 0;
        player.LastDashTime = 0;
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
        Time.timeScale = 0f;
        winPanel.SetActive(true);
    }

    public void Jump()
    {
        gameTime = winTime;
    }

    
}