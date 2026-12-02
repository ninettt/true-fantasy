using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 一键创建「追踪」升级卡，并自动加进场景里的 UpGradePool.upgrades。
/// 菜单：Tools → 真实幻想 → 创建追踪卡
/// </summary>
public static class CreateTrackingCard
{
    const string CardDir = "Assets/_Project/Scripts/Data/Card";
    const string CardPath = CardDir + "/Tracking.asset";

    [MenuItem("Tools/真实幻想/创建追踪卡")]
    public static void Create()
    {
        // 目录不存在就先建出来（CreateAsset 不会自动建父目录）
        if (!AssetDatabase.IsValidFolder(CardDir))
        {
            string parent = System.IO.Path.GetDirectoryName(CardDir).Replace('\\', '/');
            string leaf = System.IO.Path.GetFileName(CardDir);
            if (!AssetDatabase.IsValidFolder(parent))
            {
                Debug.LogError($"[追踪卡] 父目录 {parent} 也不存在，先确认路径");
                return;
            }
            AssetDatabase.CreateFolder(parent, leaf);
            Debug.Log("[追踪卡] 建了目录 " + CardDir);
        }

        var card = AssetDatabase.LoadAssetAtPath<Upgrade>(CardPath);

        if (card == null)
        {
            card = ScriptableObject.CreateInstance<Upgrade>();
            AssetDatabase.CreateAsset(card, CardPath);
            Debug.Log("[追踪卡] 新建了 " + CardPath);
        }

        card.cardName = "追踪协议";
        card.desc = "子弹会自己转向最近的病毒";
        card.kind = UpgradeKind.tracking;
        card.value = 180f;   // 每秒最多转 180 度
        EditorUtility.SetDirty(card);

        var pool = Object.FindAnyObjectByType<UpGradePool>(FindObjectsInactive.Include);

        if (pool == null)
        {
            Debug.LogWarning("[追踪卡] 场景里没找到 UpGradePool。资产已建好，手动把它拖进 upgrades 数组。");
            AssetDatabase.SaveAssets();
            return;
        }

        List<Upgrade> list = pool.upgrades != null ? pool.upgrades.ToList() : new List<Upgrade>();

        if (list.Contains(card))
        {
            Debug.Log("[追踪卡] 已经在升级池里了，只更新了卡面文字");
        }
        else
        {
            list.Add(card);
            pool.upgrades = list.ToArray();
            EditorUtility.SetDirty(pool);
            Debug.Log($"[追踪卡] 已加进升级池，现在共 {pool.upgrades.Length} 张");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = card;
        Debug.Log("[追踪卡] 记得 Ctrl+S 保存场景");
    }
}
