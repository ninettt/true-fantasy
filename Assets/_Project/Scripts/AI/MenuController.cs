using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 标题界面（菜单）的总控：开始游戏 / 设置 / 退出。
/// 挂在场景里一个空物体 Menu 上，按钮的 OnClick 拖对应的公开方法即可。
/// </summary>
public class MenuController : MonoBehaviour
{
    [Header("进游戏时加载的场景名（Build Settings 里的名字）")]
    public string gameSceneName = "SampleScene";

    [Header("设置面板（默认隐藏，点「设置」时打开）")]
    public GameObject settingsPanel;

    [Header("设置面板里的全屏按钮文字")]
    public TMPro.TextMeshProUGUI fullscreenLabel;

    void Start()
    {
        // 上一次玩到一半按了暂停，切回标题时要把时间恢复，否则界面是静止的
        Time.timeScale = 1f;
        if (settingsPanel != null) settingsPanel.SetActive(false);
        RefreshFullscreenLabel();
    }

    public void PlayGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName);
    }

    public void OpenSettings()
    {
        if (settingsPanel != null) settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    public void SetVolume(float value)
    {
        AudioListener.volume = Mathf.Clamp01(value);
    }

    public void ToggleFullscreen()
    {
        Screen.fullScreen = !Screen.fullScreen;
        RefreshFullscreenLabel();
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void RefreshFullscreenLabel()
    {
        if (fullscreenLabel != null)
            fullscreenLabel.text = Screen.fullScreen ? "全屏：开" : "全屏：关";
    }
}
