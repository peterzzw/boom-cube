// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 按关卡隐藏 / 恢复 house4 外观。仅雾林关隐藏；第 1 关等经典关完整保留。
/// </summary>
public class HideHouse4Visuals : MonoBehaviour
{
    static HideHouse4Visuals instance;
    static bool hidden;
    static readonly List<Renderer> disabledRenderers = new List<Renderer>(64);
    static readonly List<ParticleSystem> stoppedParticles = new List<ParticleSystem>(16);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("HideHouse4Visuals");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<HideHouse4Visuals>();
        // 默认不藏：等进关再 ApplyForCurrentLevel
    }

    public static void SetHidden(bool hide)
    {
        if (instance == null) Bootstrap();
        if (hide)
            instance.ApplyHide();
        else
            instance.ApplyRestore();
    }

    void ApplyHide()
    {
        if (hidden) return;
        Transform house4 = FindNamed("house4");
        if (house4 == null) return;

        disabledRenderers.Clear();
        stoppedParticles.Clear();

        var renderers = house4.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null || !renderers[i].enabled) continue;
            renderers[i].enabled = false;
            disabledRenderers.Add(renderers[i]);
        }

        var particles = house4.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < particles.Length; i++)
        {
            if (particles[i] == null) continue;
            var em = particles[i].emission;
            em.enabled = false;
            particles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            stoppedParticles.Add(particles[i]);
        }

        var music = house4.GetComponentInChildren<FourStemMusicController4>(true);
        if (music != null)
        {
            music.metallicPulse = null;
            music.beatLight = null;
        }

        DisableAll<BeatLight>(house4);
        DisableAll<MetallicPulse>(house4);
        DisableAll<DrumMaterialResponder>(house4);
        DisableAll<SceneLightTest>(house4);

        hidden = true;
        Debug.Log("[HideHouse4Visuals] house4 meshes hidden (dawn-fog level)");
    }

    void ApplyRestore()
    {
        for (int i = 0; i < disabledRenderers.Count; i++)
        {
            if (disabledRenderers[i] != null)
                disabledRenderers[i].enabled = true;
        }
        disabledRenderers.Clear();

        for (int i = 0; i < stoppedParticles.Count; i++)
        {
            var ps = stoppedParticles[i];
            if (ps == null) continue;
            var em = ps.emission;
            em.enabled = true;
        }
        stoppedParticles.Clear();

        // 若从未藏过（冷启动进第 1 关），确保 house4 网格是开的
        if (!hidden)
        {
            Transform house4 = FindNamed("house4");
            if (house4 != null)
            {
                var renderers = house4.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null)
                        renderers[i].enabled = true;
                }
            }
        }

        hidden = false;
        Debug.Log("[HideHouse4Visuals] house4 restored (classic level)");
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
