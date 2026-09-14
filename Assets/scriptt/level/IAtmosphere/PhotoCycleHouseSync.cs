// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 选关第三章 house：激活四分轨音乐 + 灯光/鼓点场景互动，
/// 并停掉 house4 上那套，避免音轨打到未激活物体上导致「没 BGM」。
/// </summary>
public static class PhotoCycleHouseSync
{
    static Transform cachedHouse;
    static FourStemMusicController4[] cachedController4;

    public static void Activate()
    {
        SilenceController4();

        Transform house = FindHouse();
        if (house == null)
        {
            Debug.LogWarning("[PhotoCycleHouseSync] 找不到 house 节点");
            return;
        }

        if (!house.gameObject.activeSelf)
            house.gameObject.SetActive(true);

        EnableBehaviours<SceneLightManager1>(house);
        EnableBehaviours<DrumMaterialResponder>(house);
        EnableBehaviours<BeatLight>(house);
        EnableBehaviours<MetallicPulse>(house);
        EnableBehaviours<PulseExpandFade>(house);
        EnableBehaviours<ParticleBreath>(house);
        EnableBehaviours<FourStemMusicController>(house);

        var music = house.GetComponentInChildren<FourStemMusicController>(true);
        if (music == null)
        {
            Debug.LogWarning("[PhotoCycleHouseSync] house 上没有 FourStemMusicController");
            return;
        }

        music.enabled = true;
        if (music.drumMaterialResponder != null)
            music.drumMaterialResponder.enabled = true;

        FourStemMusicController.Instance = music;
        AtmosphereProxy.Register(music);

        var light = house.GetComponentInChildren<SceneLightManager1>(true);
        if (light != null)
        {
            light.enabled = true;
            SceneLightManager1.Instance = light;
            light.ApplyWallBrightness01(1f);
        }

        AtmosphereLightCycle.EnsureBrightForHousePhoto();

        Debug.Log("[PhotoCycleHouseSync] house 音乐/灯光互动已接管 AtmosphereProxy");
    }

    public static void LoadTracksIfReady()
    {
        if (!LevelAtmosphereGate.UsesLevel5PhotoAtmosphere) return;
        if (StatusContant.levelConfig == null) return;

        Activate();
        AtmosphereProxy.LoadLevelTracks(StatusContant.levelConfig.music);
        Debug.Log("[PhotoCycleHouseSync] LoadLevelTracks music=" + StatusContant.levelConfig.music);
    }

    /// <summary>3-2-1 结束、真正开打：四分轨才出声。</summary>
    public static void NotifyGameplayStarted()
    {
        if (!LevelAtmosphereGate.UsesLevel5PhotoAtmosphere) return;
        Activate();
        if (FourStemMusicController.Instance != null)
            FourStemMusicController.Instance.ReleaseGameplayHold();
        AtmosphereProxy.RestoreMasterVolume(1f);
    }

    static void SilenceController4()
    {
        if (cachedController4 == null || cachedController4.Length == 0)
            cachedController4 = Object.FindObjectsOfType<FourStemMusicController4>(true);
        var all = cachedController4;
        for (int i = 0; i < all.Length; i++)
        {
            var m = all[i];
            if (m == null || m.tracks == null) continue;
            for (int t = 0; t < m.tracks.Length; t++)
            {
                if (m.tracks[t] == null) continue;
                m.tracks[t].Stop();
                m.tracks[t].volume = 0f;
            }
        }
    }

    static void EnableBehaviours<T>(Transform root) where T : Behaviour
    {
        if (root == null) return;
        var list = root.GetComponentsInChildren<T>(true);
        for (int i = 0; i < list.Length; i++)
        {
            if (list[i] != null)
                list[i].enabled = true;
        }
    }

    static Transform FindHouse()
    {
        if (cachedHouse != null) return cachedHouse;

        if (SceneSwitcher.Instance != null && SceneSwitcher.Instance.scenes != null)
        {
            var scenes = SceneSwitcher.Instance.scenes;
            for (int i = 0; i < scenes.Length; i++)
            {
                GameObject go = scenes[i];
                if (go != null && go.name == "house")
                {
                    cachedHouse = go.transform;
                    return cachedHouse;
                }
            }
        }

        var all = Object.FindObjectsOfType<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].name == "house")
            {
                cachedHouse = all[i];
                return cachedHouse;
            }
        }
        return null;
    }
}
