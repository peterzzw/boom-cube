// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 无限模式独立环境：运行时深拷贝 SceneSwitcher.scenes[0]/[1]（含灯光），
/// 只在这两份拷贝之间切换，绝不改写章节用的 house4 / house。
/// </summary>
public class EndlessSceneBootstrap : MonoBehaviour
{
    public const string Skin0Name = "endless_skin0";
    public const string Skin1Name = "endless_skin1";

    public static int Skin0Index { get; private set; } = -1;
    public static int Skin1Index { get; private set; } = -1;
    public static bool Ready => Skin0Index >= 0 && Skin1Index >= 0;

    static EndlessSceneBootstrap instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("EndlessSceneBootstrap");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<EndlessSceneBootstrap>();
    }

    void Start()
    {
        StartCoroutine(EnsureNextFrame());
    }

    IEnumerator EnsureNextFrame()
    {
        yield return null;
        EnsureClones();
    }

    public static void EnsureClones()
    {
        if (Ready) return;
        if (SceneSwitcher.Instance == null || SceneSwitcher.Instance.scenes == null)
            return;
        if (SceneSwitcher.Instance.scenes.Length < 1)
            return;

        GameObject src0 = SceneSwitcher.Instance.scenes[0];
        GameObject src1 = SceneSwitcher.Instance.scenes.Length > 1
            ? SceneSwitcher.Instance.scenes[1]
            : src0;
        if (src0 == null)
        {
            Debug.LogWarning("[EndlessSceneBootstrap] scenes[0] 为空");
            return;
        }
        if (src1 == null)
            src1 = src0;

        Transform parent = src0.transform.parent;
        Skin0Index = RegisterClone(src0, parent, Skin0Name);
        Skin1Index = RegisterClone(src1, parent, Skin1Name);
        Debug.Log($"[EndlessSceneBootstrap] ready skin0={Skin0Index} skin1={Skin1Index}");
    }

    static int RegisterClone(GameObject template, Transform parent, string name)
    {
        if (SceneSwitcher.Instance == null || template == null)
            return -1;

        Transform existing = parent != null ? parent.Find(name) : null;
        GameObject clone;
        if (existing != null)
        {
            clone = existing.gameObject;
        }
        else
        {
            bool wasActive = template.activeSelf;
            template.SetActive(false);
            clone = Object.Instantiate(template, parent);
            clone.name = name;
            clone.transform.localPosition = template.transform.localPosition;
            clone.transform.localRotation = template.transform.localRotation;
            clone.transform.localScale = template.transform.localScale;
            template.SetActive(wasActive);
        }

        clone.SetActive(false);
        return SceneSwitcher.Instance.RegisterAdditionalScene(clone);
    }
}

/// <summary>
/// 无限模式状态与皮肤切换。环境只用 EndlessSceneBootstrap 的拷贝。
/// skin0 = 雾林（第一章第 2 关那套）；skin1 = 第二章 house 壳 + 气氛第 4 档。
/// </summary>
public static class EndlessMode
{
    /// <summary>玩法代理关：第一章第 2 关（无引导，自由下落那套）。</summary>
    public const int ProxyLevelId = 2;
    public const int Chapter2AtmosphereTier = 4;

    public static bool Active { get; private set; }
    /// <summary>0 = 雾林；1 = 第二章场景。</summary>
    public static int SkinIndex { get; private set; }
    public static bool IsFogSkin => Active && SkinIndex == 0;
    public static bool IsChapter2Skin => Active && SkinIndex == 1;

    static bool pendingSkinSwap;
    static Tween pendingSwapTween;
    static Tween tierForceTween;

    public static void Begin()
    {
        CancelPendingSwap();
        EndlessSceneBootstrap.EnsureClones();
        Active = true;
        // 开局雾林（不是引导黑底）
        SkinIndex = 0;
        Debug.Log("[EndlessMode] Begin skin=0 (fog forest)");
    }

    public static void End()
    {
        CancelPendingSwap();
        if (!Active) return;
        Active = false;
        SkinIndex = 0;
        MistyForestAmbientBgm.MuteOriginalBgm = false;
        MistyForestAmbientBgm.NotifyGameplayEnded();
        ClearFogScatterVideo.SetPackageActive(false);
        CyberGameplayRestyle.ForceClassicLook();
        DeactivateEndlessRoots();
        Debug.Log("[EndlessMode] End");
    }

    /// <summary>单次消除 ≥2 排时切换：雾林 ↔ 第二章场景。</summary>
    public static void OnLineClear(int lineCount, int distinctRows = 0)
    {
        if (!Active) return;
        int rows = Mathf.Max(lineCount, distinctRows);
        if (rows < 2) return;
        if (pendingSkinSwap) return;

        pendingSkinSwap = true;
        SkinIndex = 1 - SkinIndex;
        Debug.Log($"[EndlessMode] clear rows={rows} → skin={SkinIndex} ({(SkinIndex == 0 ? "fog" : "ch2")})");
        pendingSwapTween = DOVirtual.DelayedCall(0.35f, () =>
        {
            pendingSkinSwap = false;
            pendingSwapTween = null;
            if (!Active) return;
            ApplyCurrentSkin(reloadMusic: true);
        }).SetUpdate(true);
    }

    public static void ApplyCurrentSkin(bool reloadMusic = true)
    {
        if (!Active) return;
        EndlessSceneBootstrap.EnsureClones();
        if (!EndlessSceneBootstrap.Ready)
        {
            Debug.LogWarning("[EndlessMode] 独立场景尚未就绪");
            return;
        }

        if (SkinIndex != 0 && SkinIndex != 1)
            SkinIndex = 0;

        DeactivateChapterRoots();

        if (SkinIndex == 0)
            ApplyFogForestSkin(reloadMusic);
        else
            ApplyChapter2WorldSkin(reloadMusic);
    }

    /// <summary>雾林：与第一章第 2 关同款（藏环境网格 + 雾林视频 + 赛博覆写）。</summary>
    static void ApplyFogForestSkin(bool reloadMusic)
    {
        int idx = EndlessSceneBootstrap.Skin0Index;
        if (SceneSwitcher.Instance != null)
            SceneSwitcher.Instance.SwitchScene(idx);
        // 雾林靠背景视频，实体壳藏掉（同 HideHouse4Visuals 思路）
        SetRootRenderersEnabled(idx, false);

        Level1BlackBackdrop.Clear();
        Level5PhotoBackdrop.Clear();
        QuadRainGlassBackdrop.Clear();
        EnergyGroveAtmosphere.SetActive(false);
        AtmosphereLightCycle.CycleEnabled = false;

        CyberGameplayRestyle.SetEnabled(true);
        ClearFogScatterVideo.SetPackageActive(true);
        ScreenRainGlassFx.SetEnabled(false);
        ScreenWaterRippleFx.SetAutoEnabled(true);
        MistyForestAmbientBgm.MuteOriginalBgm = true;

        RegisterMusicOnActiveSkin();
        if (reloadMusic && StatusContant.levelConfig != null)
        {
            AtmosphereProxy.LoadLevelTracks(StatusContant.levelConfig.music);
            AtmosphereProxy.RestoreMasterVolume(0.35f);
        }
        MistyForestAmbientBgm.NotifyGameplayStarted();
    }

    /// <summary>第二章 house 壳：开网格，气氛强制第 4 档。</summary>
    static void ApplyChapter2WorldSkin(bool reloadMusic)
    {
        MistyForestAmbientBgm.MuteOriginalBgm = false;
        MistyForestAmbientBgm.NotifyGameplayEnded();

        int idx = EndlessSceneBootstrap.Skin1Index;
        if (SceneSwitcher.Instance != null)
            SceneSwitcher.Instance.SwitchScene(idx);
        SetRootRenderersEnabled(idx, true);

        CyberGameplayRestyle.ForceClassicLook();
        Level1BlackBackdrop.Clear();
        ClearFogScatterVideo.SetPackageActive(false);
        Level5PhotoBackdrop.Clear();
        QuadRainGlassBackdrop.Clear();
        EnergyGroveAtmosphere.SetActive(false);
        AtmosphereLightCycle.CycleEnabled = false;
        ScreenRainGlassFx.SetEnabled(false);
        ScreenWaterRippleFx.SetAutoEnabled(false);

        // 启用 house 拷贝上的灯光/鼓点互动
        EnableChapter2Behaviours(idx);
        RegisterMusicOnActiveSkin();

        if (reloadMusic && StatusContant.levelConfig != null)
        {
            AtmosphereProxy.LoadLevelTracks(StatusContant.levelConfig.music);
            AtmosphereProxy.RestoreMasterVolume(0.35f);
        }

        // LoadLevelTracks 异步结束后会把档位打回 0，延后再强制第 4 档
        ForceAtmosphereTier4();
        if (tierForceTween != null && tierForceTween.IsActive())
            tierForceTween.Kill();
        tierForceTween = DOVirtual.DelayedCall(0.85f, () =>
        {
            if (Active && IsChapter2Skin)
                ForceAtmosphereTier4();
        }).SetUpdate(true);
    }

    static void ForceAtmosphereTier4()
    {
        try
        {
            AtmosphereProxy.SetMusicLevel(Chapter2AtmosphereTier);
        }
        catch { /* ignore */ }
    }

    static void EnableChapter2Behaviours(int sceneIndex)
    {
        GameObject root = GetSceneRoot(sceneIndex);
        if (root == null) return;
        EnableBehaviours<SceneLightManager1>(root.transform);
        EnableBehaviours<DrumMaterialResponder>(root.transform);
        EnableBehaviours<BeatLight>(root.transform);
        EnableBehaviours<MetallicPulse>(root.transform);
        EnableBehaviours<PulseExpandFade>(root.transform);
        EnableBehaviours<ParticleBreath>(root.transform);
        EnableBehaviours<FourStemMusicController>(root.transform);
    }

    static void EnableBehaviours<T>(Transform root) where T : Behaviour
    {
        if (root == null) return;
        var list = root.GetComponentsInChildren<T>(true);
        for (int i = 0; i < list.Length; i++)
        {
            if (list[i] != null)
                list[i].enabled = true;
        }
    }

    static void SetRootRenderersEnabled(int sceneIndex, bool enabled)
    {
        GameObject root = GetSceneRoot(sceneIndex);
        if (root == null) return;
        if (!root.activeSelf)
            root.SetActive(true);

        var renderers = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
                renderers[i].enabled = enabled;
        }
    }

    static GameObject GetSceneRoot(int sceneIndex)
    {
        if (SceneSwitcher.Instance == null || SceneSwitcher.Instance.scenes == null)
            return null;
        if (sceneIndex < 0 || sceneIndex >= SceneSwitcher.Instance.scenes.Length)
            return null;
        return SceneSwitcher.Instance.scenes[sceneIndex];
    }

    static void DeactivateChapterRoots()
    {
        if (SceneSwitcher.Instance == null || SceneSwitcher.Instance.scenes == null)
            return;
        var scenes = SceneSwitcher.Instance.scenes;
        int s0 = EndlessSceneBootstrap.Skin0Index;
        int s1 = EndlessSceneBootstrap.Skin1Index;
        for (int i = 0; i < scenes.Length; i++)
        {
            if (i == s0 || i == s1) continue;
            if (scenes[i] != null && scenes[i].activeSelf)
                scenes[i].SetActive(false);
        }
    }

    static void DeactivateEndlessRoots()
    {
        if (SceneSwitcher.Instance == null || SceneSwitcher.Instance.scenes == null)
            return;
        int s0 = EndlessSceneBootstrap.Skin0Index;
        int s1 = EndlessSceneBootstrap.Skin1Index;
        var scenes = SceneSwitcher.Instance.scenes;
        if (s0 >= 0 && s0 < scenes.Length && scenes[s0] != null)
            scenes[s0].SetActive(false);
        if (s1 >= 0 && s1 < scenes.Length && scenes[s1] != null)
            scenes[s1].SetActive(false);
    }

    static void RegisterMusicOnActiveSkin()
    {
        int idx = SkinIndex == 0
            ? EndlessSceneBootstrap.Skin0Index
            : EndlessSceneBootstrap.Skin1Index;
        GameObject root = GetSceneRoot(idx);
        if (root == null) return;

        SilenceAllFourStem();

        var music4 = root.GetComponentInChildren<FourStemMusicController4>(true);
        if (music4 != null)
        {
            music4.enabled = true;
            FourStemMusicController4.Instance = music4;
            AtmosphereProxy.Register(music4);
            return;
        }

        var music = root.GetComponentInChildren<FourStemMusicController>(true);
        if (music != null)
        {
            music.enabled = true;
            FourStemMusicController.Instance = music;
            AtmosphereProxy.Register(music);
        }
    }

    static void SilenceAllFourStem()
    {
        var all4 = Object.FindObjectsOfType<FourStemMusicController4>(true);
        for (int i = 0; i < all4.Length; i++)
        {
            var m = all4[i];
            if (m == null || m.tracks == null) continue;
            for (int t = 0; t < m.tracks.Length; t++)
            {
                if (m.tracks[t] == null) continue;
                m.tracks[t].Stop();
                m.tracks[t].volume = 0f;
            }
        }

        var all = Object.FindObjectsOfType<FourStemMusicController>(true);
        for (int i = 0; i < all.Length; i++)
        {
            var m = all[i];
            if (m == null || m.tracks == null) continue;
            for (int t = 0; t < m.tracks.Length; t++)
            {
                if (m.tracks[t] == null) continue;
                m.tracks[t].Stop();
                m.tracks[t].volume = 0f;
            }
        }
    }

    static void CancelPendingSwap()
    {
        pendingSkinSwap = false;
        if (pendingSwapTween != null && pendingSwapTween.IsActive())
            pendingSwapTween.Kill();
        pendingSwapTween = null;
        if (tierForceTween != null && tierForceTween.IsActive())
            tierForceTween.Kill();
        tierForceTween = null;
    }
}
