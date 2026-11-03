using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

public static class ProjectSetup
{
    static void Safe(string label, Action action)
    {
        try
        {
            action();
            Debug.Log("[SETUP] OK   " + label);
        }
        catch (Exception e)
        {
            Debug.LogError("[SETUP] FAIL " + label + " :: " + e.Message);
        }
    }

    public static void Run()
    {
        Safe("companyName", () => PlayerSettings.companyName = "TrueFantasy Studio");
        Safe("productName",  () => PlayerSettings.productName = "True Fantasy");
        Safe("bundleVersion", () => PlayerSettings.bundleVersion = "0.1.0");
        Safe("colorSpace", () => PlayerSettings.colorSpace = ColorSpace.Linear);

        Safe("bundleId standalone", () =>
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.truefantasy.game"));
        Safe("bundleId android", () =>
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.truefantasy.game"));

        Safe("scripting backend standalone", () =>
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.IL2CPP));

        Safe("win graphics api", () =>
        {
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
        });

        string[] dirs =
        {
            "Assets/_Project",
            "Assets/_Project/Art",
            "Assets/_Project/Art/Sprites",
            "Assets/_Project/Art/UI",
            "Assets/_Project/Art/Effects",
            "Assets/_Project/Audio",
            "Assets/_Project/Audio/SFX",
            "Assets/_Project/Audio/Music",
            "Assets/_Project/Prefabs",
            "Assets/_Project/Scenes",
            "Assets/_Project/Scripts",
            "Assets/_Project/Scripts/Core",
            "Assets/_Project/Scripts/Combat",
            "Assets/_Project/Scripts/Generation",
            "Assets/_Project/Scripts/Items",
            "Assets/_Project/Scripts/UI",
            "Assets/_Project/Scripts/Save",
            "Assets/_Project/Data",
            "Assets/_Project/Data/Items",
            "Assets/_Project/Data/Enemies",
            "Assets/_Project/Data/Rooms",
            "Assets/_Project/Settings"
        };

        foreach (var d in dirs)
        {
            var dir = d;
            Safe("mkdir " + dir, () =>
            {
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            });
        }

        AssetDatabase.Refresh();
        AssetDatabase.SaveAssets();
        Debug.Log("[SETUP] DONE");
    }
}
