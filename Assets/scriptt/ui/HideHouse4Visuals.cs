// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 按关卡隐藏 / 恢复环境根外观。
/// 雾林 / 雨滴 / 静图关：藏 house4（及 house_ch2）；静图关同时由 SceneSwitcher 激活 house。
/// 第二章纯黑底关：藏 house4 / house_ch2。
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
    }

    public static void SetHidden(bool hide)
    {
        if (instance == null) Bootstrap();
        instance.ApplyRestore();
        if (hide)
            instance.ApplyHide();
    }

    /// <summary>确保 SceneSwitcher 当前激活根下的 Renderer 全开（静图关用 house）。</summary>
    public static void EnsureActiveSceneRenderersEnabled()
    {
        if (SceneSwitcher.Instance == null || SceneSwitcher.Instance.scenes == null)
            return;

        Transform house = FindNamed("house");
        if (house != null)
        {
            if (!house.gameObject.activeSelf)
                house.gameObject.SetActive(true);
            EnableAllRenderers(house);
        }

        var scenes = SceneSwitcher.Instance.scenes;
        for (int i = 0; i < scenes.Length; i++)
        {
            GameObject go = scenes[i];
            if (go == null || !go.activeInHierarchy) continue;
            if (go.name == "house4" || go.name == "house_ch2") continue;
            EnableAllRenderers(go.transform);
        }
    }

    void ApplyHide()
    {
        if (hidden) return;

        disabledRenderers.Clear();
        stoppedParticles.Clear();

        HideRoot(FindNamed("house4"));
        HideRoot(FindNamed("house_ch2"));

        hidden = true;
        Debug.Log("[HideHouse4Visuals] environment meshes hidden (house4/house_ch2)");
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

        if (!hidden)
        {
            Transform house4 = FindNamed("house4");
            if (house4 != null)
                EnableAllRenderers(house4);
        }

        hidden = false;
        Debug.Log("[HideHouse4Visuals] house4 restored (classic level)");
    }

    static void EnableAllRenderers(Transform root)
    {
        if (root == null) return;
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
                renderers[i].enabled = true;
        }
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
        // 优先走 SceneSwitcher 登记的环境根，避免 FindObjectsOfType 全场景扫描
        if (SceneSwitcher.Instance != null && SceneSwitcher.Instance.scenes != null)
        {
            var scenes = SceneSwitcher.Instance.scenes;
            for (int i = 0; i < scenes.Length; i++)
            {
                GameObject go = scenes[i];
                if (go != null && go.name == name)
                    return go.transform;
            }
        }

        GameObject found = GameObject.Find(name);
        if (found != null)
            return found.transform;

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
