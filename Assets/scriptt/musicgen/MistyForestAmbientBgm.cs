// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 林间迷雾 4 段气氛 BGM（与背景视频每 4 秒一段对齐）：
/// 1 死寂灰雾 · 2 幽林初醒 · 3 萤火苏生 · 4 夜林盛放
/// 每消除一次升一档，配乐交叉淡入淡出。
/// </summary>
public class MistyForestAmbientBgm : MonoBehaviour
{
    const string TweenId = "MistyForestAmbientXfade";
    const float TargetVolume = 0.55f;
    // 四档音量也拉开：灰雾最轻，盛放最响
    static readonly float[] StageVolumes = { 0f, 0.38f, 0.48f, 0.58f, 0.68f };
    const float CrossfadeSec = 1.0f;
    const float ClipDuration = 20f;

    /// <summary>为 true 时原关卡 BGM 音量为 0。</summary>
    public static bool MuteOriginalBgm = true;

    /// <summary>当前气氛档 0=未播，1~4=四段配乐。</summary>
    public static int CurrentStage { get; private set; }

    static MistyForestAmbientBgm instance;

    AudioSource sourceA;
    AudioSource sourceB;
    bool aIsActive = true;
    AudioClip[] stageClips = new AudioClip[5]; // 1..4
    bool generating;
    bool allReady;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("MistyForestAmbientBgm");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<MistyForestAmbientBgm>();
    }

    void Start()
    {
        SilenceOriginalBgm();
        EnsureSources();
        if (!allReady && !generating)
            StartCoroutine(GenerateAllAsync());
    }

    static void SilenceOriginalBgm()
    {
        if (!MuteOriginalBgm) return;
        AtmosphereProxy.FadeMasterVolume(0f, 0.05f);
    }

    IEnumerator GenerateAllAsync()
    {
        generating = true;
        for (int s = 1; s <= 4; s++)
        {
            yield return null;
            if (stageClips[s] == null)
                stageClips[s] = MistyForestAmbientGen.Generate(s, ClipDuration, 44100);
        }
        allReady = true;
        generating = false;
        Debug.Log("[MistyForestAmbientBgm] 4 stage clips ready");
    }

    /// <summary>每次消除：气氛 +1，切换到对应配乐。</summary>
    public static void OnClearRise()
    {
        if (instance == null) Bootstrap();
        instance?.RiseOneStage();
    }

    public static void PlayOnFirstClear()
    {
        OnClearRise();
    }

    void RiseOneStage()
    {
        SilenceOriginalBgm();
        if (CurrentStage >= 4)
        {
            Debug.Log("[MistyForestAmbientBgm] already peak stage 4");
            return;
        }

        int next = CurrentStage + 1;
        EnsureStageClip(next);
        CrossfadeToStage(next);
        SyncAtmosphereMusicLevel(next);
    }

    /// <summary>把 FourStem 的 musicLevel 对齐到迷雾档位（音量仍静音，只同步档位状态）。</summary>
    static void SyncAtmosphereMusicLevel(int stage)
    {
        stage = Mathf.Clamp(stage, 0, 4);
        // 直接写 Instance，避免再走 OnClearReact 递归
        if (FourStemMusicController4.Instance != null)
            FourStemMusicController4.Instance.SetMusicLevel(stage);
        else if (FourStemMusicController.Instance != null)
            FourStemMusicController.Instance.SetMusicLevel(stage);
    }

    void EnsureStageClip(int stage)
    {
        stage = Mathf.Clamp(stage, 1, 4);
        if (stageClips[stage] == null)
            stageClips[stage] = MistyForestAmbientGen.Generate(stage, ClipDuration, 44100);
    }

    void CrossfadeToStage(int stage)
    {
        stage = Mathf.Clamp(stage, 1, 4);
        if (stage == CurrentStage) return;

        EnsureSources();
        EnsureStageClip(stage);

        AudioSource fadeOut = aIsActive ? sourceA : sourceB;
        AudioSource fadeIn = aIsActive ? sourceB : sourceA;
        aIsActive = !aIsActive;

        fadeIn.clip = stageClips[stage];
        fadeIn.volume = 0f;
        if (!fadeIn.isPlaying)
            fadeIn.Play();

        DOTween.Kill(TweenId);

        bool first = CurrentStage == 0;
        float dur = first ? 1.8f : CrossfadeSec;
        float vol = StageVolumes[Mathf.Clamp(stage, 1, 4)];

        var seq = DOTween.Sequence().SetUpdate(true).SetId(TweenId);
        seq.Join(DOTween.To(() => fadeIn.volume, v => fadeIn.volume = v, vol, dur)
            .SetEase(Ease.InOutSine));

        if (!first && fadeOut.isPlaying)
        {
            AudioSource outSrc = fadeOut;
            seq.Join(DOTween.To(() => outSrc.volume, v => outSrc.volume = v, 0f, dur)
                .SetEase(Ease.InOutSine)
                .OnComplete(() =>
                {
                    if (outSrc == null) return;
                    outSrc.Stop();
                    outSrc.volume = 0f;
                }));
        }
        else if (first && fadeOut.isPlaying)
        {
            fadeOut.Stop();
            fadeOut.volume = 0f;
        }

        CurrentStage = stage;
        string[] names = { "", "死寂灰雾", "幽林初醒", "萤火苏生", "夜林盛放" };
        Debug.Log($"[MistyForestAmbientBgm] 气氛 {stage}/4 {names[stage]} → 配乐切换");
    }

    void EnsureSources()
    {
        if (sourceA == null)
            sourceA = CreateSource("MistyA");
        if (sourceB == null)
            sourceB = CreateSource("MistyB");
    }

    AudioSource CreateSource(string label)
    {
        var src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = true;
        src.spatialBlend = 0f;
        src.priority = 64;
        src.volume = 0f;
        return src;
    }

    void OnDestroy()
    {
        DOTween.Kill(TweenId);
        for (int i = 0; i < stageClips.Length; i++)
        {
            if (stageClips[i] != null)
                Destroy(stageClips[i]);
            stageClips[i] = null;
        }
        if (instance == this)
            instance = null;
    }
}
