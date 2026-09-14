using UnityEngine;

/// <summary>
/// 回收三角收金币：吸入飞入、接到本局数字、带去总余额、落袋。
/// </summary>
public static class GoldRecycleCollectSfx
{
    const int ClipVersion = 4;
    static int builtVersion = -1;
    static AudioSource flySrc;
    static AudioSource oneShotSrc;
    static AudioSource shineSrc;
    static AudioClip flyClip;
    static AudioClip hudClip;
    static AudioClip carryClip;
    static AudioClip bankClip;
    static AudioClip shineClip;
    static GameObject host;

    static void Ensure()
    {
        if (host == null)
        {
            host = new GameObject("GoldRecycleCollectSfx");
            Object.DontDestroyOnLoad(host);
            flySrc = host.AddComponent<AudioSource>();
            flySrc.playOnAwake = false;
            flySrc.spatialBlend = 0f;
            flySrc.loop = false;
            flySrc.ignoreListenerPause = true;
            flySrc.priority = 78;
            oneShotSrc = host.AddComponent<AudioSource>();
            oneShotSrc.playOnAwake = false;
            oneShotSrc.spatialBlend = 0f;
            oneShotSrc.loop = false;
            oneShotSrc.ignoreListenerPause = true;
            oneShotSrc.priority = 76;
            shineSrc = host.AddComponent<AudioSource>();
            shineSrc.playOnAwake = false;
            shineSrc.spatialBlend = 0f;
            shineSrc.loop = false;
            shineSrc.ignoreListenerPause = true;
            shineSrc.priority = 68;
        }

        if (builtVersion != ClipVersion || flyClip == null || hudClip == null
            || carryClip == null || bankClip == null || shineClip == null)
        {
            flyClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.RecycleCollectFly, "recycle_collect_fly_v" + ClipVersion);
            hudClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.RecycleCollectHud, "recycle_collect_hud_v" + ClipVersion);
            carryClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.RecycleCollectCarry, "recycle_collect_carry_v" + ClipVersion);
            bankClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.RecycleCollectBank, "recycle_collect_bank_v" + ClipVersion);
            shineClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.RecycleCollectShine, "recycle_collect_shine_v" + ClipVersion);
            builtVersion = ClipVersion;
        }
    }

    public static void PlayFly()
    {
        Ensure();
        if (flySrc == null || flyClip == null) return;
        flySrc.Stop();
        flySrc.clip = flyClip;
        flySrc.pitch = 1f;
        flySrc.volume = 0.78f;
        flySrc.Play();
    }

    public static void PlayHud()
    {
        StopFly();
        Ensure();
        if (oneShotSrc == null || hudClip == null) return;
        oneShotSrc.pitch = 1.02f;
        oneShotSrc.PlayOneShot(hudClip, 0.94f);
    }

    public static void PlayCarry()
    {
        Ensure();
        if (oneShotSrc == null || carryClip == null) return;
        oneShotSrc.pitch = 1.04f;
        oneShotSrc.PlayOneShot(carryClip, 0.8f);
    }

    public static void PlayBank()
    {
        Ensure();
        if (oneShotSrc == null || bankClip == null) return;
        oneShotSrc.pitch = 1f;
        oneShotSrc.PlayOneShot(bankClip, 0.96f);
    }

    /// <summary>分数加进总额后：约 3 秒眼前一亮的成就短曲。</summary>
    public static void PlayShine()
    {
        Ensure();
        if (shineSrc == null || shineClip == null) return;
        shineSrc.Stop();
        shineSrc.clip = shineClip;
        shineSrc.pitch = 1f;
        shineSrc.volume = 0.78f;
        shineSrc.Play();
    }

    public static void StopFly()
    {
        if (flySrc != null && flySrc.isPlaying)
            flySrc.Stop();
    }

    public static void Stop()
    {
        StopFly();
    }
}
