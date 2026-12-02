using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 一键创建「链式」升级卡，并自动加进场景里的 UpGradePool.upgrades。
/// 菜单：Tools → 真实幻想 → 创建链式卡
/// </summary>
public static class CreateChainCard
{
    const string CardDir = "Assets/_Project/Scripts/Data/Card";
    const string CardPath = CardDir + "/Chain.asset";

    [MenuItem("Tools/真实幻想/创建链式卡")]
    public static void Create()
    {
        if (!AssetDatabase.IsValidFolder(CardDir))
        {
            AssetDatabase.CreateFolder("Assets/_Project/Scripts/Data", "Card");
        }

        var card = AssetDatabase.LoadAssetAtPath<Upgrade>(CardPath);

        if (card == null)
        {
            card = ScriptableObject.CreateInstance<Upgrade>();
            AssetDatabase.CreateAsset(card, CardPath);
            Debug.Log("[链式卡] 新建了 " + CardPath);
        }

        card.cardName = "链式协议";
        card.desc = "命中后会跳向附近的另一个病毒";
        card.kind = UpgradeKind.chain;
        card.value = 1f;   // 每张卡多一跳
        EditorUtility.SetDirty(card);

        var pool = Object.FindAnyObjectByType<UpGradePool>(FindObjectsInactive.Include);

        if (pool == null)
        {
            Debug.LogWarning("[链式卡] 场景里没找到 UpGradePool。资产已建好，手动把它拖进 upgrades 数组。");
            AssetDatabase.SaveAssets();
            return;
        }

        List<Upgrade> list = pool.upgrades != null ? pool.upgrades.ToList() : new List<Upgrade>();

        if (list.Contains(card))
        {
            Debug.Log("[链式卡] 已经在升级池里了，只更新了卡面文字");
        }
        else
        {
            list.Add(card);
            pool.upgrades = list.ToArray();
            EditorUtility.SetDirty(pool);
            Debug.Log($"[链式卡] 已加进升级池，现在共 {pool.upgrades.Length} 张");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = card;
        Debug.Log("[链式卡] 记得 Ctrl+S 保存场景");
    }
}
