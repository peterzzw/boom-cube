// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 运行时隐藏 house4 外观（网格/粒子），保留灯光与 SceneLightManager4，避免场景变黑。
/// 只摘掉依赖网格的气氛特效脚本，防止空引用。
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

        HideMeshesAndParticles(house4);
        DetachMeshBoundFx(house4);
        done = true;
        Debug.Log("[HideHouse4Visuals] house4 meshes hidden; lights kept.");
    }

    static void HideMeshesAndParticles(Transform house4)
    {
        var renderers = house4.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
                renderers[i].enabled = false;
        }

        // 注意：不要关 Light —— SceneLightManager4 的 lights 里有场景照明，关掉会全黑

        var particles = house4.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < particles.Length; i++)
        {
            if (particles[i] == null) continue;
            var em = particles[i].emission;
            em.enabled = false;
            particles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    static void DetachMeshBoundFx(Transform house4)
    {
        var music = house4.GetComponentInChildren<FourStemMusicController4>(true);
        if (music != null)
        {
            music.metallicPulse = null;
            music.beatLight = null;
        }

        // 保留 SceneLightManager4（负责开灯）；只关网格脉冲类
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
