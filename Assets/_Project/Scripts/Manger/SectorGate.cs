using UnityEngine;

/// <summary>
/// 扇区闸门：清空前挡住去路，清空后打开。
/// 挂在一个带 BoxCollider2D + SpriteRenderer 的物体上（比如起始房右边那道门）。
/// 代码里调用 Open() / Close() 切换；也可以在 Inspector 里勾 startOpen 决定初始状态。
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class SectorGate : MonoBehaviour
{
    [Header("引用（留空会自动取本物体上的）")]
    public Collider2D blockCollider;
    public SpriteRenderer gateSprite;

    [Header("初始状态")]
    public bool startOpen = true;

    [Header("外观")]
    public Color closedColor = new Color(1f, 0.45f, 0.25f, 0.85f);
    public Color openColor = new Color(0.6f, 0.9f, 1f, 0.15f);
    [Tooltip("颜色过渡速度，0 = 瞬间切换")]
    public float fadeSpeed = 6f;

    private bool isOpen;
    private Color targetColor;

    public bool IsOpen { get { return isOpen; } }

    private void Start()
    {
        if (blockCollider == null) blockCollider = GetComponent<Collider2D>();
        if (gateSprite == null) gateSprite = GetComponent<SpriteRenderer>();

        if (startOpen) Open(); else Close();
        if (gateSprite != null) gateSprite.color = targetColor;
    }

    private void Update()
    {
        if (gateSprite == null || fadeSpeed <= 0f) return;
        gateSprite.color = Color.Lerp(gateSprite.color, targetColor, Time.unscaledDeltaTime * fadeSpeed);
    }

    public void Open()
    {
        isOpen = true;
        if (blockCollider != null) blockCollider.enabled = false;
        targetColor = openColor;
        if (fadeSpeed <= 0f && gateSprite != null) gateSprite.color = targetColor;
    }

    public void Close()
    {
        isOpen = false;
        if (blockCollider != null) blockCollider.enabled = true;
        targetColor = closedColor;
        if (fadeSpeed <= 0f && gateSprite != null) gateSprite.color = targetColor;
    }
}
