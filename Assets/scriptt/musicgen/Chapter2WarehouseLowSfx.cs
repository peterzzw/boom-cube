// SPDX-License-Identifier: MIT
using UnityEngine;

/// <summary>
/// 仓库不足警示：demo NO.8 轻提示，库存低于 10 时循环，收起即停。
/// </summary>
public static class Chapter2WarehouseLowSfx
{
    const int ClipVersion = 1;
    static int builtVersion = -1;
    static AudioSource src;
    static AudioClip clip;
    static GameObject host;
    static bool playing;

    static void Ensure()
    {
        if (host == null)
        {
            host = new GameObject("Chapter2WarehouseLowSfx");
            Object.DontDestroyOnLoad(host);
            src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.loop = true;
            src.ignoreListenerPause = true;
            src.priority = 78;
        }

        if (builtVersion != ClipVersion || clip == null)
        {
            clip = MitBitSfxGen.GenerateClip(
                MitBitSfxGen.Kind.Chapter2WarehouseLow,
                "chapter2_warehouse_low_soft_v" + ClipVersion);
            builtVersion = ClipVersion;
        }
    }

    public static void Start()
    {
        Ensure();
        if (playing && src != null && src.isPlaying)
            return;
        playing = true;
        src.clip = clip;
        src.loop = true;
        src.pitch = 1f;
        src.volume = 0.68f;
        src.Play();
    }

    public static void Stop()
    {
        playing = false;
        if (src != null && src.isPlaying)
            src.Stop();
    }
}
