// 一键生成构筑板测试场景。
// 菜单：True Fantasy / 建构筑板场景

using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class TFBuildBuilder
{
    const string SceneDir = "Assets/AI/Scenes";
    const string ScenePath = "Assets/AI/Scenes/BuildTest.unity";

    [MenuItem("True Fantasy/建构筑板场景", false, 22)]
    public static void Build()
    {
        if (!Directory.Exists(SceneDir)) Directory.CreateDirectory(SceneDir);

        if (!EditorUtility.DisplayDialog(
                "建构筑板场景",
                "新建一个只放构筑板的场景，不碰其它场景。\n\n里面有相机 + 一个挂 TFBuildBoard 的空物体。",
                "建", "取消"))
        {
            return;
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.03f, 0.04f, 0.07f, 1f);
        camGo.transform.position = new Vector3(0f, 0f, -10f);
        camGo.AddComponent<AudioListener>();

        var boardGo = new GameObject("BuildBoard");
        boardGo.AddComponent<TFBuildBoard>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog(
            "好了",
            "场景已生成：\n" + ScenePath +
            "\n\n按 Play。\n\n" +
            "· 点右侧积木选中\n" +
            "· 移到格子上，绿=能放，红=放不下\n" +
            "· 左键放下，属性立刻加\n" +
            "· 右键已摆的积木，拿回来",
            "OK");
    }
}
