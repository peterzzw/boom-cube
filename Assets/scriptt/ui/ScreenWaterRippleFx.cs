// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 水波纹：按 L 可手动触发；雾林关 / 第一章第 3 关自动落滴（第 5 关不开）。
/// 第 3 关每次水波伴随音阶鼓点（小调五声）。
/// 绘制由 <see cref="ScreenWaterRippleFeature"/> Blit；水滴音 Resources/Sfx/water_drop。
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
    // 第 3 关雨夜：水波稍密一点，好听见音阶走动
    const float RainAutoIntervalMin = 3.2f;
    const float RainAutoIntervalMax = 6.5f;

    /// <summary>基准鼓音高对应 C3；音阶为 A 小调五声（含高低八度）。</summary>
    const float DrumBaseHz = 130.81f;
    static readonly float[] ScaleHz =
    {
        110.00f, 130.81f, 146.83f, 164.81f, 196.00f, // A2 C3 D3 E3 G3
        220.00f, 261.63f, 293.66f, 329.63f, 392.00f, // A3 C4 D4 E4 G4
        440.00f, 523.25f                              // A4 C5
    };

    static ScreenWaterRippleFx instance;

    static readonly Vector4[] ripples = new Vector4[MaxRipples];
    static int rippleWrite;
    static float waterTime;
    static bool effectActive;
    static bool autoEnabled;
    static bool stopped;
    static int scaleStep;
    static int scaleDir = 1;

    AudioSource sfxSource;
    AudioSource drumSource;
    AudioClip dropClip;
    AudioClip drumClip;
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

    /// <summary>雾林关 / 第一章第 3 关开启自动水滴（第 5 关仅共用面板材质，不在此开）。</summary>
    public static void SetAutoEnabled(bool on)
    {
        if (stopped && on) return;
        autoEnabled = on;
        if (!on && instance != null)
            instance.nextAutoDropAt = -1f;
        if (on)
        {
            scaleStep = 0;
            scaleDir = 1;
        }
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
            if (instance.drumSource != null && instance.drumSource.isPlaying)
                instance.drumSource.Stop();
        }
    }

    /// <summary>新开局可再开水滴（由 LevelAtmosphereGate 再 SetAutoEnabled）。</summary>
    public static void ResumeForGameplay()
    {
        stopped = false;
    }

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

        drumSource = gameObject.AddComponent<AudioSource>();
        drumSource.playOnAwake = false;
        drumSource.spatialBlend = 0f;
        drumSource.volume = 0.78f;
        EnsureDrumClip();
    }

    void EnsureDrumClip()
    {
        MitBitSfxRuntime.EnsureLoaded();
        drumClip = MitBitSfxRuntime.WaterScaleDrum;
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
        bool fog = LevelAtmosphereGate.UsesDawnFogAtmosphere;
        // 自动水滴只跟第 3 关雨夜，不跟第 5 关（第 5 关只共用玻璃面板）
        bool rainGlassL3 = ChapterUtil.IsChapter1 && StatusContant.levelIndex == 3;
        if (!fog && !rainGlassL3)
            return;

        if (fog)
        {
            float videoT = ClearFogScatterVideo.CurrentTime;
            bool inWindow = videoT >= 0f && videoT < AutoVideoTimeMax;
            if (!inWindow)
            {
                nextAutoDropAt = -1f;
                return;
            }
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
        bool rain = ChapterUtil.IsChapter1 && StatusContant.levelIndex == 3;
        float min = rain ? RainAutoIntervalMin : AutoIntervalMin;
        float max = rain ? RainAutoIntervalMax : AutoIntervalMax;
        nextAutoDropAt = Time.unscaledTime + Random.Range(min, max);
    }

    public static void TriggerRandomDrop()
    {
        if (instance == null) Bootstrap();
        instance?.TriggerRandom();
    }

    void TriggerRandom()
    {
        if (stopped || !autoEnabled) return;
        float u, v;
        PickFarFromConsole(out u, out v);
        AddRipple(u, v, 0.7f);
        effectActive = true;
        PlayDropSfx();
        PlayScaleDrum();
    }

    /// <summary>在远离操作台的区域取随机 UV（u/v ∈ [0,1]，v 向上）。</summary>
    static void PickFarFromConsole(out float u, out float v)
    {
        for (int i = 0; i < 12; i++)
        {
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

        u = Random.value < 0.5f ? 0.18f : 0.82f;
        v = 0.82f;
    }

    void PlayDropSfx()
    {
        if (sfxSource == null || dropClip == null) return;
        sfxSource.pitch = Random.Range(0.96f, 1.04f);
        sfxSource.PlayOneShot(dropClip, Random.Range(0.55f, 0.75f));
    }

    void PlayScaleDrum()
    {
        if (drumSource == null)
            return;
        if (drumClip == null)
            EnsureDrumClip();
        if (drumClip == null)
            return;

        // 第一章第 3 关：水波必带音阶鼓；其它关若有水波则轻带一层
        bool emphasize = ChapterUtil.IsChapter1 && StatusContant.levelIndex == 3;
        float hz = ScaleHz[Mathf.Clamp(scaleStep, 0, ScaleHz.Length - 1)];
        float pitch = Mathf.Clamp(hz / DrumBaseHz, 0.55f, 2.4f);
        drumSource.pitch = pitch;
        float vol = emphasize ? Random.Range(0.72f, 0.92f) : Random.Range(0.35f, 0.5f);
        drumSource.PlayOneShot(drumClip, vol);

        // 音阶上下来回走，听起来像缓缓爬坡的鼓点
        scaleStep += scaleDir;
        if (scaleStep >= ScaleHz.Length - 1)
        {
            scaleStep = ScaleHz.Length - 1;
            scaleDir = -1;
        }
        else if (scaleStep <= 0)
        {
            scaleStep = 0;
            scaleDir = 1;
        }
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
