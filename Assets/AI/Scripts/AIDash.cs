using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 冲刺：解锁后按 Shift 短暂加速。挂在 Player 上。
/// 不直接改 player.speed，只开关 AIModifiers.DashBoost，由 AIRoundUpgrade 每帧统一写回速度。
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class AIDash : MonoBehaviour
{
    public float boost = 3.2f;
    public float duration = 0.14f;
    public float cooldown = 1.2f;

    float readyAt;
    bool dashing;
    Rigidbody2D rid;

    void Awake()
    {
        rid = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        if (!AIModifiers.DashUnlocked) return;
        if (dashing) return;
        if (Time.time < readyAt) return;

        var kb = Keyboard.current;
        if (kb == null) return;
        if (!kb.leftShiftKey.wasPressedThisFrame && !kb.spaceKey.wasPressedThisFrame) return;

        StartCoroutine(DoDash());
    }

    IEnumerator DoDash()
    {
        dashing = true;
        readyAt = Time.time + cooldown * AIModifiers.DashCooldownMul;
        AIModifiers.DashBoost = boost;

        yield return new WaitForSeconds(duration);

        AIModifiers.DashBoost = 1f;
        dashing = false;
    }

    void OnDisable()
    {
        AIModifiers.DashBoost = 1f;
        dashing = false;
    }
}
