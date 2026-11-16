using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class QualitySetup
{
    const string SettingsDir = "Assets/Settings";
    const string SrcUrp = SettingsDir + "/UniversalRP.asset";
    const string SrcRenderer = SettingsDir + "/Renderer2D.asset";
    const string MobileUrp = SettingsDir + "/UniversalRP_Mobile.asset";
    const string MobileRenderer = SettingsDir + "/Renderer2D_Mobile.asset";

    [MenuItem("Tools/2. 配置画质分级 (PC / Mobile)")]
    public static void Run()
    {
        // 1. 复制出移动端专用资产
        if (!AssetDatabase.CopyAsset(SrcRenderer, MobileRenderer))
            Debug.LogWarning("[Q] 渲染器复制失败（可能已存在）");
        if (!AssetDatabase.CopyAsset(SrcUrp, MobileUrp))
            Debug.LogWarning("[Q] 管线复制失败（可能已存在）");
        AssetDatabase.Refresh();

        var mobUrp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(MobileUrp);
        var mobRen = AssetDatabase.LoadAssetAtPath<Renderer2DData>(MobileRenderer);
        if (mobUrp == null) { Debug.LogError("[Q] 找不到 " + MobileUrp); return; }

        // 2. 移动管线指向移动渲染器 + 关掉吃性能的开关
        var soUrp = new SerializedObject(mobUrp);
        SetObj(soUrp, "m_RendererDataList", mobRen);
        SetFloat(soUrp, "m_RenderScale", 1f);
        SetBool(soUrp, "m_SupportsHDR", false);
        SetInt(soUrp, "m_MSAA", 1);
        SetBool(soUrp, "m_SupportsCameraDepthTexture", false);
        SetBool(soUrp, "m_SupportsCameraOpaqueTexture", false);
        soUrp.ApplyModifiedPropertiesWithoutUndo();

        if (mobRen != null)
        {
            var soRen = new SerializedObject(mobRen);
            SetFloat(soRen, "m_LightRenderTextureScale", 0.5f);
            soRen.ApplyModifiedPropertiesWithoutUndo();
        }

        // 3. 加一个 Mobile 画质档
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset");
        if (assets == null || assets.Length == 0) { Debug.LogError("[Q] 读不到 QualitySettings"); return; }
        var soQ = new SerializedObject(assets[0]);
        var arr = soQ.FindProperty("m_QualitySettings");
        bool exists = false;
        for (int i = 0; i < arr.arraySize; i++)
            if (arr.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == "Mobile") exists = true;

        if (!exists)
        {
            int idx = arr.arraySize;
            arr.InsertArrayElementAtIndex(idx);
            var e = arr.GetArrayElementAtIndex(idx);
            e.FindPropertyRelative("name").stringValue = "Mobile";
            e.FindPropertyRelative("customRenderPipeline").objectReferenceValue = mobUrp;
            e.FindPropertyRelative("pixelLightCount").intValue = 0;
            e.FindPropertyRelative("antiAliasing").intValue = 0;
            e.FindPropertyRelative("vSyncCount").intValue = 0;
            e.FindPropertyRelative("shadows").intValue = 0;
            e.FindPropertyRelative("shadowResolution").intValue = 0;
            Debug.Log("[Q] 已新增 Mobile 画质档，索引 " + idx);
        }
        else
        {
            Debug.Log("[Q] Mobile 档已存在，跳过新增");
        }

        // 4. 安卓默认用 Mobile 档
        try
        {
            var per = soQ.FindProperty("m_PerPlatformDefaultQuality");
            if (per != null)
            {
                for (int i = 0; i < per.arraySize; i++)
                {
                    var kv = per.GetArrayElementAtIndex(i);
                    var key = kv.FindPropertyRelative("first");
                    var val = kv.FindPropertyRelative("second");
                    if (val != null && key != null && key.stringValue == "Android")
                    {
                        val.intValue = arr.arraySize - 1;
                        Debug.Log("[Q] Android 默认画质 = Mobile");
                    }
                }
            }
        }
        catch (System.Exception ex) { Debug.LogWarning("[Q] 安卓默认画质没设上: " + ex.Message); }

        soQ.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        Debug.Log("[Q] 完成：PC 用 UniversalRP，移动端用 UniversalRP_Mobile");
    }

    static void SetBool(SerializedObject so, string n, bool v)
    { var p = so.FindProperty(n); if (p != null) p.boolValue = v; }
    static void SetFloat(SerializedObject so, string n, float v)
    { var p = so.FindProperty(n); if (p != null) p.floatValue = v; }
    static void SetInt(SerializedObject so, string n, int v)
    { var p = so.FindProperty(n); if (p != null) p.intValue = v; }
    static void SetObj(SerializedObject so, string n, Object o)
    {
        var p = so.FindProperty(n);
        if (p != null && p.isArray && p.arraySize > 0) p.GetArrayElementAtIndex(0).objectReferenceValue = o;
    }
}
