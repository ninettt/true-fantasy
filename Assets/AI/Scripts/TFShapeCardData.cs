using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "True Fantasy/积木卡片", fileName = "ShapeCard")]
public class TFShapeCardData : ScriptableObject
{
    [Header("卡片内容")]
    public string displayName = "新积木";
    [TextArea] public string description;
    [Tooltip("每个坐标代表相对锚点的一格；坐标可自定义，但不能重复。")]
    public List<Vector2Int> cells = new List<Vector2Int> { Vector2Int.zero };
    public Color tint = Color.white;

    [Header("属性")]
    public TFShapeDemo.Stat stat;
    [Tooltip("每个形状格增加的属性；整块卡的加成 = 格数 × 此数值。")]
    [Min(0f)] public float valuePerCell = 1f;

    [Header("抽取")]
    [Tooltip("该卡片进入抽取池的数量；0 表示不抽到。")]
    [Min(0)] public int copies = 4;
    [Min(0f), Tooltip("相对抽取权重；实际概率还会乘以剩余数量")]
    public float drawWeight = 1f;
}
