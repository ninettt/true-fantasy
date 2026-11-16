using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 挂在音量滑条上：运行时把滑条的拖动结果接到 AudioListener.volume。
/// （编辑器脚本不能把「滑条当前值」序列化成按钮事件，所以这一步必须在运行时做。）
/// </summary>
[RequireComponent(typeof(Slider))]
public class MenuVolumeSlider : MonoBehaviour
{
    [Range(0f, 1f)] public float defaultVolume = 0.8f;

    Slider slider;

    void Awake()
    {
        slider = GetComponent<Slider>();
        if (slider == null) return;

        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = AudioListener.volume > 0.001f ? AudioListener.volume : defaultVolume;
        AudioListener.volume = slider.value;

        slider.onValueChanged.AddListener(OnChanged);
    }

    void OnDestroy()
    {
        if (slider != null) slider.onValueChanged.RemoveListener(OnChanged);
    }

    void OnChanged(float v) => AudioListener.volume = Mathf.Clamp01(v);
}
