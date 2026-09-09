using UnityEngine;

/// <summary>
/// 局内技能补给：买到技能的升级喜悦，以及槽满拒绝。
/// </summary>
public static class SkillSupplySfx
{
    const int ClipVersion = 1;
    static int builtVersion = -1;
    static AudioSource src;
    static AudioClip upgradeClip;
    static AudioClip deniedClip;
    static GameObject host;

    static void Ensure()
    {
        if (host == null)
        {
            host = new GameObject("SkillSupplySfx");
            Object.DontDestroyOnLoad(host);
            src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.loop = false;
            src.ignoreListenerPause = true;
            src.volume = 1f;
            src.priority = 78;
        }

        if (builtVersion != ClipVersion || upgradeClip == null || deniedClip == null)
        {
            upgradeClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.SkillUpgrade, "skill_upgrade_v" + ClipVersion);
            deniedClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.SkillDenied, "skill_denied_v" + ClipVersion);
            builtVersion = ClipVersion;
        }
    }

    public static void PlayUpgrade()
    {
        Ensure();
        if (src == null || upgradeClip == null) return;
        src.pitch = 1f;
        src.PlayOneShot(upgradeClip, 0.9f);
    }

    public static void PlayDenied()
    {
        Ensure();
        if (src == null || deniedClip == null) return;
        src.pitch = 1f;
        src.PlayOneShot(deniedClip, 0.86f);
    }
}
