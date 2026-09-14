using UnityEngine;

/// <summary>
/// 智能填充：选中闪烁循环、锁定、飞出、落地卡位。
/// </summary>
public static class SmartFillSfx
{
    const int ClipVersion = 1;
    static int builtVersion = -1;
    static AudioSource loopSrc;
    static AudioSource oneShotSrc;
    static AudioClip pulseClip;
    static AudioClip armClip;
    static AudioClip flyClip;
    static AudioClip landClip;
    static GameObject host;
    static bool pulsing;

    static void Ensure()
    {
        if (host == null)
        {
            host = new GameObject("SmartFillSfx");
            Object.DontDestroyOnLoad(host);
            loopSrc = host.AddComponent<AudioSource>();
            loopSrc.playOnAwake = false;
            loopSrc.spatialBlend = 0f;
            loopSrc.loop = true;
            loopSrc.ignoreListenerPause = true;
            oneShotSrc = host.AddComponent<AudioSource>();
            oneShotSrc.playOnAwake = false;
            oneShotSrc.spatialBlend = 0f;
            oneShotSrc.loop = false;
            oneShotSrc.ignoreListenerPause = true;
            oneShotSrc.priority = 82;
        }

        if (builtVersion != ClipVersion || pulseClip == null || armClip == null
            || flyClip == null || landClip == null)
        {
            pulseClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.SmartFillPulse, "smart_fill_pulse_v" + ClipVersion);
            armClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.SmartFillArm, "smart_fill_arm_v" + ClipVersion);
            flyClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.SmartFillFly, "smart_fill_fly_v" + ClipVersion);
            landClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.SmartFillLand, "smart_fill_land_v" + ClipVersion);
            builtVersion = ClipVersion;
        }
    }

    public static void StartPulse()
    {
        Ensure();
        if (pulsing && loopSrc != null && loopSrc.isPlaying)
            return;
        pulsing = true;
        loopSrc.clip = pulseClip;
        loopSrc.loop = true;
        loopSrc.pitch = 1f;
        loopSrc.volume = 0.42f;
        loopSrc.Play();
    }

    public static void StopPulse()
    {
        pulsing = false;
        if (loopSrc != null && loopSrc.isPlaying)
            loopSrc.Stop();
    }

    public static void Stop()
    {
        StopPulse();
    }

    public static void PlayArm()
    {
        Ensure();
        if (oneShotSrc == null || armClip == null) return;
        oneShotSrc.pitch = 1f;
        oneShotSrc.PlayOneShot(armClip, 0.72f);
    }

    public static void PlayLaunch()
    {
        Ensure();
        if (oneShotSrc == null || flyClip == null) return;
        oneShotSrc.pitch = 0.92f;
        oneShotSrc.PlayOneShot(flyClip, 0.78f);
    }

    public static void PlayFly(int index)
    {
        Ensure();
        if (oneShotSrc == null || flyClip == null) return;
        oneShotSrc.pitch = Mathf.Clamp(1f + index * 0.035f, 0.92f, 1.28f);
        oneShotSrc.PlayOneShot(flyClip, 0.34f);
    }

    public static void PlayLand()
    {
        Ensure();
        if (oneShotSrc == null || landClip == null) return;
        oneShotSrc.pitch = 1f;
        oneShotSrc.PlayOneShot(landClip, 0.8f);
    }
}
