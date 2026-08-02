// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 按关卡隐藏 / 恢复环境根外观。雾林关藏 house4；第二章纯黑底时藏 house4 / house_ch2。
/// </summary>
public class HideHouse4Visuals : MonoBehaviour
{
    static HideHouse4Visuals instance;
    static bool hidden;
    static readonly List<Renderer> disabledRenderers = new List<Renderer>(128);
    static readonly List<ParticleSystem> stoppedParticles = new List<ParticleSystem>(32);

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
        // 先恢复再藏，避免从雾林切能量林地时跳过 house_ch2
        instance.ApplyRestore();
        if (hide)
            instance.ApplyHide();
    }

    void ApplyHide()
    {
        if (hidden) return;

        disabledRenderers.Clear();
        stoppedParticles.Clear();

        HideRoot(FindNamed("house4"));
        HideRoot(FindNamed("house_ch2"));

        hidden = true;
        Debug.Log("[HideHouse4Visuals] environment meshes hidden");
    }

    void HideRoot(Transform root)
    {
        if (root == null) return;

        var renderers = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null || !renderers[i].enabled) continue;
            renderers[i].enabled = false;
            disabledRenderers.Add(renderers[i]);
        }

        var particles = root.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < particles.Length; i++)
        {
            if (particles[i] == null) continue;
            var em = particles[i].emission;
            em.enabled = false;
            particles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            stoppedParticles.Add(particles[i]);
        }

        var music = root.GetComponentInChildren<FourStemMusicController4>(true);
        if (music != null)
        {
            music.metallicPulse = null;
            music.beatLight = null;
        }

        DisableAll<BeatLight>(root);
        DisableAll<MetallicPulse>(root);
        DisableAll<DrumMaterialResponder>(root);
        DisableAll<SceneLightTest>(root);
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
