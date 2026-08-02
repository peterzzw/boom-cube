// SPDX-License-Identifier: MIT
using UnityEngine;

/// <summary>
/// 长按加速下落音效：仅短促一声（对齐 Move/Land），不再循环风噪。
/// </summary>
public static class FastDropAccelSfx
{
    const int ClipVersion = 3;
    static int builtVersion = -1;
    static AudioSource oneShotSrc;
    static AudioClip whooshClip;
    static GameObject host;
    static bool playing;

    static void Ensure()
    {
        if (host == null)
        {
            host = new GameObject("FastDropAccelSfx");
            Object.DontDestroyOnLoad(host);
            oneShotSrc = host.AddComponent<AudioSource>();
            oneShotSrc.playOnAwake = false;
            oneShotSrc.spatialBlend = 0f;
            oneShotSrc.ignoreListenerPause = true;
        }

        if (builtVersion != ClipVersion || whooshClip == null)
        {
            whooshClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.SoftDropWhoosh, "soft_drop_whoosh_v" + ClipVersion);
            builtVersion = ClipVersion;
        }
    }

    public static void Start()
    {
        Ensure();
        if (playing) return;
        playing = true;
        oneShotSrc.pitch = 0.96f;
        oneShotSrc.PlayOneShot(whooshClip, 0.5f);
    }

    public static void Stop()
    {
        playing = false;
    }
}
