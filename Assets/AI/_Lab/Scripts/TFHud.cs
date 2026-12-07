// 《真实幻想》垂直切片的 HUD。
// 全用 OnGUI 画，不建 Canvas —— 现在这个阶段能看清就行。

using UnityEngine;
using UnityEngine.InputSystem;

public class TFHud : MonoBehaviour
{
    GUIStyle big;
    GUIStyle mid;
    GUIStyle small;
    GUIStyle center;
    Texture2D bar;
    Texture2D barBg;

    void EnsureStyles()
    {
        if (big != null) return;

        big = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold };
        mid = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
        small = new GUIStyle(GUI.skin.label) { fontSize = 17 };
        center = new GUIStyle(GUI.skin.label)
        {
            fontSize = 44,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };

        bar = new Texture2D(1, 1);
        bar.SetPixel(0, 0, Color.white);
        bar.Apply();

        barBg = new Texture2D(1, 1);
        barBg.SetPixel(0, 0, new Color(0.12f, 0.16f, 0.22f, 0.9f));
        barBg.Apply();
    }

    void OnGUI()
    {
        EnsureStyles();

        var game = TFGame.Instance;
        if (game == null || game.Player == null) return;

        var player = game.Player;
        float W = Screen.width;
        float H = Screen.height;

        // ---------- 左上：波次 ----------
        mid.normal.textColor = new Color(0.55f, 0.92f, 1f);
        GUI.Label(new Rect(32, 22, 420, 32), "第 " + game.Wave + " / " + game.totalWaves + " 波", mid);

        small.normal.textColor = new Color(0.55f, 0.92f, 1f, 0.65f);
        string waveLine;
        if (game.CurrentState != TFGame.State.Playing)
            waveLine = "—";
        else if (game.BreakLeft > 0.01f)
            waveLine = "下一波 " + Mathf.CeilToInt(game.BreakLeft) + " 秒后开始";
        else
            waveLine = "本波剩余 " + Mathf.CeilToInt(Mathf.Max(0, game.WaveTimeLeft)) + " 秒";

        GUI.Label(new Rect(32, 58, 460, 26), waveLine, small);

        GUI.Label(new Rect(32, 84, 420, 26), "已清除 " + game.Kills, small);

        // ---------- 左下：血条 ----------
        float bw = 320f;
        float bh = 22f;
        float bx = 32f;
        float by = H - 66f;

        GUI.DrawTexture(new Rect(bx, by, bw, bh), barBg);

        float hp01 = player.maxHealth > 0 ? player.Health / (float)player.maxHealth : 0f;
        Color hpColor = Color.Lerp(new Color(1f, 0.3f, 0.35f), new Color(0.4f, 0.95f, 1f), hp01);
        GUI.color = hpColor;
        GUI.DrawTexture(new Rect(bx, by, bw * hp01, bh), bar);
        GUI.color = Color.white;

        small.normal.textColor = new Color(0.85f, 0.95f, 1f);
        GUI.Label(new Rect(bx, by - 26f, 400, 24), player.Health + " / " + player.maxHealth, small);

        // ---------- 右下：操作提示 ----------
        small.normal.textColor = new Color(0.55f, 0.92f, 1f, 0.45f);
        GUI.Label(new Rect(W - 380, H - 40, 360, 26), "WASD 移动　鼠标转向　弧光自动挥", small);

        // ---------- 起始房 ----------
        if (game.CurrentState == TFGame.State.Waiting)
        {
            mid.alignment = TextAnchor.MiddleCenter;
            mid.normal.textColor = new Color(0.55f, 0.92f, 1f, 0.9f);
            GUI.Label(new Rect(0, H * 0.5f - 26, W, 36), "按  E  启动清除程序", mid);

            small.alignment = TextAnchor.MiddleCenter;
            small.normal.textColor = new Color(0.55f, 0.92f, 1f, 0.45f);
            GUI.Label(new Rect(0, H * 0.5f + 18, W, 26),
                "WASD 移动　鼠标转向　弧光自动挥", small);

            mid.alignment = TextAnchor.UpperLeft;
            small.alignment = TextAnchor.UpperLeft;
            return;
        }

        // ---------- 三选一 ----------
        if (game.CurrentState == TFGame.State.Upgrade)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.68f);
            GUI.DrawTexture(new Rect(0, 0, W, H), bar);
            GUI.color = Color.white;

            center.normal.textColor = new Color(0.55f, 0.92f, 1f);
            GUI.Label(new Rect(0, H * 0.5f - 300, W, 60), "捡 到 一 块 碎 片", center);

            float cw = 260f, ch = 300f, gap = 26f;
            int n = game.UpgradeChoices.Count;
            float totalW = n * cw + (n - 1) * gap;
            float x0 = (W - totalW) * 0.5f;
            float y0 = H * 0.5f - ch * 0.5f + 10f;

            for (int i = 0; i < n; i++)
            {
                int id = game.UpgradeChoices[i];
                float cx = x0 + i * (cw + gap);

                GUI.color = new Color(0.06f, 0.09f, 0.14f, 0.96f);
                GUI.DrawTexture(new Rect(cx, y0, cw, ch), bar);
                GUI.color = Color.white;

                Color tint = TFGame.UpgradeTint(id);
                GUI.color = tint;
                GUI.DrawTexture(new Rect(cx, y0, cw, 5f), bar);
                GUI.color = Color.white;

                GUI.Label(new Rect(cx + 24, y0 + 22, cw - 48, 30),
                    "[" + (i + 1) + "]", small);

                var nameStyle = new GUIStyle(small) { fontSize = 26, fontStyle = FontStyle.Bold };
                nameStyle.normal.textColor = tint;
                GUI.Label(new Rect(cx + 24, y0 + 58, cw - 48, 40),
                    TFGame.UpgradeName(id), nameStyle);

                var descStyle = new GUIStyle(small) { fontSize = 19 };
                descStyle.normal.textColor = new Color(0.8f, 0.88f, 0.95f);
                GUI.Label(new Rect(cx + 24, y0 + 112, cw - 48, 120),
                    TFGame.UpgradeDesc(id), descStyle);

                GUI.Label(new Rect(cx + 24, y0 + ch - 46, cw - 48, 26),
                    "按 " + (i + 1) + " 选它", small);
            }

            return;
        }

        // ---------- 结算 ----------
        if (game.CurrentState == TFGame.State.Won || game.CurrentState == TFGame.State.Lost)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(0, 0, W, H), bar);
            GUI.color = Color.white;

            bool won = game.CurrentState == TFGame.State.Won;

            center.normal.textColor = won
                ? new Color(0.5f, 1f, 0.85f)
                : new Color(1f, 0.45f, 0.5f);
            GUI.Label(new Rect(0, H * 0.34f, W, 70), won ? "清 除 完 成" : "被 病 毒 吞 没", center);

            mid.normal.textColor = new Color(0.75f, 0.88f, 0.95f);
            mid.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(0, H * 0.34f + 84, W, 34),
                "撑过 " + game.Wave + " 波　清除 " + game.Kills + " 个　用时 " +
                Mathf.RoundToInt(game.Elapsed) + " 秒", mid);

            small.alignment = TextAnchor.MiddleCenter;
            small.normal.textColor = new Color(0.75f, 0.88f, 0.95f, 0.8f);
            GUI.Label(new Rect(0, H * 0.34f + 132, W, 30), "按 R 再来一局", small);

            mid.alignment = TextAnchor.UpperLeft;
            small.alignment = TextAnchor.UpperLeft;

            var kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame)
            {
                game.Restart();
            }
        }
    }
}
