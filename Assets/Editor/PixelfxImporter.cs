using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// pixelfx 精灵表导入器。
///
/// pixelfx 导出的每张精灵表是「一个 png + 一个同名 json」，json 是 Aseprite 格式。
/// Unity 自带的 Aseprite Importer 只吃 .aseprite 源文件，不吃这个 json，
/// 所以这里自己读 json：切图、按 pivot 设锚点、按 fps 生成 AnimationClip。
///
/// 用法：把 png 和 json 成对放进 Assets/Pixelfx/ 下任意子目录，
/// 然后菜单 Tools ▸ Pixelfx ▸ 重新导入全部。
/// </summary>
public static class PixelfxImporter
{
    /// <summary>每个 Unity 单位多少像素。资源包常用 16，改这里就行。</summary>
    const int PixelsPerUnit = 16;

    const string Root = "Assets/Pixelfx";
    const string ClipFolder = "Assets/Pixelfx/Clips";

    // ---- json 结构（只声明用得到的字段，JsonUtility 会忽略其余）----

    [System.Serializable]
    public class RectData { public int x, y, w, h; }

    [System.Serializable]
    public class FrameData
    {
        public string filename;
        public RectData frame;
        public int duration;
    }

    [System.Serializable]
    public class SizeData { public int w, h; }

    [System.Serializable]
    public class PixelfxInfo
    {
        public string id;
        public string name;
        public int fps;
        public bool loop;
        public int frames;
        public int[] frameSize;
        public int[] pivot;
        public int columns;
    }

    [System.Serializable]
    public class MetaInfo
    {
        public SizeData size;
        public PixelfxInfo pixelfx;
    }

    [System.Serializable]
    public class SheetData
    {
        public FrameData[] frames;
        public MetaInfo meta;
    }

    [MenuItem("Tools/Pixelfx/重新导入全部")]
    public static void ImportAll()
    {
        if (!Directory.Exists(Root))
        {
            Debug.LogError($"[pixelfx] 找不到 {Root}，先把 png + json 放进去。");
            return;
        }

        if (!AssetDatabase.IsValidFolder(ClipFolder))
            AssetDatabase.CreateFolder("Assets/Pixelfx", "Clips");

        var pngs = Directory.GetFiles(Root, "*.png", SearchOption.AllDirectories)
                            .Select(p => p.Replace('\\', '/'))
                            .OrderBy(p => p)
                            .ToArray();

        int ok = 0, skipped = 0;
        foreach (var png in pngs)
        {
            if (ImportOne(png)) ok++;
            else skipped++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[pixelfx] 导入完成：{ok} 张，跳过 {skipped} 张（缺同名 json 或已是最新）。");
    }

    static bool ImportOne(string pngPath)
    {
        var jsonPath = Path.ChangeExtension(pngPath, ".json");
        if (!File.Exists(jsonPath)) return false;

        SheetData sheet;
        try
        {
            sheet = JsonUtility.FromJson<SheetData>(File.ReadAllText(jsonPath));
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[pixelfx] 读不懂 {jsonPath}：{e.Message}");
            return false;
        }

        if (sheet?.frames == null || sheet.frames.Length == 0 || sheet.meta?.pixelfx == null)
        {
            Debug.LogError($"[pixelfx] {jsonPath} 里没有 frames / meta.pixelfx。");
            return false;
        }

        var info = sheet.meta.pixelfx;
        int sheetW = sheet.meta.size != null ? sheet.meta.size.w : 0;
        int sheetH = sheet.meta.size != null ? sheet.meta.size.h : 0;
        if (sheetW == 0 || sheetH == 0)
        {
            Debug.LogError($"[pixelfx] {jsonPath} 缺 meta.size。");
            return false;
        }

        // ---- 1. 贴图导入设置 ----

        var importer = AssetImporter.GetAtPath(pngPath) as TextureImporter;
        if (importer == null)
        {
            AssetDatabase.ImportAsset(pngPath);
            importer = AssetImporter.GetAtPath(pngPath) as TextureImporter;
            if (importer == null) return false;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;

        // ---- 2. 按 json 切图 ----

        int fw = info.frameSize != null && info.frameSize.Length >= 2 ? info.frameSize[0] : sheet.frames[0].frame.w;
        int fh = info.frameSize != null && info.frameSize.Length >= 2 ? info.frameSize[1] : sheet.frames[0].frame.h;

        // json 的 pivot 是「像素坐标，左上原点」；Unity 的 pivot 是「0..1，左下原点」
        float pivotX = 0.5f, pivotY = 0.5f;
        if (info.pivot != null && info.pivot.Length >= 2 && fw > 0 && fh > 0)
        {
            pivotX = info.pivot[0] / (float)fw;
            pivotY = 1f - info.pivot[1] / (float)fh;
        }

        var metas = new SpriteMetaData[sheet.frames.Length];
        for (int i = 0; i < sheet.frames.Length; i++)
        {
            var f = sheet.frames[i];
            // 同样的问题：json 的 y 从左上，Unity 的 rect 从左下
            float y = sheetH - f.frame.y - f.frame.h;
            metas[i] = new SpriteMetaData
            {
                name = $"{info.id.Replace('/', '_')}_{i:000}",
                rect = new Rect(f.frame.x, y, f.frame.w, f.frame.h),
                alignment = (int)SpriteAlignment.Custom,
                pivot = new Vector2(pivotX, pivotY),
                border = Vector4.zero,
            };
        }
        importer.spritesheet = metas;
        importer.SaveAndReimport();

        // ---- 3. 生成 AnimationClip ----

        var sprites = AssetDatabase.LoadAllAssetsAtPath(pngPath)
                                   .OfType<Sprite>()
                                   .OrderBy(s => s.name)
                                   .ToArray();
        if (sprites.Length != metas.Length)
        {
            Debug.LogWarning($"[pixelfx] {pngPath} 切出 {sprites.Length} 张，json 里是 {metas.Length} 张，跳过动画生成。");
            return true;
        }

        float fps = info.fps > 0 ? info.fps : 30f;
        var clip = new AnimationClip { name = info.id.Replace('/', '_'), frameRate = fps };

        var binding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = "",
            propertyName = "m_Sprite",
        };

        var keys = new ObjectReferenceKeyframe[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = sprites[i] };

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        var clipPath = $"{ClipFolder}/{clip.name}.anim";
        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (existing != null) AssetDatabase.DeleteAsset(clipPath);
        AssetDatabase.CreateAsset(clip, clipPath);

        // 循环设置必须在 clip 已经成为资源之后再写，否则会被丢掉
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = info.loop;
        settings.stopTime = sprites.Length / fps;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);

        return true;
    }

    /// <summary>放进 Assets/Pixelfx 的图第一次被 Unity 看到时，自动跑一遍。</summary>
    class Watcher : AssetPostprocessor
    {
        static bool _queued;

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            bool touched = imported.Any(p =>
                p.StartsWith(Root + "/") && p.EndsWith(".json", System.StringComparison.OrdinalIgnoreCase));
            if (!touched || _queued) return;

            _queued = true;
            EditorApplication.delayCall += () =>
            {
                _queued = false;
                ImportAll();
            };
        }
    }
}
