using UnityEngine;
using UnityEngine.InputSystem;

public class Eye : MonoBehaviour
{
    public enum AimMode { Manual, AutoLock }

    [Header("瞄准模式")]
    [Tooltip("开局使用的模式；运行中按 T 切换。也可以由 UI 按钮调用 ToggleAimMode。")]
    public AimMode aimMode = AimMode.Manual;

    [Header("自动锁定")]
    [Min(0f), Tooltip("自动锁定范围；设为 0 表示不限制距离。")]
    public float autoAimRange = 20f;
    [Min(0.02f), Tooltip("自动寻找最近敌人的间隔秒数。")]
    public float targetRefreshInterval = 0.12f;
    [Tooltip("自动锁定时是否也把 Boss 当作目标。")]
    public bool lockBosses = true;

    [Header("当前瞄准（运行时）")]
    public Transform currentTarget;
    public Vector3 world;
    public Vector2 eyeDir;

    [SerializeField] Camera cam;
    Vector2 mousePos;
    float targetRefreshTimer;

    void Awake()
    {
        if (cam == null) cam = Camera.main;
        if (Mouse.current != null) mousePos = Mouse.current.position.ReadValue();
    }

    // PlayerInput 的 Eye/Mouse 动作也会更新鼠标位置。
    void OnMouse(InputValue mouse) => mousePos = mouse.Get<Vector2>();

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame)
            ToggleAimMode();

        if (aimMode == AimMode.AutoLock)
            UpdateAutoAim();
        else
        {
            currentTarget = null;
            UpdateManualAim();
        }

        world.z = 0f;
        eyeDir = ((Vector2)world - (Vector2)transform.position).normalized;
        if (eyeDir.sqrMagnitude > 0.0001f)
        {
            float angle = Mathf.Atan2(eyeDir.x, eyeDir.y) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, -(angle - 90f));
        }
    }

    public void ToggleAimMode()
    {
        SetAimMode(aimMode == AimMode.Manual ? AimMode.AutoLock : AimMode.Manual);
    }

    public void SetAimMode(AimMode mode)
    {
        aimMode = mode;
        currentTarget = null;
        targetRefreshTimer = 0f;
    }

    void UpdateManualAim()
    {
        if (Mouse.current != null) mousePos = Mouse.current.position.ReadValue();
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        world = cam.ScreenToWorldPoint(mousePos);
    }

    void UpdateAutoAim()
    {
        targetRefreshTimer -= Time.deltaTime;
        if (targetRefreshTimer <= 0f || currentTarget == null || !currentTarget.gameObject.activeInHierarchy)
        {
            currentTarget = FindNearestTarget();
            targetRefreshTimer = targetRefreshInterval;
        }

        // 没有可锁定目标时退回鼠标瞄准。
        if (currentTarget != null) world = currentTarget.position;
        else UpdateManualAim();
    }

    Transform FindNearestTarget()
    {
        float closestSqrDistance = autoAimRange > 0f
            ? autoAimRange * autoAimRange
            : float.PositiveInfinity;
        Transform nearest = null;
        Vector2 origin = transform.position;

        foreach (var enemy in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
        {
            if (enemy == null || enemy.health <= 0f) continue;
            ConsiderTarget(enemy.transform, origin, ref closestSqrDistance, ref nearest);
        }

        if (lockBosses)
        {
            foreach (var boss in FindObjectsByType<Boss>(FindObjectsSortMode.None))
            {
                if (boss == null || boss.health <= 0f) continue;
                ConsiderTarget(boss.transform, origin, ref closestSqrDistance, ref nearest);
            }
        }

        return nearest;
    }

    static void ConsiderTarget(Transform candidate, Vector2 origin, ref float closestSqrDistance, ref Transform nearest)
    {
        float distance = ((Vector2)candidate.position - origin).sqrMagnitude;
        if (distance >= closestSqrDistance) return;
        closestSqrDistance = distance;
        nearest = candidate;
    }
}
