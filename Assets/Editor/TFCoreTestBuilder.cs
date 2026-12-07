// 一键生成《真实幻想》核心手感测试场景。
// 菜单：True Fantasy / 建核心测试场景
//
// 生成内容：一个正交相机 + 一个挂着 TFCoreTest 的空物体。
// 所有画面都是运行时用代码搭的，不依赖任何美术资源。

using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class TFCoreTestBuilder
{
    const string SceneDir = "Assets/AI/Scenes";
    const string ScenePath = "Assets/AI/Scenes/CoreTest.unity";

    [MenuItem("True Fantasy/建核心测试场景", false, 20)]
    public static void Build()
    {
        if (!EditorUtility.DisplayDialog(
                "建核心测试场景",
                "会新建并打开一个场景，不影响你已有的场景。\n\n场景里：一个正交相机 + 一个空物体（挂 TFCoreTest）。\n其他东西全部运行时生成。",
                "建", "取消"))
        {
            return;
        }

        if (!Directory.Exists(SceneDir)) Directory.CreateDirectory(SceneDir);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---- 相机 ----
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 6f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.03f, 0.04f, 0.07f, 1f);
        camGo.transform.position = new Vector3(0f, 0f, -10f);
        camGo.AddComponent<AudioListener>();

        // ---- 测试系统 ----
        var sysGo = new GameObject("CoreTest");
        sysGo.transform.position = Vector3.zero;
        sysGo.AddComponent<TFCoreTest>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog(
            "好了",
            "场景已生成：\n" + ScenePath +
            "\n\n直接按 Play。\nWASD 移动，鼠标控制弧光朝向。",
            "OK");
    }
}
