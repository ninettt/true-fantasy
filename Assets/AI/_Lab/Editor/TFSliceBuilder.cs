// 一键生成《真实幻想》垂直切片场景。
// 菜单：True Fantasy / 建垂直切片场景
//
// 场景里只有两样东西：一台正交相机 + 一个挂着 TFGame/TFHud 的空物体。
// 网格、玩家、敌人、HUD 全都是运行时生成的。

using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class TFSliceBuilder
{
    const string SceneDir = "Assets/AI/Scenes";
    const string ScenePath = "Assets/AI/Scenes/Slice.unity";

    [MenuItem("True Fantasy/建垂直切片场景", false, 21)]
    public static void Build()
    {
        if (!EditorUtility.DisplayDialog(
                "建垂直切片场景",
                "会新建并打开一个场景，不影响你已有的。\n\n里面：正交相机 + Game 物体（TFGame + TFHud）。\n玩家、敌人、网格、HUD 全部运行时生成。",
                "建", "取消"))
        {
            return;
        }

        if (!Directory.Exists(SceneDir)) Directory.CreateDirectory(SceneDir);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 7f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.03f, 0.04f, 0.07f, 1f);
        camGo.transform.position = new Vector3(0f, 0f, -10f);
        camGo.AddComponent<AudioListener>();

        var gameGo = new GameObject("Game");
        gameGo.transform.position = Vector3.zero;
        gameGo.AddComponent<TFGame>();
        gameGo.AddComponent<TFHud>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog(
            "好了",
            "场景已生成：\n" + ScenePath +
            "\n\n直接按 Play。\n\nWASD 移动，鼠标转向，弧光自动挥。\n撑过 5 波就赢，血空了就输，R 重开。",
            "OK");
    }
}
