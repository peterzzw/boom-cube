// SPDX-License-Identifier: MIT
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// 通关毛玻璃闪 / 方块层爆专用音效。
/// 独立 DontDestroyOnLoad；爆炸音优先用 freesound 资源，失败再回退生成音。
/// </summary>
public static class VictoryCyberSfx
{
    const int ClipVersion = 5;
    const string BurstResourcePath = "Sfx/cube_burst_layer";
    const string BurstUrl = "https://cdn.freesound.org/previews/15/15756_5480-lq.mp3";

    static int builtVersion = -1;
    static AudioClip frostClip;
    static AudioClip burstClip;
    static AudioSource src;
    static AudioSource burstSrcA;
    static AudioSource burstSrcB;
    static bool burstFlip;
    static GameObject host;
    static bool burstLoadStarted;
    static bool burstLoadDone;

    static void EnsureHost()
    {
        if (src != null) return;
        host = new GameObject("VictoryCyberSfx");
        Object.DontDestroyOnLoad(host);
        src = host.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.loop = false;
        src.ignoreListenerPause = true;
        src.volume = 1f;
        src.priority = 80;
        burstSrcA = host.AddComponent<AudioSource>();
        burstSrcB = host.AddComponent<AudioSource>();
        ConfigureBurstVoice(burstSrcA);
        ConfigureBurstVoice(burstSrcB);
        var runner = host.AddComponent<VictoryCyberSfxRunner>();
        runner.hideFlags = HideFlags.HideInInspector;
    }

    static void EnsureFrost()
    {
        if (builtVersion == ClipVersion && frostClip != null)
            return;
        frostClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.FrostFlash, "VictoryCyber_Frost_v" + ClipVersion);
        builtVersion = ClipVersion;
    }

    static void EnsureBurstClip()
    {
        EnsureHost();
        if (burstClip != null || burstLoadDone)
            return;

        // 1) Resources
        burstClip = Resources.Load<AudioClip>(BurstResourcePath);
        if (burstClip != null)
        {
            burstLoadDone = true;
            Debug.Log("[VictoryCyberSfx] layer burst from Resources");
            return;
        }

        // 2) 在线预览（用户指定 URL）
        if (!burstLoadStarted)
        {
            burstLoadStarted = true;
            host.GetComponent<VictoryCyberSfxRunner>().StartCoroutine(LoadBurstFromUrl());
        }

        // 3) 加载完成前临时用生成脆裂音
        if (burstClip == null)
            burstClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.CubeBurst, "VictoryCyber_Burst_fallback");
    }

    static IEnumerator LoadBurstFromUrl()
    {
        using (var req = UnityWebRequestMultimedia.GetAudioClip(BurstUrl, AudioType.MPEG))
        {
            yield return req.SendWebRequest();
#if UNITY_2020_2_OR_NEWER
            bool ok = req.result == UnityWebRequest.Result.Success;
#else
            bool ok = !req.isNetworkError && !req.isHttpError;
#endif
            if (ok)
            {
                AudioClip clip = DownloadHandlerAudioClip.GetContent(req);
                if (clip != null)
                {
                    clip.name = "cube_burst_layer_fs";
                    burstClip = clip;
                    burstLoadDone = true;
                    Debug.Log("[VictoryCyberSfx] layer burst from freesound URL");
                    yield break;
                }
            }
            Debug.LogWarning("[VictoryCyberSfx] freesound 下载失败: " + req.error);
        }
        burstLoadDone = true;
    }

    static void ConfigureBurstVoice(AudioSource s)
    {
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.loop = false;
        s.ignoreListenerPause = true;
        s.priority = 96;
    }

    static void Play(AudioClip clip, float volume, float pitch)
    {
        if (clip == null) return;
        EnsureHost();
        src.ignoreListenerPause = true;
        src.mute = false;
        src.spatialBlend = 0f;
        src.pitch = Mathf.Clamp(pitch, 0.5f, 2.5f);
        src.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    public static void FrostAppear()
    {
        EnsureFrost();
        EnsureBurstClip(); // 提前拉爆炸音
        Play(frostClip, 0.9f, 0.92f);
        Play(frostClip, 0.4f, 1.1f);
    }

    public static void FrostFlashTick(int tickIndex)
    {
        EnsureFrost();
        float pitch = 0.97f + 0.025f * Mathf.Max(0, tickIndex);
        Play(frostClip, 0.68f, pitch);
    }

    /// <summary>兼容旧接口。</summary>
    public static void CubeBurst(int index)
    {
        CubeBurstLayer(index);
    }

    /// <summary>一层爆炸一声；最多两路重叠，避免长爆炸音叠满声道。</summary>
    public static void CubeBurstLayer(int layerIndex)
    {
        EnsureBurstClip();
        if (burstClip == null) return;
        EnsureHost();
        AudioSource voice = burstFlip ? burstSrcB : burstSrcA;
        burstFlip = !burstFlip;
        if (voice == null) return;
        voice.Stop();
        voice.clip = burstClip;
        voice.pitch = 1f + 0.015f * (layerIndex % 4);
        voice.volume = 0.85f;
        voice.Play();
    }

    class VictoryCyberSfxRunner : MonoBehaviour { }
}
