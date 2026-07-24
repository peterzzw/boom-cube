// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 四档气氛 BGM：从 Resources 加载真实音频，消除一次升一档并交叉淡入淡出。
/// 路径：Resources/music/MistyForest/stage1 ~ stage4（mp3/wav，不要写扩展名）
/// 1 死寂灰雾 · 2 幽林初醒 · 3 萤火苏生 · 4 夜林盛放
/// 未放文件则该档静音（不再用程序生成的「不对味」音乐）。
/// </summary>
public class MistyForestAmbientBgm : MonoBehaviour
{
    const string TweenId = "MistyForestAmbientXfade";
    const string ResourceDir = "music/MistyForest/";
    static readonly float[] StageVolumes = { 0f, 0.55f, 0.6f, 0.65f, 0.7f };
    const float CrossfadeSec = 1.2f;

    static readonly string[] StageNames = { "", "死寂灰雾", "幽林初醒", "萤火苏生", "夜林盛放" };
    static readonly string[] ResourceNames = { "", "stage1", "stage2", "stage3", "stage4" };

    public static bool MuteOriginalBgm = true;
    public static int CurrentStage { get; private set; }

    static MistyForestAmbientBgm instance;

    AudioSource sourceA;
    AudioSource sourceB;
    bool aIsActive = true;
    AudioClip[] stageClips = new AudioClip[5];
    bool loading;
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
        if (!allReady && !loading)
            StartCoroutine(LoadAllAsync());
    }

    static void SilenceOriginalBgm()
    {
        if (!MuteOriginalBgm) return;
        AtmosphereProxy.FadeMasterVolume(0f, 0.05f);
    }

    IEnumerator LoadAllAsync()
    {
        loading = true;
        int found = 0;
        for (int s = 1; s <= 4; s++)
        {
            yield return null;
            stageClips[s] = Resources.Load<AudioClip>(ResourceDir + ResourceNames[s]);
            if (stageClips[s] != null)
            {
                found++;
                Debug.Log($"[MistyForestAmbientBgm] 已加载 {ResourceNames[s]} ({StageNames[s]})");
            }
            else
            {
                Debug.LogWarning(
                    $"[MistyForestAmbientBgm] 缺少配乐：Assets/Resources/{ResourceDir}{ResourceNames[s]}.mp3（或 .wav）\n" +
                    $"请放入「{StageNames[s]}」用的曲子");
            }
        }
        allReady = true;
        loading = false;
        Debug.Log($"[MistyForestAmbientBgm] 配乐就绪 {found}/4（缺的档位会静音，不再播程序生成音）");
    }

    public static void OnClearRise()
    {
        if (instance == null) Bootstrap();
        instance?.RiseOneStage();
    }

    public static void PlayOnFirstClear() => OnClearRise();

    void RiseOneStage()
    {
        SilenceOriginalBgm();
        if (CurrentStage >= 4)
        {
            Debug.Log("[MistyForestAmbientBgm] 已在最高档");
            return;
        }

        int next = CurrentStage + 1;
        CrossfadeToStage(next);
        SyncAtmosphereMusicLevel(next);
    }

    static void SyncAtmosphereMusicLevel(int stage)
    {
        stage = Mathf.Clamp(stage, 0, 4);
        if (FourStemMusicController4.Instance != null)
            FourStemMusicController4.Instance.SetMusicLevel(stage);
        else if (FourStemMusicController.Instance != null)
            FourStemMusicController.Instance.SetMusicLevel(stage);
    }

    void CrossfadeToStage(int stage)
    {
        stage = Mathf.Clamp(stage, 1, 4);
        if (stage == CurrentStage) return;

        EnsureSources();

        // 晚加载兜底
        if (stageClips[stage] == null)
            stageClips[stage] = Resources.Load<AudioClip>(ResourceDir + ResourceNames[stage]);

        AudioClip clip = stageClips[stage];
        if (clip == null)
        {
            CurrentStage = stage;
            Debug.LogWarning($"[MistyForestAmbientBgm] 气氛 {stage} {StageNames[stage]} 无音频文件，保持静音");
            return;
        }

        AudioSource fadeOut = aIsActive ? sourceA : sourceB;
        AudioSource fadeIn = aIsActive ? sourceB : sourceA;
        aIsActive = !aIsActive;

        fadeIn.clip = clip;
        fadeIn.volume = 0f;
        fadeIn.loop = true;
        if (!fadeIn.isPlaying)
            fadeIn.Play();

        DOTween.Kill(TweenId);

        bool first = CurrentStage == 0;
        float dur = first ? 1.8f : CrossfadeSec;
        float vol = StageVolumes[stage];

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
        Debug.Log($"[MistyForestAmbientBgm] 气氛 {stage}/4 {StageNames[stage]} ← {clip.name}");
    }

    void EnsureSources()
    {
        if (sourceA == null) sourceA = CreateSource();
        if (sourceB == null) sourceB = CreateSource();
    }

    AudioSource CreateSource()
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
        // Resources 加载的 clip 不要 Destroy
        if (instance == this)
            instance = null;
    }
}
