using UnityEngine;

/// <summary>
/// 起始房（编译缓存）。住在场景里的「StartRoom_Gen」根节点上。
/// 它自己不会动，只负责按「开局第几局」把坏掉的痕迹一个个打开。
/// </summary>
public class StartRoom : MonoBehaviour
{
    [Header("随局数出现的痕迹（按顺序）")]
    [Tooltip("第 1 个在 10 局后出现，第 2 个在 20 局后，第 3 个在 30 局后")]
    public GameObject[] decayStages;

    void Start()
    {
        int runs = GameManager.TotalRuns;
        int stage = 0;

        if (runs >= 10) stage++;
        if (runs >= 20) stage++;
        if (runs >= 30) stage++;

        for (int i = 0; i < decayStages.Length; i++)
        {
            if (decayStages[i] != null)
                decayStages[i].SetActive(i < stage);
        }

        if (runs > 0)
            Debug.Log($"[起始房] 这是第 {runs + 1} 次出任务，房间已经坏到第 {stage} 阶段");
    }
}
