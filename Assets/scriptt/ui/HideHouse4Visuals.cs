// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 运行时隐藏 house4 显示，并解除其上的气氛视觉联动（灯光/脉冲等），避免报错。
/// FourStemMusicController4 保留，供 AtmosphereProxy / BGM 档位使用。
/// </summary>
public class HideHouse4Visuals : MonoBehaviour
{
    static HideHouse4Visuals instance;
    bool done;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("HideHouse4Visuals");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<HideHouse4Visuals>();
        instance.TryApply();
    }

    void Start() => TryApply();

    void LateUpdate()
    {
        if (!done)
            TryApply();
    }

    void TryApply()
    {
        Transform house4 = FindNamed("house4");
        if (house4 == null) return;

        HideVisuals(house4);
        DetachAtmosphereVisuals(house4);
        done = true;
        Debug.Log("[HideHouse4Visuals] house4 hidden; atmosphere visuals detached.");
    }

    static void HideVisuals(Transform house4)
    {
        var renderers = house4.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
                renderers[i].enabled = false;
        }

        var lights = house4.GetComponentsInChildren<Light>(true);
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] != null)
                lights[i].enabled = false;
        }

        var particles = house4.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < particles.Length; i++)
        {
            if (particles[i] == null) continue;
            var em = particles[i].emission;
            em.enabled = false;
            particles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    /// <summary>关掉 house4 上依赖网格/灯的气氛脚本，并清掉音乐控制器里的引用。</summary>
    static void DetachAtmosphereVisuals(Transform house4)
    {
        // 音乐控制器：保留组件，只摘掉视觉引用
        var music = house4.GetComponentInChildren<FourStemMusicController4>(true);
        if (music != null)
        {
            music.metallicPulse = null;
            music.beatLight = null;
        }

        DisableAll<SceneLightManager4>(house4);
        if (SceneLightManager4.Instance != null && !SceneLightManager4.Instance.isActiveAndEnabled)
            SceneLightManager4.Instance = null;

        DisableAll<BeatLight>(house4);
        DisableAll<MetallicPulse>(house4);
        DisableAll<DrumMaterialResponder>(house4);
        DisableAll<SceneLightTest>(house4);
    }

    static void DisableAll<T>(Transform root) where T : Behaviour
    {
        var list = root.GetComponentsInChildren<T>(true);
        for (int i = 0; i < list.Length; i++)
        {
            if (list[i] != null)
                list[i].enabled = false;
        }
    }

    static Transform FindNamed(string name)
    {
        var all = Object.FindObjectsOfType<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t != null && t.name == name)
                return t;
        }
        return null;
    }
}
