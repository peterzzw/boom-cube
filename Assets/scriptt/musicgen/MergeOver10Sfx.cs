// SPDX-License-Identifier: MIT
using UnityEngine;

/// <summary>
/// 合并大于 10：飞升+晃动、弹窗关后飞回。空气扫频，不用方块落地砸击。
/// </summary>
public static class MergeOver10Sfx
{
    const int ClipVersion = 1;
    static int builtVersion = -1;
    static AudioSource src;
    static AudioClip flyUpClip;
    static AudioClip flyHomeClip;
    static GameObject host;

    static void Ensure()
    {
        if (host == null)
        {
            host = new GameObject("MergeOver10Sfx");
            Object.DontDestroyOnLoad(host);
            src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.loop = false;
            src.ignoreListenerPause = true;
            src.priority = 74;
        }

        if (builtVersion != ClipVersion || flyUpClip == null || flyHomeClip == null)
        {
            flyUpClip = MitBitSfxGen.GenerateClip(
                MitBitSfxGen.Kind.MergeOver10FlyUp, "merge_over10_flyup_v" + ClipVersion);
            flyHomeClip = MitBitSfxGen.GenerateClip(
                MitBitSfxGen.Kind.MergeOver10FlyHome, "merge_over10_flyhome_v" + ClipVersion);
            builtVersion = ClipVersion;
        }
    }

    public static void PlayFlyUp()
    {
        Ensure();
        if (src == null || flyUpClip == null)
            return;
        src.Stop();
        src.pitch = 1f;
        src.clip = flyUpClip;
        src.volume = 0.88f;
        src.Play();
    }

    public static void PlayFlyHome()
    {
        Ensure();
        if (src == null || flyHomeClip == null)
            return;
        src.Stop();
        src.pitch = 1f;
        src.PlayOneShot(flyHomeClip, 0.86f);
    }

    public static void Stop()
    {
        if (src != null)
            src.Stop();
    }
}
