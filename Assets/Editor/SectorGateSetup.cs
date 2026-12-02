using UnityEditor;
using UnityEngine;

/// <summary>
/// 一键把场景里名字带 Gate 的物体接成扇区闸门，并挂到 GameManager 上。
/// 菜单：Tools → 真实幻想 → 接上扇区闸门
/// </summary>
public static class SectorGateSetup
{
    [MenuItem("Tools/真实幻想/接上扇区闸门")]
    public static void Setup()
    {
        var gm = Object.FindAnyObjectByType<GameManager>();
        if (gm == null)
        {
            Debug.LogError("[闸门] 当前场景里没有 GameManager，先打开 SampleScene");
            return;
        }

        var gate = Object.FindAnyObjectByType<SectorGate>();

        if (gate == null)
        {
            Transform target = null;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t.name.ToLower().Contains("gate"))
                {
                    target = t;
                    break;
                }
            }

            if (target == null)
            {
                Debug.LogWarning("[闸门] 场景里没有名字带 Gate 的物体。\n" +
                                 "手动做一个：新建空物体 → 加 BoxCollider2D + SpriteRenderer → 挂 SectorGate 组件");
                return;
            }

            gate = target.GetComponent<SectorGate>();
            if (gate == null) gate = target.gameObject.AddComponent<SectorGate>();

            if (target.GetComponent<Collider2D>() == null)
                Debug.LogWarning("[闸门] ⚠️ 这个物体上没有 Collider2D，门挡不住人");

            Debug.Log($"[闸门] 已给 {target.name} 加上 SectorGate");
        }

        gm.gate = gate;
        EditorUtility.SetDirty(gm);
        Selection.activeGameObject = gm.gameObject;

        Debug.Log($"[闸门] 已接到 GameManager.gate = {gate.name}");
        Debug.Log("[闸门] 行为：清空 → 自动开；下一回合 → 自动关");
        Debug.Log("[闸门] 记得 Ctrl+S 保存场景");
    }
}
