// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 水波纹：按 L 可手动触发；雾林关且视频在 0~5s 时每隔 5~10s 自动落一滴。
/// 绘制由 <see cref="ScreenWaterRippleFeature"/> Blit；音效 Resources/Sfx/water_drop。
/// </summary>
public class ScreenWaterRippleFx : MonoBehaviour
{
    public const int MaxRipples = 24;
    const KeyCode TriggerKey = KeyCode.L;
    const float RippleLife = 2.2f;
    const string DropClipResource = "Sfx/water_drop";

    const float AutoVideoTimeMax = 5f;
    const float AutoIntervalMin = 5f;
    const float AutoIntervalMax = 10f;

    static ScreenWaterRippleFx instance;

    static readonly Vector4[] ripples = new Vector4[MaxRipples];
    static int rippleWrite;
    static float waterTime;
    static bool effectActive;
    static bool autoEnabled;

    AudioSource sfxSource;
    AudioClip dropClip;
    float nextAutoDropAt = -1f;

    public static bool IsEffectActive => effectActive;

    static ScreenWaterRippleFx()
    {
        for (int i = 0; i < MaxRipples; i++)
            ripples[i] = new Vector4(0f, 0f, -100f, 0f);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("ScreenWaterRippleFx");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<ScreenWaterRippleFx>();
    }

    /// <summary>仅雾林关开启自动水滴。</summary>
    public static void SetAutoEnabled(bool on)
    {
        if (stopped && on) return;
        autoEnabled = on;
        if (!on && instance != null)
            instance.nextAutoDropAt = -1f;
    }

    /// <summary>通关 / 结束：立刻停水滴、清波纹、关自动。</summary>
    public static void StopAll()
    {
        stopped = true;
        autoEnabled = false;
        effectActive = false;
        for (int i = 0; i < MaxRipples; i++)
            ripples[i] = new Vector4(0f, 0f, -100f, 0f);
        if (instance != null)
        {
            instance.nextAutoDropAt = -1f;
            if (instance.sfxSource != null && instance.sfxSource.isPlaying)
                instance.sfxSource.Stop();
        }
    }

    /// <summary>新开局可再开水滴（由 LevelAtmosphereGate 再 SetAutoEnabled）。</summary>
    public static void ResumeForGameplay()
    {
        stopped = false;
    }

    static bool stopped;

    void Awake()
    {
        effectActive = false;
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;
        sfxSource.volume = 0.7f;
        dropClip = Resources.Load<AudioClip>(DropClipResource);
        if (dropClip == null)
            Debug.LogWarning("[ScreenWaterRippleFx] 找不到音效 Resources/" + DropClipResource + ".mp3");
    }

    void Update()
    {
        if (stopped)
            return;

        if (Input.GetKeyDown(TriggerKey) && autoEnabled)
            TriggerRandom();

        if (autoEnabled)
            TryAutoDrop();

        if (!effectActive)
            return;

        waterTime += Time.deltaTime;

        if (!HasActiveRipple())
            effectActive = false;
    }

    void TryAutoDrop()
    {
        if (!LevelAtmosphereGate.UsesDawnFogAtmosphere)
            return;

        float videoT = ClearFogScatterVideo.CurrentTime;
        bool inWindow = videoT >= 0f && videoT < AutoVideoTimeMax;
        if (!inWindow)
        {
            nextAutoDropAt = -1f;
            return;
        }

        if (nextAutoDropAt < 0f)
            ScheduleNextAutoDrop();

        if (Time.unscaledTime < nextAutoDropAt)
            return;

        TriggerRandom();
        ScheduleNextAutoDrop();
    }

    void ScheduleNextAutoDrop()
    {
        nextAutoDropAt = Time.unscaledTime + Random.Range(AutoIntervalMin, AutoIntervalMax);
    }

    public static void TriggerRandomDrop()
    {
        if (instance == null) Bootstrap();
        instance?.TriggerRandom();
    }

    void TriggerRandom()
    {
        if (stopped || !autoEnabled) return;
        // 避开屏幕中下部操作台，落点偏向上半屏与两侧背景
        float u, v;
        PickFarFromConsole(out u, out v);
        AddRipple(u, v, 0.7f);
        effectActive = true;
        PlayDropSfx();
    }

    /// <summary>在远离操作台的区域取随机 UV（u/v ∈ [0,1]，v 向上）。</summary>
    static void PickFarFromConsole(out float u, out float v)
    {
        // 操作台大致占中下：u 0.28~0.72、v 0~0.52
        for (int i = 0; i < 12; i++)
        {
            // 70% 两侧上半，30% 正上方远处
            if (Random.value < 0.7f)
            {
                u = Random.value < 0.5f
                    ? Random.Range(0.06f, 0.32f)
                    : Random.Range(0.68f, 0.94f);
                v = Random.Range(0.48f, 0.92f);
            }
            else
            {
                u = Random.Range(0.22f, 0.78f);
                v = Random.Range(0.68f, 0.95f);
            }

            bool inConsole = u > 0.28f && u < 0.72f && v < 0.52f;
            if (!inConsole)
                return;
        }

        // 兜底：左上或右上
        u = Random.value < 0.5f ? 0.18f : 0.82f;
        v = 0.82f;
    }

    void PlayDropSfx()
    {
        if (sfxSource == null || dropClip == null) return;
        sfxSource.pitch = Random.Range(0.96f, 1.04f);
        sfxSource.PlayOneShot(dropClip, Random.Range(0.75f, 0.95f));
    }

    static void AddRipple(float u, float v, float strength)
    {
        int i = rippleWrite % MaxRipples;
        ripples[i] = new Vector4(u, v, waterTime, strength);
        rippleWrite++;
    }

    public static void ApplyToMaterial(Material mat)
    {
        if (mat == null) return;
        mat.SetFloat("_WaterTime", waterTime);
        mat.SetVectorArray("_Ripples", ripples);
        mat.SetFloat("_Strength", 0.014f);
    }

    static bool HasActiveRipple()
    {
        for (int i = 0; i < MaxRipples; i++)
        {
            float birth = ripples[i].z;
            if (birth < -50f) continue;
            float age = waterTime - birth;
            if (age >= 0f && age < RippleLife) return true;
        }
        return false;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
        effectActive = false;
    }
}
