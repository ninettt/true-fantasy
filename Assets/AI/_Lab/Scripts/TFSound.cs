// 《真实幻想》的程序化音效。
//
// 不加载任何音频文件：所有声音在运行时用波形算出来。
// 想调音色，改下面 Make* 里的数字就行。

using UnityEngine;

public static class TFSound
{
    public enum Kind { Hit, Kill, Pick, Hurt, Start }

    const int SampleRate = 44100;

    static AudioSource src;
    static AudioClip[] clips;
    static bool ready;

    /// <summary>由 TFGame.Awake 调一次。</summary>
    public static void Init(GameObject host)
    {
        if (ready) return;
        ready = true;

        clips = new AudioClip[5];
        clips[(int)Kind.Hit] = MakeHit();
        clips[(int)Kind.Kill] = MakeKill();
        clips[(int)Kind.Pick] = MakePick();
        clips[(int)Kind.Hurt] = MakeHurt();
        clips[(int)Kind.Start] = MakeStart();

        var go = new GameObject("SFX");
        go.transform.SetParent(host.transform, false);
        src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;   // 2D
        src.volume = 0.55f;
    }

    public static void Play(Kind k, float volume = 1f)
    {
        if (!ready || src == null) return;
        var c = clips[(int)k];
        if (c == null) return;
        // 每次播放微调音高，避免连打时听起来像复读机
        src.pitch = Random.Range(0.94f, 1.06f);
        src.PlayOneShot(c, volume);
    }

    // ------------------------------------------------------------------
    // 下面每个都是"算一条波形"

    static AudioClip Build(string name, float seconds, System.Func<float, float> wave)
    {
        int n = Mathf.Max(16, Mathf.RoundToInt(seconds * SampleRate));
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float v = wave(t);
            data[i] = Mathf.Clamp(v, -1f, 1f);
        }

        var clip = AudioClip.Create(name, n, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static float Noise() { return Random.value * 2f - 1f; }

    // 砍中：短促、尖、衰减极快
    static AudioClip MakeHit()
    {
        float rnd = 1f;
        int tick = 0;
        return Build("sfx_hit", 0.07f, t =>
        {
            // 每 32 个样本换一次噪声，做出"沙"的颗粒感
            if ((tick++ & 31) == 0) rnd = Noise();
            float env = Mathf.Exp(-t * 46f);
            float tone = Mathf.Sin(2f * Mathf.PI * (1800f - t * 9000f) * t) * 0.25f;
            return (rnd * 0.7f + tone) * env;
        });
    }

    // 敌人死：低频往下掉的"砰"
    static AudioClip MakeKill()
    {
        float rnd = 1f;
        int tick = 0;
        return Build("sfx_kill", 0.20f, t =>
        {
            if ((tick++ & 63) == 0) rnd = Noise();
            float env = Mathf.Exp(-t * 13f);
            float f = Mathf.Lerp(190f, 60f, Mathf.Clamp01(t / 0.18f));
            float tone = Mathf.Sin(2f * Mathf.PI * f * t);
            return (tone * 0.75f + rnd * 0.18f) * env;
        });
    }

    // 升级：两个音高一起往上滑
    static AudioClip MakePick()
    {
        return Build("sfx_pick", 0.34f, t =>
        {
            float k = Mathf.Clamp01(t / 0.30f);
            float env = Mathf.Sin(Mathf.PI * k);           // 平滑起落
            env *= Mathf.Exp(-t * 2.2f);
            float a = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(660f, 990f, k) * t);
            float b = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(990f, 1480f, k) * t) * 0.6f;
            return (a + b) * env * 0.45f;
        });
    }

    // 挨打：闷 + 一点电流
    static AudioClip MakeHurt()
    {
        float rnd = 1f;
        int tick = 0;
        return Build("sfx_hurt", 0.17f, t =>
        {
            if ((tick++ & 47) == 0) rnd = Noise();
            float env = Mathf.Exp(-t * 17f);
            float tone = Mathf.Sin(2f * Mathf.PI * 150f * t) * 0.7f;
            return (tone + rnd * 0.35f) * env;
        });
    }

    // 启动：从低到高的"上电"
    static AudioClip MakeStart()
    {
        return Build("sfx_start", 0.28f, t =>
        {
            float k = Mathf.Clamp01(t / 0.24f);
            float env = Mathf.Sin(Mathf.PI * k) * 0.8f;
            float f = Mathf.Lerp(260f, 780f, k * k);
            return Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.5f;
        });
    }
}
