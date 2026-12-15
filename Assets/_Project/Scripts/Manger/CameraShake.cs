using Unity.Cinemachine;
using UnityEngine;

/// <summary>通过 Cinemachine Impulse 触发镜头抖动。</summary>
public class CameraShake : MonoBehaviour
{
    [Header("持续震动")]
    [Min(0.01f)] public float continuousInterval = 0.04f;
    [Min(0.01f)] public float continuousPulseDuration = 0.07f;
    [Min(0f)] public float continuousAmount = 0.16f;

    CinemachineImpulseSource source;
    bool continuous;
    float pulseTimer;

    void Awake()
    {
        source = GetComponent<CinemachineImpulseSource>();
        if (source == null) source = gameObject.AddComponent<CinemachineImpulseSource>();

        var definition = source.ImpulseDefinition;
        definition.ImpulseChannel = 1;
        definition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
        // Explosion 曲线有连续衰减回弹，比单次平滑 Bump 更像枪口冲击。
        definition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Explosion;

        foreach (var camera in FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None))
        {
            var listener = camera.GetComponent<CinemachineImpulseListener>();
            if (listener == null) listener = camera.gameObject.AddComponent<CinemachineImpulseListener>();
            listener.ApplyAfter = CinemachineCore.Stage.Noise;
            listener.ChannelMask = 1;
            listener.Gain = 1f;
            listener.Use2DDistance = true;
            listener.UseCameraSpace = true;
        }
    }

    void Update()
    {
        if (!continuous || Time.timeScale <= 0f) return;
        pulseTimer -= Time.deltaTime;
        if (pulseTimer > 0f) return;

        EmitImpulse(continuousPulseDuration, continuousAmount * Random.Range(0.8f, 1.2f));
        pulseTimer = continuousInterval;
    }

    /// <param name="seconds">抖动时长。</param>
    /// <param name="amount">抖动幅度；枪击效果可从 0.4 到 0.7 之间调。</param>
    public void Shake(float seconds, float amount)
    {
        EmitImpulse(seconds, amount);
    }

    public void SetContinuous(bool active)
    {
        if (continuous == active) return;
        continuous = active;
        if (active) pulseTimer = 0f;
    }

    void EmitImpulse(float seconds, float amount)
    {
        if (source == null) return;

        source.ImpulseDefinition.ImpulseDuration = Mathf.Max(0.01f, seconds);
        Vector2 direction = Random.insideUnitCircle.normalized;
        source.GenerateImpulseWithVelocity(new Vector3(direction.x, direction.y, 0f) * amount);
    }
}
