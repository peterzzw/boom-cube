// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 原创全屏雨滴玻璃：仅第一章第 3 关开启（见 LevelAtmosphereGate.UsesRainGlassAtmosphere）。
/// 绘制由 <see cref="ScreenRainGlassFeature"/>；shader 为 BoomCube/ScreenRainGlass（非 Heartfelt 移植）。
/// </summary>
public class ScreenRainGlassFx : MonoBehaviour
{
    static ScreenRainGlassFx instance;
    static bool active;
    static bool stopped;
    static float rainTime;
    static float amount = 0.72f;
    static float refract = 0.028f;
    static float speed = 0.35f;

    public static bool IsActive => active && !stopped;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("ScreenRainGlassFx");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<ScreenRainGlassFx>();
    }

    /// <summary>仅第一章第 3 关开启；第 1 / 2 关勿开。</summary>
    public static void SetEnabled(bool on)
    {
        if (stopped && on) return;
        Bootstrap();
        active = on;
        if (!on)
            return;
        // 略随机化，避免每次进关同一相位
        rainTime = Random.Range(0f, 40f);
    }

    public static void StopAll()
    {
        stopped = true;
        active = false;
    }

    public static void ResumeForGameplay()
    {
        stopped = false;
    }

    public static void ApplyToMaterial(Material mat)
    {
        if (mat == null) return;
        mat.SetFloat("_RainTime", rainTime);
        mat.SetFloat("_Amount", amount);
        mat.SetFloat("_Refract", refract);
        mat.SetFloat("_Speed", speed);
    }

    void Update()
    {
        if (!IsActive) return;
        rainTime += Time.unscaledDeltaTime;
    }
}
