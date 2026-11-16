using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 每回合结束弹三选一。
/// 不接管 GameManager，只观察它把 Time.timeScale 设成 0 的时机，弹完后调 ResumeGame 继续。
/// </summary>
public class AIRoundUpgrade : MonoBehaviour
{
    [Header("字体（留空则用 TMP 默认）")]
    public TMP_FontAsset fontAsset;

    [Header("调试")]
    public bool logEnabled = true;

    GameManager gm;
    Player player;
    AIUpgradePanelUI panel;

    readonly Dictionary<AIUpgradeKind, int> stacks = new Dictionary<AIUpgradeKind, int>();

    float baseSpeed = 1f;
    float baseMaxHealth = 1f;
    bool baseCached;
    bool prevPaused;
    bool panelOpen;
    int lastPickedRound = -1;

    IEnumerator Start()
    {
        gm = GameManager.instance != null ? GameManager.instance : FindAnyObjectByType<GameManager>();
        if (gm == null)
        {
            Debug.LogError("[AIRoundUpgrade] 场景里没有 GameManager，三选一不会生效。");
            enabled = false;
            yield break;
        }

        player = gm.player != null ? gm.player : FindAnyObjectByType<Player>();

        // 等一帧，让 Player.Start() 把 Health = MaxHealth 跑完，再记基准值
        yield return null;
        CacheBase();

        panel = AIUpgradePanelUI.Create(transform, fontAsset, OnPicked);

        if (logEnabled)
            Debug.Log($"[AIRoundUpgrade] 就绪。基础速度 {baseSpeed:0.##}，基础生命 {baseMaxHealth:0.##}");
    }

    void CacheBase()
    {
        if (player == null) return;
        baseSpeed = player.speed;
        baseMaxHealth = player.MaxHealth;
        baseCached = true;
    }

    void Update()
    {
        if (!baseCached || panel == null) return;

        // 速度每帧写回：升级倍率 + 冲刺临时倍率 + 击退期间不覆盖
        // 注意用 GameManager.gameTime，和 Player 内部的计时基准保持一致
        if (player != null)
        {
            if (gm.gameTime - player.LastDamTime > player.knockTime)
                player.speed = baseSpeed * AIModifiers.SpeedMul * AIModifiers.DashBoost;
        }

        bool paused = Time.timeScale < 0.001f && gm.gameTime <= 0.0001f;
        if (paused && !prevPaused && !panelOpen) OnRoundEnd();
        prevPaused = paused;
    }

    void OnRoundEnd()
    {
        // 最后一回合是结算，不弹升级
        if (gm.round >= gm.maxRound)
        {
            if (logEnabled) Debug.Log($"[AIRoundUpgrade] round {gm.round} / max {gm.maxRound} 已到最后一回合，跳过。");
            return;
        }

        if (gm.restPanel != null && gm.restPanel.activeSelf)
            gm.restPanel.SetActive(false);

        var options = RollOptions(3);
        if (options.Count == 0)
        {
            if (logEnabled) Debug.Log("[AIRoundUpgrade] 所有升级都满级了，直接继续。");
            gm.ResumeGame();
            return;
        }

        panelOpen = true;
        lastPickedRound = gm.round;
        panel.Show(gm.round + 1, options, StacksOf);
    }

    List<AIUpgradeDef> RollOptions(int count)
    {
        var pool = new List<AIUpgradeDef>();
        foreach (var def in AIUpgrades.All)
            if (StacksOf(def) < def.maxStack) pool.Add(def);

        var result = new List<AIUpgradeDef>();
        for (int i = 0; i < count && pool.Count > 0; i++)
        {
            int idx = Random.Range(0, pool.Count);
            result.Add(pool[idx]);
            pool.RemoveAt(idx);   // 同一轮不重复
        }
        return result;
    }

    int StacksOf(AIUpgradeDef def)
    {
        return stacks.TryGetValue(def.kind, out var n) ? n : 0;
    }

    void OnPicked(AIUpgradeDef def)
    {
        int n = StacksOf(def) + 1;
        stacks[def.kind] = n;
        AIUpgrades.Apply(def.kind, n);

        if (def.kind == AIUpgradeKind.Dash) EnsureDash();
        if (def.kind == AIUpgradeKind.Health) SyncHealth();

        panelOpen = false;

        if (logEnabled)
            Debug.Log($"[AIRoundUpgrade] 拿了「{def.title}」×{n} → 速度×{AIModifiers.SpeedMul:0.##} 伤害×{AIModifiers.DamageMul:0.##} 生命×{AIModifiers.HealthMul:0.##}");

        gm.ResumeGame();
    }

    void EnsureDash()
    {
        if (player == null) return;
        if (player.GetComponent<AIDash>() == null)
            player.gameObject.AddComponent<AIDash>();
    }

    void SyncHealth()
    {
        if (player == null) return;

        float newMax = baseMaxHealth * AIModifiers.HealthMul;
        float delta = newMax - player.MaxHealth;

        player.MaxHealth = newMax;
        player.Health = Mathf.Clamp(player.Health + Mathf.Max(delta, 0f), 0f, newMax);

        if (player.healthSlider != null)
            player.healthSlider.value = player.Health / newMax;
    }

    /// <summary>给外部（比如结算面板）读当前叠了几层。</summary>
    public int GetStacks(AIUpgradeKind kind) => stacks.TryGetValue(kind, out var n) ? n : 0;
}
