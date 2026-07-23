// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 运行时把 8-bit SFX 注入 MusicMain（不改场景 YAML）。
/// 优先从 Resources/Sfx/8bit 加载；缺失则现场生成。
/// </summary>
public class MitBitSfxInstaller : MonoBehaviour
{
    static bool installed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Object.FindObjectOfType<MitBitSfxInstaller>() != null) return;
        var go = new GameObject("MitBitSfxInstaller");
        Object.DontDestroyOnLoad(go);
        go.AddComponent<MitBitSfxInstaller>();
    }

    void Start()
    {
        TryInstall();
    }

    void LateUpdate()
    {
        if (!installed)
            TryInstall();
    }

    void TryInstall()
    {
        if (installed) return;
        if (MusicManager.Instance == null || MusicManager.Instance.musicMain == null)
            return;

        MusicMain main = MusicManager.Instance.musicMain;
        AudioClip land = LoadOrGenerate(MitBitSfxGen.Kind.Land, "land");
        AudioClip transform = LoadOrGenerate(MitBitSfxGen.Kind.Transform, "transform");
        AudioClip move = LoadOrGenerate(MitBitSfxGen.Kind.Move, "move");
        AudioClip clear = LoadOrGenerate(MitBitSfxGen.Kind.Clear, "clear");

        // 变换
        main.changeCubeClip = transform;
        // 消除主击（KillMusic 用 clipCut；落地炸用 clipBoom）
        main.clipCut = clear;
        main.clipBoom = clear;

        EnsureSources(main);
        // 落地 PlayDownMusic1 → audioSources[2]
        if (main.audioSources != null && main.audioSources.Length > 2 && main.audioSources[2] != null)
        {
            main.audioSources[2].clip = land;
            main.audioSources[2].playOnAwake = false;
        }
        // 移动 PlayMoveMusic → audioSources[3]
        if (main.audioSources != null && main.audioSources.Length > 3 && main.audioSources[3] != null)
        {
            main.audioSources[3].clip = move;
            main.audioSources[3].playOnAwake = false;
        }
        // 破碎备用 audioSources[9]
        if (main.audioSources != null && main.audioSources.Length > 9 && main.audioSources[9] != null)
        {
            main.audioSources[9].clip = clear;
            main.audioSources[9].playOnAwake = false;
        }

        installed = true;
        Debug.Log("[MitBitSfx] 8-bit pulse SFX installed (land/transform/move/clear).");
    }

    static void EnsureSources(MusicMain main)
    {
        if (main.audioSources == null || main.audioSources.Length == 0)
            main.audioSources = main.GetComponentsInChildren<AudioSource>(true);
    }

    static AudioClip LoadOrGenerate(MitBitSfxGen.Kind kind, string fileName)
    {
        AudioClip clip = Resources.Load<AudioClip>("Sfx/8bit/" + fileName);
        if (clip != null) return clip;
        return MitBitSfxGen.GenerateClip(kind, "Mit8bit_" + fileName);
    }
}
