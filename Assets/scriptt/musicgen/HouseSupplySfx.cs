using UnityEngine;

/// <summary>
/// 第六关房子补给：飞入空气扫、落到中心的闪光，以及弹窗放大卡位。
/// </summary>
public static class HouseSupplySfx
{
    const int ClipVersion = 4;
    static int builtVersion = -1;
    static AudioSource src;
    static AudioClip popClip;
    static AudioClip flyClip;
    static AudioClip sparkClip;
    static GameObject host;

    static void Ensure()
    {
        if (host == null)
        {
            host = new GameObject("HouseSupplySfx");
            Object.DontDestroyOnLoad(host);
            src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.loop = false;
            src.ignoreListenerPause = true;
            src.volume = 1f;
            src.priority = 80;
        }

        if (builtVersion != ClipVersion || popClip == null || flyClip == null || sparkClip == null)
        {
            popClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.HouseSupplyPop, "house_supply_pop_v" + ClipVersion);
            flyClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.HouseSupplyFly, "house_supply_fly_v" + ClipVersion);
            sparkClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.HouseSupplySpark, "house_supply_spark_v" + ClipVersion);
            builtVersion = ClipVersion;
        }
    }

    public static void PlayPop()
    {
        Ensure();
        if (src == null || popClip == null) return;
        src.pitch = 1f;
        src.PlayOneShot(popClip, 0.86f);
    }

    public static void PlayFly()
    {
        Ensure();
        if (src == null || flyClip == null) return;
        src.pitch = 1f;
        src.PlayOneShot(flyClip, 0.82f);
    }

    public static void PlaySpark()
    {
        Ensure();
        if (src == null || sparkClip == null) return;
        src.pitch = 1f;
        src.PlayOneShot(sparkClip, 0.92f);
    }
}
