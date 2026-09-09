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
    static AudioSource fallSrc;
    static AudioClip loopClip;
    static AudioClip snapClip;
    static AudioClip fallClip;
    static AudioClip landClip;
    static GameObject host;
    static bool playing;
    static float lastLandAt = -10f;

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
            fallSrc = host.AddComponent<AudioSource>();
            fallSrc.playOnAwake = false;
            fallSrc.spatialBlend = 0f;
            fallSrc.loop = false;
            fallSrc.ignoreListenerPause = true;
            fallSrc.priority = 80;
        }

        if (builtVersion != ClipVersion || loopClip == null || snapClip == null)
        {
            loopClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.MagnetLoop, "magnet_loop_v" + ClipVersion);
            snapClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.MagnetSnap, "magnet_snap_v" + ClipVersion);
            builtVersion = ClipVersion;
        }

        MitBitSfxRuntime.EnsureLoaded();
        if (fallClip == null)
            fallClip = MitBitSfxRuntime.CollapseFall;
        if (landClip == null)
            landClip = MitBitSfxRuntime.Land;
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

    /// <summary>合并后上方块开始塌落。</summary>
    public static void PlayFall()
    {
        Ensure();
        AudioClip clip = fallClip != null ? fallClip : landClip;
        if (fallSrc == null || clip == null) return;
        fallSrc.Stop();
        fallSrc.pitch = 1f;
        fallSrc.PlayOneShot(clip, 0.92f);
    }

    /// <summary>塌落块落稳闷响，短防抖避免一列多块叠成一片。</summary>
    public static void PlayLand()
    {
        Ensure();
        if (fallSrc == null || landClip == null) return;
        float now = Time.unscaledTime;
        if (now - lastLandAt < 0.05f)
            return;
        lastLandAt = now;
        fallSrc.PlayOneShot(landClip, 0.8f);
    }
}
