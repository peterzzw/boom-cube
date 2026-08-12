// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 无限模式独立环境拷贝（旧雾林/二章皮肤用）。现无限模式改走第三章气氛，
/// 仍保留注册逻辑以免旧场景节点残留。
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
/// 无限模式：整体沿用第三章气氛与特效（曲线背景 / 崩塌色带 / 预制体外观等），
/// 但不启用第三章限时消除。玩法代理关 = 第三章第 1 关（21）。
/// </summary>
public static class EndlessMode
{
    /// <summary>玩法代理关：第三章第 1 关（同款下落/材质；无限模式跳过限时）。</summary>
    public static int ProxyLevelId => ChapterUtil.Chapter3FirstLevelId;

    public static bool Active { get; private set; }
    /// <summary>兼容旧调用：无限模式不再切换皮肤，恒为 0。</summary>
    public static int SkinIndex { get; private set; }
    public static bool IsFogSkin => false;
    public static bool IsChapter2Skin => false;

    /// <summary>本局开始时刻（unscaled），用于 Game Over 时长。</summary>
    static float playStartUnscaled = -1f;

    public static void Begin()
    {
        Active = true;
        SkinIndex = 0;
        playStartUnscaled = -1f;
        EndlessSceneBootstrap.EnsureClones();
        DeactivateEndlessRoots();
        Score2Manager.Instance?.resetScore();
        EndlessGameOverUi.Hide();
        Debug.Log("[EndlessMode] Begin chapter3 presentation (no timed clear)");
    }

    /// <summary>玩法真正开打时调用（3-2-1 / loading 之后）。</summary>
    public static void MarkPlayStarted()
    {
        if (!Active) return;
        playStartUnscaled = Time.unscaledTime;
    }

    public static float GetPlayDurationSeconds()
    {
        if (playStartUnscaled < 0f) return 0f;
        return Mathf.Max(0f, Time.unscaledTime - playStartUnscaled);
    }

    public static void End()
    {
        if (!Active)
        {
            Chapter3TimedClearMode.End();
            Chapter3CurveBackdrop.Clear();
            EndlessGameOverUi.Hide();
            return;
        }

        Active = false;
        SkinIndex = 0;
        playStartUnscaled = -1f;
        Chapter3TimedClearMode.End();
        Chapter3CurveBackdrop.Clear();
        EndlessGameOverUi.Hide();
        MistyForestAmbientBgm.MuteOriginalBgm = false;
        MistyForestAmbientBgm.NotifyGameplayEnded();
        ClearFogScatterVideo.SetPackageActive(false);
        CyberGameplayRestyle.ForceClassicLook();
        HideHouse4Visuals.SetHidden(false);
        DeactivateEndlessRoots();
        Debug.Log("[EndlessMode] End");
    }

    /// <summary>旧逻辑：≥2 排切雾林/二章。现固定第三章气氛，不再切肤。</summary>
    public static void OnLineClear(int lineCount, int distinctRows = 0)
    {
        // no-op
    }

    public static void ApplyCurrentSkin(bool reloadMusic = true)
    {
        if (!Active) return;
        ApplyChapter3Presentation(reloadMusic);
    }

    /// <summary>与 LevelAtmosphereGate 第三章分支对齐，但不开限时条。</summary>
    static void ApplyChapter3Presentation(bool reloadMusic)
    {
        DeactivateEndlessRoots();

        if (StatusContant.levelConfig != null)
            ChapterSceneRouter.SwitchForCurrentLevel(StatusContant.levelConfig.scene);
        else
            ChapterSceneRouter.SwitchForCurrentLevel(0);

        HideHouse4Visuals.SetHidden(true);
        CyberGameplayRestyle.ForceClassicLook();

        Level1BlackBackdrop.Clear();
        ClearFogScatterVideo.SetPackageActive(false);
        // 第三章用 Quad3，不要刷黑底盖住
        Level5PhotoBackdrop.Clear();
        QuadRainGlassBackdrop.Clear();
        EnergyGroveAtmosphere.SetActive(false);

        AtmosphereLightCycle.CycleEnabled = false;
        AtmosphereLightCycle.RestoreChapter1Light();

        ScreenRainGlassFx.SetEnabled(false);
        ScreenWaterRippleFx.SetAutoEnabled(false);

        MistyForestAmbientBgm.MuteOriginalBgm = false;
        MistyForestAmbientBgm.NotifyGameplayEnded();
        try { AtmosphereProxy.RestoreMasterVolume(0.35f); } catch { /* ignore */ }

        HousePanelClearPressure.StopAndRestore();
        Chapter3CurveBackdrop.Apply();
        // 无限模式明确不走限时
        Chapter3TimedClearMode.End();

        GameUtils.ApplyPlayColorForCurrentLevel();

        if (reloadMusic && StatusContant.levelConfig != null)
            AtmosphereProxy.LoadLevelTracks(StatusContant.levelConfig.music);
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
}
