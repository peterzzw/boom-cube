// SPDX-License-Identifier: MIT
using UnityEngine;

/// <summary>
/// 第 8 关墙外加速：出墙触发播一口厚风，不循环；下次再出墙再播。
/// </summary>
public static class Level8AccelSfx
{
    const int ClipVersion = 4;
    static int builtVersion = -1;
    static AudioSource src;
    static AudioClip clip;
    static GameObject host;

    static void Ensure()
    {
        if (host == null)
        {
            host = new GameObject("Level8AccelSfx");
            Object.DontDestroyOnLoad(host);
            src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.ignoreListenerPause = true;
        }

        if (builtVersion != ClipVersion || clip == null)
        {
            clip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.Level8AccelWhoosh, "level8_accel_thick_wind_v" + ClipVersion);
            builtVersion = ClipVersion;
        }
    }

    public static void Play()
    {
        Ensure();
        if (src == null || clip == null)
            return;
        src.pitch = 1f;
        src.PlayOneShot(clip, 0.74f);
    }
}
