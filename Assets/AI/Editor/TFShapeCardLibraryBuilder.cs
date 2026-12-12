using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class TFShapeCardLibraryBuilder
{
    const string Folder = "Assets/AI/Resources/ShapeCards";

    struct CardPreset
    {
        public string file, title, description;
        public TFShapeDemo.Stat stat;
        public Vector2Int[] cells;
        public Color tint;
        public float value;

        public CardPreset(string file, string title, string description, TFShapeDemo.Stat stat,
            Vector2Int[] cells, Color tint, float value)
        {
            this.file = file;
            this.title = title;
            this.description = description;
            this.stat = stat;
            this.cells = cells;
            this.tint = tint;
            this.value = value;
        }
    }

    static readonly CardPreset[] Presets =
    {
        new CardPreset("Move_Single", "单格疾步", "轻巧的一格积木", TFShapeDemo.Stat.Move,
            new[] { new Vector2Int(0, 0) }, new Color(1f, .78f, .25f), 1.5f),
        new CardPreset("Speed_Double", "双格连击", "横向两格", TFShapeDemo.Stat.AttackSpeed,
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0) }, new Color(.3f, .85f, 1f), 2f),
        new CardPreset("Health_L", "L形坚固块", "三格 L 形", TFShapeDemo.Stat.Health,
            new[] { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) }, new Color(.4f, 1f, .55f), 8f),
        new CardPreset("Damage_Square", "四格重砖", "二乘二方块", TFShapeDemo.Stat.Damage,
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) }, new Color(1f, .38f, .36f), 3f),
        new CardPreset("Damage_T", "T形冲击", "四格 T 形", TFShapeDemo.Stat.Damage,
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(1, 1) }, new Color(1f, .55f, .28f), 2f),
        new CardPreset("Speed_Z", "Z形连击", "四格折线", TFShapeDemo.Stat.AttackSpeed,
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, 1), new Vector2Int(2, 1) }, new Color(.35f, .72f, 1f), 2f),
        new CardPreset("Health_Cross", "十字核心", "五格十字", TFShapeDemo.Stat.Health,
            new[] { new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1), new Vector2Int(1, 2) }, new Color(.48f, .9f, .55f), 4f)
    };

    public static List<TFShapeCardData> EnsureDefaults()
    {
        Directory.CreateDirectory(Folder);
        var cards = new List<TFShapeCardData>(Presets.Length);
        bool changed = false;

        foreach (var preset in Presets)
        {
            string path = Folder + "/" + preset.file + ".asset";
            var card = AssetDatabase.LoadAssetAtPath<TFShapeCardData>(path);
            if (card == null)
            {
                card = ScriptableObject.CreateInstance<TFShapeCardData>();
                card.displayName = preset.title;
                card.description = preset.description;
                card.cells = new List<Vector2Int>(preset.cells);
                card.tint = preset.tint;
                card.stat = preset.stat;
                card.valuePerCell = preset.value;
                card.copies = 8;
                card.drawWeight = 1f;
                AssetDatabase.CreateAsset(card, path);
                changed = true;
            }
            cards.Add(card);
        }

        if (changed) AssetDatabase.SaveAssets();
        return cards;
    }

    public static bool AssignIfEmpty(TFShapeDemo demo)
    {
        if (demo == null) return false;
        if (demo.cardPool != null)
            foreach (var card in demo.cardPool)
                if (card != null) return false;
        demo.cardPool = EnsureDefaults();
        EditorUtility.SetDirty(demo);
        return true;
    }

    [MenuItem("True Fantasy/创建默认积木卡片", false, 21)]
    static void CreateDefaultsMenu()
    {
        var cards = EnsureDefaults();
        var demo = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponent<TFShapeDemo>() : null;
        if (demo != null && AssignIfEmpty(demo))
            EditorSceneManager.MarkSceneDirty(demo.gameObject.scene);
        Selection.objects = cards.ToArray();
        EditorUtility.DisplayDialog("积木卡片", "已准备 " + cards.Count + " 种默认卡片。可在 Assets/AI/Resources/ShapeCards 中编辑或复制。", "好");
    }
}
