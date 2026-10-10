// SPDX-License-Identifier: MIT
using UnityEngine;

/// <summary>
/// 第二章征途失败：defeat-sfx demo NO.5 心跳停住，约 5 秒。
/// 弹窗缩放跟这四拍走。
/// </summary>
public static class Chapter2DefeatSfx
{
    public static readonly float[] BeatTimes = { 0f, 0.78f, 1.72f, 2.90f };
    public static readonly float[] BeatPeaks = { 1.22f, 1.14f, 1.08f, 1.04f };
    public const float DingTime = 3.55f;
    public const float Duration = 5f;

    const int ClipVersion = 1;
    static int builtVersion = -1;
    static AudioSource src;
    static AudioClip clip;
    static GameObject host;

    static void Ensure()
    {
        if (host == null)
        {
            host = new GameObject("Chapter2DefeatSfx");
            Object.DontDestroyOnLoad(host);
            src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.loop = false;
            src.ignoreListenerPause = true;
            src.priority = 62;
        }

        if (builtVersion != ClipVersion || clip == null)
        {
            clip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.Chapter2Defeat, "chapter2_defeat_heart_v" + ClipVersion);
            builtVersion = ClipVersion;
        }
    }

    public static void Play()
    {
        Ensure();
        if (src == null || clip == null)
            return;
        src.Stop();
        src.clip = clip;
        src.pitch = 1f;
        src.volume = 0.88f;
        src.Play();
    }

    public static void Stop()
    {
        if (src == null)
            return;
        src.Stop();
        src.clip = null;
    }
}
