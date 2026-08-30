using UnityEngine;

/// <summary>
/// 范围爆炸蓄力音：下落期间循环，落地立刻停。
/// </summary>
public static class RangeBlastArmedSfx
{
    const int ClipVersion = 1;
    static int builtVersion = -1;
    static AudioSource loopSrc;
    static AudioClip loopClip;
    static GameObject host;
    static bool playing;

    static void Ensure()
    {
        if (host == null)
        {
            host = new GameObject("RangeBlastArmedSfx");
            Object.DontDestroyOnLoad(host);
            loopSrc = host.AddComponent<AudioSource>();
            loopSrc.playOnAwake = false;
            loopSrc.spatialBlend = 0f;
            loopSrc.loop = true;
        }

        if (builtVersion != ClipVersion || loopClip == null)
        {
            loopClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.RangeBlastLoop, "range_blast_loop_v" + ClipVersion);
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
        loopSrc.volume = 0.48f;
        loopSrc.Play();
    }

    public static void Stop()
    {
        playing = false;
        if (loopSrc != null && loopSrc.isPlaying)
            loopSrc.Stop();
    }
}
