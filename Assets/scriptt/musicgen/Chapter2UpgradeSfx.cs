// SPDX-License-Identifier: MIT
using UnityEngine;

/// <summary>
/// 第二章小节升级确认：demo NO.3 爬升琶音，点「升级」播一次。
/// </summary>
public static class Chapter2UpgradeSfx
{
    const int ClipVersion = 1;
    static int builtVersion = -1;
    static AudioSource src;
    static AudioClip clip;
    static GameObject host;

    static void Ensure()
    {
        if (host == null)
        {
            host = new GameObject("Chapter2UpgradeSfx");
            Object.DontDestroyOnLoad(host);
            src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.loop = false;
            src.ignoreListenerPause = true;
            src.priority = 76;
        }

        if (builtVersion != ClipVersion || clip == null)
        {
            clip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.Chapter2Upgrade, "chapter2_upgrade_arp_v" + ClipVersion);
            builtVersion = ClipVersion;
        }
    }

    public static void Play()
    {
        Ensure();
        if (src == null || clip == null)
            return;
        src.pitch = 1f;
        src.PlayOneShot(clip, 0.86f);
    }
}
