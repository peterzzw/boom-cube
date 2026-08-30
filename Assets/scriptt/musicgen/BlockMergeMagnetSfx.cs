using UnityEngine;

/// <summary>
/// 方块合并音：下落循环电磁铁嗡鸣；落地吸合时每块一声卡嗒。
/// </summary>
public static class BlockMergeMagnetSfx
{
    const int ClipVersion = 4;
    static int builtVersion = -1;
    static AudioSource loopSrc;
    static AudioSource snapSrc;
    static AudioClip loopClip;
    static AudioClip snapClip;
    static GameObject host;
    static bool playing;

    static void Ensure()
    {
        if (host == null)
        {
            host = new GameObject("BlockMergeMagnetSfx");
            Object.DontDestroyOnLoad(host);
            loopSrc = host.AddComponent<AudioSource>();
            loopSrc.playOnAwake = false;
            loopSrc.spatialBlend = 0f;
            loopSrc.loop = true;
            loopSrc.ignoreListenerPause = true;
            snapSrc = host.AddComponent<AudioSource>();
            snapSrc.playOnAwake = false;
            snapSrc.spatialBlend = 0f;
            snapSrc.ignoreListenerPause = true;
        }

        if (builtVersion != ClipVersion || loopClip == null || snapClip == null)
        {
            loopClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.MagnetLoop, "magnet_loop_v" + ClipVersion);
            snapClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.MagnetSnap, "magnet_snap_v" + ClipVersion);
            builtVersion = ClipVersion;
        }
    }

    public static void Start()
    {
        Ensure();
        if (playing && loopSrc != null && loopSrc.isPlaying)
            return;
        playing = true;
        loopSrc.clip = loopClip;
        loopSrc.loop = true;
        loopSrc.pitch = 1f;
        loopSrc.volume = 0.46f;
        loopSrc.Play();
    }

    public static void Stop()
    {
        playing = false;
        if (loopSrc != null && loopSrc.isPlaying)
            loopSrc.Stop();
        if (snapSrc != null)
            snapSrc.Stop();
    }

    public static void PlaySnap()
    {
        Ensure();
        if (snapSrc == null || snapClip == null) return;
        snapSrc.pitch = 1f;
        snapSrc.PlayOneShot(snapClip, 0.48f);
    }
}
