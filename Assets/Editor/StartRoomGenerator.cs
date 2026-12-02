using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 一键生成起始房（编译缓存）：地板 + 四面墙 + 门 + 出生点 + 三个"坏掉"的痕迹。
/// 生成在 (-20, 0)，并把门和出生点接到 GameManager 上。
/// 菜单：Tools → 真实幻想 → 生成起始房
/// </summary>
public static class StartRoomGenerator
{
    const string RootName = "StartRoom_Gen";
    const string WhiteSpritePath = "Assets/_Project/Art/Sprites/white.png";

    static readonly Color FloorColor = new Color(0.07f, 0.09f, 0.13f, 1f);
    static readonly Color WallColor = new Color(0.24f, 0.35f, 0.5f, 1f);
    static readonly Color GateColor = new Color(1f, 0.6f, 0.2f, 1f);

    [MenuItem("Tools/真实幻想/生成起始房")]
    public static void Generate()
    {
        Sprite sprite = LoadWhiteSprite();
        if (sprite == null)
        {
            Debug.LogError($"[起始房] 读不到 sprite：{WhiteSpritePath}");
            return;
        }

        GameObject old = GameObject.Find(RootName);
        if (old != null)
        {
            Object.DestroyImmediate(old);
            Debug.Log("[起始房] 删掉了旧的 " + RootName);
        }

        GameObject root = new GameObject(RootName);
        root.transform.position = new Vector3(-20f, 0f, 0f);

        // 地板 10 x 6
        MakeBlock(root, "Floor", Vector3.zero, new Vector3(10f, 6f, 1f), sprite, FloorColor, false);

        // 四面墙（厚 0.5，右墙留 2 格门洞）
        MakeBlock(root, "Wall_Top", new Vector3(0f, 3.25f, 0f), new Vector3(10.5f, 0.5f, 1f), sprite, WallColor, true);
        MakeBlock(root, "Wall_Bottom", new Vector3(0f, -3.25f, 0f), new Vector3(10.5f, 0.5f, 1f), sprite, WallColor, true);
        MakeBlock(root, "Wall_Left", new Vector3(-5.25f, 0f, 0f), new Vector3(0.5f, 7f, 1f), sprite, WallColor, true);
        MakeBlock(root, "Wall_Right_Low", new Vector3(5.25f, -2.25f, 0f), new Vector3(0.5f, 2.5f, 1f), sprite, WallColor, true);
        MakeBlock(root, "Wall_Right_High", new Vector3(5.25f, 2.25f, 0f), new Vector3(0.5f, 2.5f, 1f), sprite, WallColor, true);

        // 门（挡在门洞里）
        GameObject gateGo = MakeBlock(root, "Gate", new Vector3(5.25f, 0f, 0f), new Vector3(0.5f, 2f, 1f), sprite, GateColor, true);
        var gate = gateGo.AddComponent<SectorGate>();
        gate.blockCollider = gateGo.GetComponent<BoxCollider2D>();

        // 出生点
        GameObject spawn = new GameObject("Spawn");
        spawn.transform.SetParent(root.transform, false);
        spawn.transform.localPosition = Vector3.zero;

        // 三个"坏掉"的痕迹，默认全关，由 StartRoom 按局数打开
        List<GameObject> decay = new List<GameObject>();
        decay.Add(MakeBlock(root, "Decay_1_Noise", new Vector3(-4f, 2.2f, 0f), new Vector3(1.2f, 1.2f, 1f), sprite, new Color(0.55f, 0.55f, 0.55f, 0.35f), false));
        decay.Add(MakeBlock(root, "Decay_2_Hole", new Vector3(3.2f, -2.2f, 0f), new Vector3(1.6f, 1.6f, 1f), sprite, Color.black, false));
        decay.Add(MakeBlock(root, "Decay_3_Flicker", new Vector3(0f, 2.4f, 0f), new Vector3(2.2f, 0.12f, 1f), sprite, new Color(0.6f, 0.9f, 1f, 0.5f), false));

        foreach (GameObject d in decay) d.SetActive(false);

        var room = root.AddComponent<StartRoom>();
        room.decayStages = decay.ToArray();

        // 接到 GameManager
        var gm = Object.FindAnyObjectByType<GameManager>();
        if (gm != null)
        {
            gm.gate = gate;
            gm.startSpawn = spawn.transform;
            EditorUtility.SetDirty(gm);
            Debug.Log("[起始房] 门和出生点已接到 GameManager");
        }
        else
        {
            Debug.LogWarning("[起始房] 没找到 GameManager，门和出生点需要手动接");
        }

        Selection.activeGameObject = root;
        Debug.Log("[起始房] 生成完成，位置 (-20, 0)。记得 Ctrl+S");
    }

    static GameObject MakeBlock(GameObject parent, string name, Vector3 localPos, Vector3 size,
                                Sprite sprite, Color color, bool withCollider)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = size;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = 5;

        if (withCollider)
        {
            var box = go.AddComponent<BoxCollider2D>();
            box.size = Vector2.one;
        }

        return go;
    }

    static Sprite LoadWhiteSprite()
    {
        Object[] objs = AssetDatabase.LoadAllAssetsAtPath(WhiteSpritePath);
        foreach (Object o in objs)
        {
            if (o is Sprite s) return s;
        }
        return null;
    }
}
