// 《真实幻想》共用美术工具：圆点贴图、发光材质。
// 所有画面都靠这一张点贴图 + 顶点色搭出来，不依赖任何图片资源。

using UnityEngine;

public static class TFArt
{
    static Sprite _dot;
    static Texture2D _dotTex;

    /// <summary>一张 64x64 的柔和白点，边缘 alpha 渐隐。所有圆形都用它缩放而来。</summary>
    public static Sprite Dot
    {
        get
        {
            if (_dot != null) return _dot;

            const int S = 64;
            _dotTex = new Texture2D(S, S, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };

            var px = new Color32[S * S];
            float r = S * 0.5f;

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float dx = x - r + 0.5f;
                    float dy = y - r + 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / r;
                    float a = d >= 1f ? 0f : Mathf.Pow(1f - d, 1.6f);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            _dotTex.SetPixels32(px);
            _dotTex.Apply(false, false);

            _dot = Sprite.Create(_dotTex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f),
                S, 0, SpriteMeshType.FullRect);
            _dot.hideFlags = HideFlags.DontSave;
            return _dot;
        }
    }

    static Material _mat;

    /// <summary>Sprite 默认材质，用来画 LineRenderer。</summary>
    public static Material LineMat
    {
        get
        {
            if (_mat == null)
            {
                _mat = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.DontSave };
            }
            return _mat;
        }
    }

    /// <summary>造一个圆形子物体（远景光晕、粒子都用它）。</summary>
    public static SpriteRenderer Circle(Transform parent, string name, float diameter, Color color)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localScale = Vector3.one * diameter;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Dot;
        sr.color = color;
        return sr;
    }
}
