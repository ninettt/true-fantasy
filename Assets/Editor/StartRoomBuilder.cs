using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 生成起始房（编译缓存）的外形占位。
/// 白色方块拼比例，看完觉得对，再把 Sprite 换成正式美术。
/// 菜单：Tools / 真实幻想 / 生成起始房外形
/// </summary>
public static class StartRoomBuilder
{
    const string MENU = "Tools/真实幻想/生成起始房外形";

    const float W = 10f;       // 房间宽（单位 = 格子，PPU 为 1 的占位方块）
    const float H = 6f;        // 房间高
    const float TH = 0.5f;     // 墙厚
    const float GATE_W = 2f;   // 闸门宽（缺口高度）
    const float GATE_Y = 2f;   // 闸门底边 y

    static readonly Vector3 Origin = new Vector3(-20f, 0f, 0f);

    [MenuItem(MENU)]
    static void Build()
    {
        var old = GameObject.Find("StartRoom_Gen");
        if (old != null) Object.DestroyImmediate(old);

        var sprite = EnsureWhiteSprite();
        if (sprite == null)
        {
            Debug.LogError("[起始房] 无法创建占位 Sprite，生成中止");
            return;
        }

        var root = new GameObject("StartRoom_Gen");
        root.transform.position = Origin;

        var cFloor = new Color(0.07f, 0.09f, 0.13f);
        var cWall = new Color(0.20f, 0.32f, 0.48f);
        var cGate = new Color(0.85f, 0.55f, 0.20f);
        var cComp = new Color(0.35f, 0.85f, 0.95f);

        // 地面（不需要碰撞，玩家在上面走）
        Box("Floor", root.transform, sprite, W / 2f, H / 2f, W, H, cFloor, -10, false);

        // 四边墙：全部带碰撞
        Box("Wall_Top", root.transform, sprite, W / 2f, H - TH / 2f, W, TH, cWall, -5, true);
        Box("Wall_Bottom", root.transform, sprite, W / 2f, TH / 2f, W, TH, cWall, -5, true);
        Box("Wall_Left", root.transform, sprite, TH / 2f, H / 2f, TH, H, cWall, -5, true);

        // 右墙：闸门下方一段 + 上方一段，中间留缺口
        Box("Wall_Right_Low", root.transform, sprite, W - TH / 2f, GATE_Y / 2f, TH, GATE_Y, cWall, -5, true);
        float upperBottom = GATE_Y + GATE_W;
        float upperH = (H - TH) - upperBottom;
        if (upperH > 0f)
            Box("Wall_Right_High", root.transform, sprite, W - TH / 2f, upperBottom + upperH / 2f, TH, upperH, cWall, -5, true);

        // 闸门（挡住缺口，清空后才开）
        var gate = Box("Gate", root.transform, sprite, W - TH / 2f, GATE_Y + GATE_W / 2f, TH * 0.8f, GATE_W, cGate, -4, true);

        // 编译台（纯视觉，不挡路）
        Box("CompilePad", root.transform, sprite, W / 2f, H / 2f, 1.6f, 1.6f, cComp, -3, false);

        Selection.activeGameObject = root;
        EditorGUIUtility.PingObject(root);
        Debug.Log($"[起始房] 已生成 StartRoom_Gen，位置 {Origin}，尺寸 {W} x {H}，门在右侧 y={GATE_Y}..{GATE_Y + GATE_W}；墙和门已带碰撞体");
    }

    static GameObject Box(string name, Transform parent, Sprite sp, float cx, float cy, float w, float h, Color c, int order, bool withCollider)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(cx, cy, 0f);
        go.transform.localScale = new Vector3(w, h, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.color = c;
        sr.sortingOrder = order;

        if (withCollider)
        {
            // SpriteRenderer 的 localScale 会一起缩放 BoxCollider2D，所以 size 保持 1 即可覆盖整块
            var col = go.AddComponent<BoxCollider2D>();
            col.size = Vector2.one;
            col.offset = Vector2.zero;
        }

        return go;
    }

    /// <summary>确保 Assets/_Project/Art/white.png 存在并作为 1x1 白色 Sprite（PPU=1）。</summary>
    static Sprite EnsureWhiteSprite()
    {
        const string dir = "Assets/_Project/Art";
        const string path = dir + "/white.png";

        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

        if (!File.Exists(path))
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null && (imp.textureType != TextureImporterType.Sprite || imp.spritePixelsPerUnit != 1f))
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spritePixelsPerUnit = 1f;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
