// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 启动时预热科技风 SFX；真正播放已接到 MusicMain 方法里。
/// </summary>
public class MitBitSfxInstaller : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        // 不在这里同步 EnsureLoaded：会卡启动帧
        if (Object.FindObjectOfType<MitBitSfxInstaller>() != null) return;
        var go = new GameObject("MitBitSfxInstaller");
        Object.DontDestroyOnLoad(go);
        go.AddComponent<MitBitSfxInstaller>();
    }

    void Start()
    {
        StartCoroutine(WarmAndPatch());
    }

    System.Collections.IEnumerator WarmAndPatch()
    {
        yield return null;
        yield return null;
        MitBitSfxRuntime.EnsureLoaded();
        if (MusicManager.Instance != null && MusicManager.Instance.musicMain != null)
            PatchClips(MusicManager.Instance.musicMain);
        else
        {
            var main = Object.FindObjectOfType<MusicMain>(true);
            if (main != null)
                PatchClips(main);
        }
    }

    public static void TryPatchMusicMain(MusicMain main)
    {
        PatchClips(main);
    }

    static void PatchClips(MusicMain main)
    {
        if (main == null) return;
        if (MitBitSfxRuntime.Transform != null)
            main.changeCubeClip = MitBitSfxRuntime.Transform;
        if (MitBitSfxRuntime.Clear != null)
            main.clipCut = MitBitSfxRuntime.Clear;
        if (MitBitSfxRuntime.ClearGain != null)
            main.clipBoom = MitBitSfxRuntime.ClearGain;
        if (MitBitSfxRuntime.Wall != null)
            main.donot = MitBitSfxRuntime.Wall;
        if (MitBitSfxRuntime.Move != null)
            main.clip = MitBitSfxRuntime.Move;
        if (MitBitSfxRuntime.ClearChord != null)
            main.newCombeClip = MitBitSfxRuntime.ClearChord;
    }
}
