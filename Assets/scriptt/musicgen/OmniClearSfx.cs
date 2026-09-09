using UnityEngine;

/// <summary>
/// 多方位消除：落地清线时单独一声，不走消行 KillMusic。
/// </summary>
public static class OmniClearSfx
{
    const int ClipVersion = 1;
    static int builtVersion = -1;
    static AudioSource src;
    static AudioClip clip;
    static AudioClip previewClip;
    static GameObject host;

    static void Ensure()
    {
        if (host == null)
        {
            host = new GameObject("OmniClearSfx");
            Object.DontDestroyOnLoad(host);
            src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.ignoreListenerPause = true;
        }

        if (builtVersion != ClipVersion || clip == null || previewClip == null)
        {
            clip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.OmniClear, "omni_clear_v" + ClipVersion);
            previewClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.OmniClearPreview, "omni_clear_preview_v" + ClipVersion);
            builtVersion = ClipVersion;
        }
    }

    public static void Play()
    {
        Ensure();
        if (src == null || clip == null) return;
        src.pitch = Random.Range(0.97f, 1.04f);
        src.PlayOneShot(clip, 0.78f);
    }

    public static void PlayPreview()
    {
        Ensure();
        if (src == null || previewClip == null) return;
        src.pitch = Random.Range(0.98f, 1.05f);
        src.PlayOneShot(previewClip, 0.72f);
    }
}
