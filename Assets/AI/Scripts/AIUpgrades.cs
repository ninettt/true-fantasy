using UnityEngine;

/// <summary>
/// 三选一升级的全局状态。数值只在这里累乘，别的地方只读。
/// </summary>
public static class AIModifiers
{
    public static float SpeedMul = 1f;
    public static float DamageMul = 1f;
    public static float HealthMul = 1f;

    public static bool DashUnlocked;
    public static float DashCooldownMul = 1f;

    /// <summary>冲刺瞬间的临时倍率，由 AIDash 开关，平时恒为 1。</summary>
    public static float DashBoost = 1f;

    /// <summary>每次进游戏都归零，避免上一局的状态漏过来。</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Reset()
    {
        SpeedMul = 1f;
        DamageMul = 1f;
        HealthMul = 1f;
        DashUnlocked = false;
        DashCooldownMul = 1f;
        DashBoost = 1f;
    }
}

public enum AIUpgradeKind
{
    Speed,
    Damage,
    Health,
    Dash,
    DashCooldown
}

/// <summary>一条可选升级的静态描述（不含数值状态）。</summary>
public class AIUpgradeDef
{
    public AIUpgradeKind kind;
    public string title;
    public string desc;
    public string tag;
    public int maxStack;
    public Color color;

    public AIUpgradeDef(AIUpgradeKind kind, string title, string desc, string tag, int maxStack, Color color)
    {
        this.kind = kind;
        this.title = title;
        this.desc = desc;
        this.tag = tag;
        this.maxStack = maxStack;
        this.color = color;
    }
}

public static class AIUpgrades
{
    public static readonly AIUpgradeDef[] All =
    {
        new AIUpgradeDef(AIUpgradeKind.Speed,  "推进器过热", "移动速度 +15%",        "速度", 8, new Color(0.42f, 0.85f, 1f)),
        new AIUpgradeDef(AIUpgradeKind.Damage, "过载弹头",   "伤害 +20%",            "伤害", 8, new Color(1f, 0.45f, 0.45f)),
        new AIUpgradeDef(AIUpgradeKind.Health, "冗余内存",   "最大生命 +15%，并回血", "生命", 8, new Color(0.55f, 0.95f, 0.55f)),
        new AIUpgradeDef(AIUpgradeKind.Dash,   "临时进程",   "解锁冲刺（Shift 键）",  "能力", 1, new Color(0.95f, 0.72f, 1f)),
    };

    /// <summary>每层叠加的倍率/数值，集中放这里，改平衡只改这一处。</summary>
    public const float SpeedPerStack = 0.15f;
    public const float DamagePerStack = 0.20f;
    public const float HealthPerStack = 0.15f;

    public static void Apply(AIUpgradeKind kind, int stacksAfter)
    {
        switch (kind)
        {
            case AIUpgradeKind.Speed:
                AIModifiers.SpeedMul = Mathf.Pow(1f + SpeedPerStack, stacksAfter);
                break;
            case AIUpgradeKind.Damage:
                AIModifiers.DamageMul = Mathf.Pow(1f + DamagePerStack, stacksAfter);
                break;
            case AIUpgradeKind.Health:
                AIModifiers.HealthMul = Mathf.Pow(1f + HealthPerStack, stacksAfter);
                break;
            case AIUpgradeKind.Dash:
                AIModifiers.DashUnlocked = true;
                break;
        }
    }
}
