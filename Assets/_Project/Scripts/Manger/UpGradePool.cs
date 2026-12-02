using UnityEngine;
using System.Linq;
using System.Collections.Generic;

public class UpGradePool : MonoBehaviour
{
    Player player;
    public Upgrade[] upgrades;
    public CardSet[] cards;
    List<Upgrade> cardGrades = new List<Upgrade>();

    void Start()
    {
        player = GameManager.instance != null ? GameManager.instance.player : null;
    }

    readonly List<CardSet> cardBuffer = new List<CardSet>();

    bool CardsReady()
    {
        if (cards == null || cards.Length == 0) return false;

        foreach (CardSet card in cards)
        {
            if (card == null) return false;
        }
        return true;
    }

    /// <summary>
    /// 保证 cards 有内容。
    /// 数组为空、或者里面有空的槽位时，自动从休息面板收集所有 CardSet。
    /// 这样就不用再在 Inspector 里手动拖（手动拖的跨预制体引用很容易在进播放模式后失效变 None）。
    /// </summary>
    void EnsureCards()
    {
        if (CardsReady()) return;

        GameObject panel = GameManager.instance != null ? GameManager.instance.restPanel : null;

        if (panel != null)
        {
            // 用 List 重载，一次收集不产生临时数组垃圾
            cardBuffer.Clear();
            panel.GetComponentsInChildren(true, cardBuffer);

            if (cardBuffer.Count > 0)
            {
                cards = cardBuffer.ToArray();
                return;
            }
        }

        // 兜底：面板没配也能找到场景里的卡片（Unity 6.6 起用无排序重载，带 FindObjectsSortMode 的重载已废弃）
        cards = FindObjectsByType<CardSet>(FindObjectsInactive.Include);

        if (cards.Length == 0)
        {
            Debug.LogWarning("[UpGradePool] 没有找到任何 CardSet，检查 restPanel 下面有没有卡片。");
        }
    }

    public void OnPut(int put)
    {
        EnsureCards();

        if (cardGrades.Count == 0)
        {
            Debug.LogWarning("[UpGradePool] OnPut 时还没有可选的升级，先调 OnGet。");
            if (GameManager.instance != null) GameManager.instance.ResumeGame();
            return;
        }
        if (put < 0 || put >= cardGrades.Count) return;

        Upgrade picked = cardGrades[put];
        switch (picked.kind)
        {
            case UpgradeKind.damage:
                player.damage += picked.value;
                break;
            case UpgradeKind.speed:
                player.speed += picked.value;
                break;
            case UpgradeKind.health:
                player.Health += picked.value;
                break;
            case UpgradeKind.per:
                player.per += (int)picked.value;
                break;
            case UpgradeKind.rebound:
                player.rebound += (int)picked.value;
                break;
            case UpgradeKind.split:
                player.splitCount += (int)picked.value;
                break;
            case UpgradeKind.tracking:
                player.tracking += picked.value;
                break;
            case UpgradeKind.chain:
                player.chain += (int)picked.value;
                break;
            case UpgradeKind.Skill:
                switch (picked.skillKind)
                {
                    case SkillKind.dash:
                        player.DashLv++;
                        break;
                }
                break;
        }
        GameManager.instance.ResumeGame();
    }

    public void OnGet()
    {
        EnsureCards();

        // player 兜底：UpGradePool 挂在未激活的面板下时 Start 可能还没跑过
        if (player == null && GameManager.instance != null)
        {
            player = GameManager.instance.player;
        }

        cardGrades.Clear();

        if (cards == null || cards.Length == 0) return;

        if (upgrades == null || upgrades.Length == 0)
        {
            Debug.LogWarning("[UpGradePool] upgrades 是空的，没东西可发。");
            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i] != null) cards[i].Set("", "");
            }
            return;
        }

        List<Upgrade> upgradeList = upgrades.ToList();
        if (player != null)
        {
            upgradeList.RemoveAll(u => u.skillKind == SkillKind.dash && player.DashLv >= 1);
        }

        // 可选升级可能少于卡片数量，取两者的较小值，避免索引越界
        int count = Mathf.Min(cards.Length, upgradeList.Count);
        for (int i = 0; i < count; i++)
        {
            int randomIndex = Random.Range(0, upgradeList.Count);
            cardGrades.Add(upgradeList[randomIndex]);
            upgradeList.RemoveAt(randomIndex);
        }

        for (int i = 0; i < cards.Length; i++)
        {
            if (cards[i] == null) continue;

            if (i < cardGrades.Count)
            {
                cards[i].Set(cardGrades[i].cardName, cardGrades[i].desc);
            }
            else
            {
                // 卡比升级多：把多余的卡清空，别显示上一次的文字
                cards[i].Set("", "");
            }
        }
    }
}
