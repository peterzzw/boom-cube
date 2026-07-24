// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 林间迷雾 4 段气氛 BGM：
/// - 首次消除：淡入第 1 档，之后每 4 秒自动升一档（对齐视频节奏），双源交叉淡入淡出；
/// - 再次消除：若未到顶也可立刻升一档；
/// - 第 4 档循环为最高气氛。
/// 默认静音原来的 FourStem 电子 BGM。
/// </summary>
public class MistyForestAmbientBgm : MonoBehaviour
{
    const string TweenId = "MistyForestAmbientXfade";
    const float TargetVolume = 0.55f;
    const float CrossfadeSec = 1.35f;
    const float StageHoldSec = 4f;
    const float ClipDuration = 24f;

    /// <summary>为 true 时原关卡 BGM 音量为 0。</summary>
    public static bool MuteOriginalBgm = true;

    /// <summary>当前气氛档 0=未播，1~4=四段。</summary>
    public static int CurrentStage { get; private set; }

    static MistyForestAmbientBgm instance;

    AudioSource sourceA;
    AudioSource sourceB;
    bool aIsActive = true;
    AudioClip[] stageClips = new AudioClip[5]; // 1..4
    bool generating;
    bool allReady;
    Coroutine autoRiseRoutine;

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

    /// <summary>消行：升气氛；首次还会启动每 4 秒自动升档。</summary>
    public static void OnClearRise()
    {
        if (instance == null) Bootstrap();
        instance?.HandleClear();
    }

    /// <summary>兼容旧调用名。</summary>
    public static void PlayOnFirstClear()
    {
        OnClearRise();
    }

    void HandleClear()
    {
        SilenceOriginalBgm();
        bool first = CurrentStage == 0;
        RiseOneStage();
        if (first)
            StartAutoRiseToPeak();
    }

    void StartAutoRiseToPeak()
    {
        if (autoRiseRoutine != null)
            StopCoroutine(autoRiseRoutine);
        autoRiseRoutine = StartCoroutine(AutoRiseRoutine());
    }

    IEnumerator AutoRiseRoutine()
    {
        // 每段约 4 秒（含交叉过渡），升到第 4 档后停
        while (CurrentStage < 4)
        {
            yield return new WaitForSecondsRealtime(StageHoldSec);
            if (CurrentStage >= 4) break;
            RiseOneStage();
        }
        autoRiseRoutine = null;
        Debug.Log("[MistyForestAmbientBgm] auto-rise reached peak stage 4");
    }

    void RiseOneStage()
    {
        if (CurrentStage >= 4)
            return;

        int next = CurrentStage + 1;
        EnsureStageClip(next);
        CrossfadeToStage(next);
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
        float dur = first ? 2.2f : CrossfadeSec;

        var seq = DOTween.Sequence().SetUpdate(true).SetId(TweenId);
        seq.Join(DOTween.To(() => fadeIn.volume, v => fadeIn.volume = v, TargetVolume, dur)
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
        Debug.Log($"[MistyForestAmbientBgm] → stage {stage}/4 (xfade {dur:0.00}s)");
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
        if (autoRiseRoutine != null)
            StopCoroutine(autoRiseRoutine);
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
