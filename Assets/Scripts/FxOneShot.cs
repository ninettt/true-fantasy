using UnityEngine;

/// <summary>
/// 一次性特效：播完自动销毁。
///
/// 用法：特效物体上挂 Animator + 这个脚本，把 Animator 的 Controller 指向对应的 .controller。
/// 播放时长默认取 Controller 里最长的 clip；想手动控制就填 overrideLifetime。
/// </summary>
[RequireComponent(typeof(Animator))]
public class FxOneShot : MonoBehaviour
{
    [Tooltip("留 0 就用动画本身长度")]
    public float overrideLifetime = 0f;

    [Tooltip("播放完是否自动销毁")]
    public bool destroyOnFinish = true;

    void Start()
    {
        if (!destroyOnFinish) return;

        float t = overrideLifetime;
        if (t <= 0f)
        {
            var ac = GetComponent<Animator>().runtimeAnimatorController;
            if (ac != null)
                foreach (var c in ac.animationClips)
                    t = Mathf.Max(t, c.length);
        }
        if (t <= 0f) t = 1f;

        Destroy(gameObject, t);
    }
}
