using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 一键建一份带三选一的场景副本。菜单：True Fantasy → 复制场景并加三选一
/// </summary>
public static class AIUpgradeBuilder
{
    const string SourceScene = "Assets/_Project/Scenes/SampleScene.unity";
    const string DestFolder = "Assets/AI/Scenes";
    const string DestScene = DestFolder + "/SampleScene_AI.unity";
    const string FontPath = "Assets/Fonts/NotoSansSC SDF.asset";

    [MenuItem("True Fantasy/复制场景并加三选一", false, 10)]
    public static void Build()
    {
        if (!File.Exists(SourceScene))
        {
            EditorUtility.DisplayDialog("找不到源场景", $"没找到 {SourceScene}", "知道了");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        // 1. 复制场景
        if (!AssetDatabase.IsValidFolder(DestFolder))
        {
            Directory.CreateDirectory(DestFolder);
            AssetDatabase.Refresh();
        }

        AssetDatabase.DeleteAsset(DestScene);
        if (!AssetDatabase.CopyAsset(SourceScene, DestScene))
        {
            EditorUtility.DisplayDialog("复制失败", "AssetDatabase.CopyAsset 返回 false", "知道了");
            return;
        }

        // 2. 打开副本，加物体
        var scene = EditorSceneManager.OpenScene(DestScene, OpenSceneMode.Single);

        var old = GameObject.Find("AI_UpgradeSystem");
        if (old != null) Object.DestroyImmediate(old);

        var go = new GameObject("AI_UpgradeSystem");
        var comp = go.AddComponent<AIRoundUpgrade>();

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null)
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/NotoSansSC SDF.asset");
        comp.fontAsset = font;

        // 3. 顺手在 Player 上挂冲刺（未解锁时它是睡着的）
        var player = Object.FindAnyObjectByType<Player>();
        if (player != null && player.GetComponent<AIDash>() == null)
            player.gameObject.AddComponent<AIDash>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log($"[AIUpgradeBuilder] 已生成 {DestScene}；Player={(player != null)}；字体={(font != null ? font.name : "默认")}");

        EditorUtility.DisplayDialog(
            "好了",
            $"场景已生成：\n{DestScene}\n\n" +
            $"字体：{(font != null ? font.name : "TMP 默认（中文可能缺字）")}\n" +
            $"Player 找到：{(player != null ? "是" : "否")}\n\n" +
            "现在点 Play 就能看到效果，每回合结束弹三选一。",
            "去看看");
    }
}
