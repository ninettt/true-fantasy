// 生成一个 TFShapeDemo + Canvas 的场景，方便单独跑。
// 菜单：True Fantasy / 建积木最小演示场景

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class TFShapeDemoBuilder
{
    const string ScenePath = "Assets/AI/Scenes/ShapeDemo.unity";

    public static void AddCanvasToExistingScene()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        TFShapeDemo demo = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            demo = root.GetComponentInChildren<TFShapeDemo>(true);
            if (demo != null) break;
        }
        if (demo == null) throw new System.InvalidOperationException("ShapeDemo 场景中没有 TFShapeDemo。");

        TFShapeDemoCanvasBuilder.CreateFor(demo);
        EditorSceneManager.SaveScene(scene, ScenePath);
    }

    [MenuItem("True Fantasy/建积木最小演示场景", false, 25)]
    public static void Build()
    {
        if (!EditorUtility.DisplayDialog("建积木最小演示场景",
                "会在 " + ScenePath + " 生成一个只有 TFShapeDemo 的场景。\n同名旧场景会被覆盖。", "建", "算了"))
            return;

        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera", typeof(Camera));
        var cam = camGo.GetComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.03f, 0.04f, 0.07f);
        camGo.tag = "MainCamera";

        var go = new GameObject("ShapeDemo");
        var demo = go.AddComponent<TFShapeDemo>();
        TFShapeDemoCanvasBuilder.CreateFor(demo);

        System.IO.Directory.CreateDirectory("Assets/AI/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);

        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!list.Exists(s => s.path == ScenePath))
        {
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("好了", "场景已生成并打开：\n" + ScenePath + "\n\n按 Play。", "好");
    }
}
