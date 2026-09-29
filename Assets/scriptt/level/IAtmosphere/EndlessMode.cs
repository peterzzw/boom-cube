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

    public const float SpawnHeightMin = 25f;
    public const float SpawnHeightMax = 60f;
    /// <summary>预览块相对开落高度再抬高这么多（与旧逻辑 50→25 的间隙一致）。</summary>
    public const float PreviewAboveSpawn = 25f;
    const string SpawnHeightPrefsKey = "EndlessSpawnHeight";

    public const int FallSpeedTierCount = 5;
    const string FallSpeedTierPrefsKey = "EndlessFallSpeedTier";
    const string UseClassicFallPrefsKey = "EndlessUseClassicFall";
    const string FallSchemePrefsKey = "EndlessFallScheme";

    /// <summary>方案编号：进无限模式默认用方案 3。</summary>
    public const int DefaultFallScheme = 1;

    /// <summary>连续下落 5 档每帧位移。1 最慢 → 5 最快。</summary>
    public static readonly float[] SoftFallSpeedByTier = { 0.02f, 0.04f, 0.06f, 0.1f, 0.2f };

    /// <summary>经典步进 5 档：每隔多少帧落半格。1 最慢 → 5 最快。</summary>
    public static readonly int[] ClassicFallIntervalByTier = { 60, 36, 20, 10, 4 };

    /// <summary>歌曲播放速率（固定 1 倍；下落速度由方案档位控制）。</summary>
    public static readonly float[] MusicPitchByTier = { 1f, 1f, 1f, 1f, 1f };

    public static bool Active { get; private set; }

    /// <summary>无限模式调试 UI（方案切换 / 表面贴图 / 右上角速度档）。改 true 即可再打开。</summary>
    public const bool ShowDebugUi = false;
    /// <summary>兼容旧调用：无限模式不再切换皮肤，恒为 0。</summary>
    public static int SkinIndex { get; private set; }
    public static bool IsFogSkin => false;
    public static bool IsChapter2Skin => false;

    /// <summary>当前下落方案（1/2…）。</summary>
    public static int FallScheme
    {
        get => Mathf.Max(1, PlayerPrefs.GetInt(FallSchemePrefsKey, DefaultFallScheme));
        set
        {
            int v = Mathf.Max(1, value);
            PlayerPrefs.SetInt(FallSchemePrefsKey, v);
            PlayerPrefs.Save();
            if (Active)
                ApplyFallScheme(v);
        }
    }

    /// <summary>
    /// 方案1：经典 + 第2档 + FallingShapesSymphony。
    /// 方案2：经典 + 第4档 + BlockPartyShuffle。
    /// 方案3：连续 + 第4档 + Aug13Continuous。
    /// 方案4：经典 + 第3档 + Aug15Scheme4。
    /// 曲目播完自动切下一方案（速度档随之对应）。
    /// </summary>
    public static void ApplyFallScheme(int schemeId)
    {
        switch (schemeId)
        {
            case 4:
                ApplyScheme4();
                break;
            case 3:
                ApplyScheme3();
                break;
            case 2:
                ApplyScheme2();
                break;
            case 1:
            default:
                ApplyScheme1();
                break;
        }
    }

    /// <summary>方案1：经典方块下落，第 2 档速度，FallingShapesSymphony；外观固定 Cubewu/c2 + 新统一色。</summary>
    public static void ApplyScheme1()
    {
        PlayerPrefs.SetInt(FallSchemePrefsKey, 1);
        PlayerPrefs.SetInt(UseClassicFallPrefsKey, 1);
        SetSpeedTier(2, refreshHud: false);
        PlayerPrefs.Save();
        ApplyFallModeToStatus();
        GameUtils.ForceGrayBlocks = false;
        RollSchemeBlockColor(recolorField: false);
        GameUtils.RefreshEndlessSchemeBlockVisuals();
        if (Active)
            GameUtils.RecolorEndlessBlocksToSchemeColor();
        if (Active)
            EndlessSpecialBlocks.OnSchemeApplied(1);
        SyncBgmIfPlaying();
        Debug.Log("[EndlessMode] 已应用方案1：经典 + 档2 + Cubewu/c2 + FallingShapesSymphony color=" + ColorUtility.ToHtmlStringRGB(CurrentBlockColor));
    }

    /// <summary>方案2：经典方块下落，第 4 档速度，BlockPartyShuffle；外观固定 Cubewu/c2 + 新统一色。</summary>
    public static void ApplyScheme2()
    {
        PlayerPrefs.SetInt(FallSchemePrefsKey, 2);
        PlayerPrefs.SetInt(UseClassicFallPrefsKey, 1);
        SetSpeedTier(4, refreshHud: false);
        PlayerPrefs.Save();
        ApplyFallModeToStatus();
        GameUtils.ForceGrayBlocks = false;
        RollSchemeBlockColor(recolorField: false);
        GameUtils.RefreshEndlessSchemeBlockVisuals();
        if (Active)
            GameUtils.RecolorEndlessBlocksToSchemeColor();
        if (Active)
            EndlessSpecialBlocks.OnSchemeApplied(2);
        SyncBgmIfPlaying();
        Debug.Log("[EndlessMode] 已应用方案2：经典 + 档4 + Cubewu/c2 + BlockPartyShuffle color=" + ColorUtility.ToHtmlStringRGB(CurrentBlockColor));
    }

    /// <summary>方案3：连续软下落，第 4 档速度，Aug13Continuous；外观固定 Cubewu/c2 + 新统一色。</summary>
    public static void ApplyScheme3()
    {
        PlayerPrefs.SetInt(FallSchemePrefsKey, 3);
        PlayerPrefs.SetInt(UseClassicFallPrefsKey, 0);
        SetSpeedTier(4, refreshHud: false);
        PlayerPrefs.Save();
        ApplyFallModeToStatus();
        GameUtils.ForceGrayBlocks = false;
        RollSchemeBlockColor(recolorField: false);
        GameUtils.RefreshEndlessSchemeBlockVisuals();
        if (Active)
            GameUtils.RecolorEndlessBlocksToSchemeColor();
        if (Active)
            EndlessSpecialBlocks.OnSchemeApplied(3);
        SyncBgmIfPlaying();
        Debug.Log("[EndlessMode] 已应用方案3：连续 + 档4 + Cubewu/c2 + Aug13Continuous color=" + ColorUtility.ToHtmlStringRGB(CurrentBlockColor));
    }

    /// <summary>方案4：经典方块下落，第 3 档速度，Aug15Scheme4；外观固定 Cubewu/c2 + 新统一色。</summary>
    public static void ApplyScheme4()
    {
        PlayerPrefs.SetInt(FallSchemePrefsKey, 4);
        PlayerPrefs.SetInt(UseClassicFallPrefsKey, 1);
        SetSpeedTier(3, refreshHud: false);
        PlayerPrefs.Save();
        ApplyFallModeToStatus();
        GameUtils.ForceGrayBlocks = false;
        RollSchemeBlockColor(recolorField: false);
        GameUtils.RefreshEndlessSchemeBlockVisuals();
        if (Active)
            GameUtils.RecolorEndlessBlocksToSchemeColor();
        if (Active)
            EndlessSpecialBlocks.OnSchemeApplied(4);
        SyncBgmIfPlaying();
        Debug.Log("[EndlessMode] 已应用方案4：经典 + 档3 + Cubewu/c2 + Aug15Scheme4 color=" + ColorUtility.ToHtmlStringRGB(CurrentBlockColor));
    }

    /// <summary>播放列表顺序（播完切下一首）：1 → 3 → 2 → 4 → 循环。</summary>
    public static readonly int[] AvailableFallSchemes = { 1, 3, 2, 4 };

    /// <summary>当前方案统一方块色（每次切方案重新随机，之后下落块同色）。</summary>
    public static Color CurrentBlockColor { get; private set; } = Color.white;

    /// <summary>无限模式进行中：用方案统一色刷方块。</summary>
    public static bool UsesSchemeBlockColor => Active;

    /// <summary>兼容旧名：现为全方案统一色。</summary>
    public static bool UsesRandomBlockColors => UsesSchemeBlockColor;

    /// <summary>切方案时抽一颗与当前不同的新色，并刷场上/预览/下落件。</summary>
    public static void RollSchemeBlockColor(bool recolorField = true)
    {
        CurrentBlockColor = GameUtils.TakeEndlessScheme2PieceColor(CurrentBlockColor);
        StatusContant.cubeColor = CurrentBlockColor;
        if (recolorField && Active)
            GameUtils.RecolorEndlessBlocksToSchemeColor();
        if (Active)
            SyncSchemeAtmosphereColors();
    }

    /// <summary>背景同色加深；消除曲线保持随机亮色。</summary>
    public static void SyncSchemeAtmosphereColors()
    {
        if (!Active) return;
        Color block = CurrentBlockColor;
        block.a = 1f;
        Chapter3CurveBackdrop.SetStrokeColorOverride(null);
        Chapter3CurveBackdrop.SetBackdropColor(block);
        AtmosphereProxy.SetTheme(block);
    }

    /// <summary>
    /// 按场上已落地最高层返回三种朝向权重，顺序与关卡配置一致：
    /// [Y躺地, X竖板, Z侧墙] → GetRandom123 → 1/2/3。
    /// </summary>
    public static float[] GetShapeProbabilityByHeight(int maxLayer)
    {
        if (maxLayer < 0) maxLayer = 0;
        if (maxLayer <= 3) return new float[] { 0.50f, 0.25f, 0.25f }; // Y50 X25 Z25
        if (maxLayer <= 6) return new float[] { 0.20f, 0.40f, 0.40f }; // Y20 X40 Z40
        if (maxLayer <= 8) return new float[] { 0.05f, 0.47f, 0.48f }; // Y5  X47 Z48
        return new float[] { 0f, 0.50f, 0.50f };                       // Y0  X50 Z50
    }

    /// <summary>当前曲目播完：切到下一方案，下落速度与歌曲一起对应。</summary>
    public static void AdvanceFallSchemeOnTrackEnd()
    {
        if (!Active) return;
        if (AvailableFallSchemes == null || AvailableFallSchemes.Length == 0) return;

        int current = FallScheme;
        int idx = 0;
        for (int i = 0; i < AvailableFallSchemes.Length; i++)
        {
            if (AvailableFallSchemes[i] == current)
            {
                idx = i;
                break;
            }
        }
        int next = AvailableFallSchemes[(idx + 1) % AvailableFallSchemes.Length];
        ApplyFallScheme(next);
        EndlessFallSpeedHud.RefreshAfterSchemeChange();
        EndlessSchemeDebugUi.Refresh();
        Debug.Log("[EndlessMode] 曲目结束切方案 " + current + " → " + next +
                  " tier=" + FallSpeedTier + " pitch=" + MusicPitch);
    }

    /// <summary>true=经典俄罗斯步进下落；false=连续软下落。</summary>
    public static bool UseClassicFall
    {
        get => PlayerPrefs.GetInt(UseClassicFallPrefsKey, 1) != 0; // 方案1默认
        set
        {
            PlayerPrefs.SetInt(UseClassicFallPrefsKey, value ? 1 : 0);
            PlayerPrefs.Save();
            if (Active)
            {
                ApplyFallModeToStatus();
                SyncBgmIfPlaying();
            }
        }
    }

    /// <summary>倒计时走完、真正开打后才为 true（此前不播 BGM）。</summary>
    public static bool HasPlayStarted => Active && playStartUnscaled >= 0f;

    /// <summary>仅在开打后切 BGM；loading / 倒计时期间保持静音。</summary>
    static void SyncBgmIfPlaying()
    {
        if (HasPlayStarted)
            EndlessClassicBgm.SyncWithFallMode();
        else
            EndlessClassicBgm.Stop();
    }

    /// <summary>下落/歌曲共用速度档 1–5（越大越快；方案自带档位，曲目播完切方案时一起换）。</summary>
    public static int FallSpeedTier
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(FallSpeedTierPrefsKey, 3), 1, FallSpeedTierCount);
        set => SetSpeedTier(value, refreshHud: true);
    }

    /// <summary>歌曲播放速率（固定正常 1 倍）。</summary>
    public static float MusicPitch => 1f;

    /// <summary>当前档对应的连续下落速度。</summary>
    public static float FallSpeed => SoftFallSpeedByTier[FallSpeedTier - 1];

    /// <summary>当前档对应的经典隔帧数。</summary>
    public static int ClassicFallIntervalFrames => ClassicFallIntervalByTier[FallSpeedTier - 1];

    static void SetSpeedTier(int tier, bool refreshHud)
    {
        int v = Mathf.Clamp(tier, 1, FallSpeedTierCount);
        PlayerPrefs.SetInt(FallSpeedTierPrefsKey, v);
        PlayerPrefs.Save();
        if (Active)
        {
            ApplyFallModeToStatus();
            EndlessClassicBgm.ApplyPitchFromTier();
            if (refreshHud)
                EndlessFallSpeedHud.RefreshAfterSchemeChange();
        }
    }

    // 兼容旧 HUD / 调用
    public const float FallSpeedMin = 0.02f;
    public const float FallSpeedMax = 0.2f;
    public const float ClassicFallSpeedMin = 1f;
    public const float ClassicFallSpeedMax = 8f;

    /// <summary>初始开落高度（世界 Y，局内滑杆 25–60，默认 25）。</summary>
    public static float SpawnHeight
    {
        get
        {
            float v = PlayerPrefs.GetFloat(SpawnHeightPrefsKey, SpawnHeightMin);
            return Mathf.Clamp(v, SpawnHeightMin, SpawnHeightMax);
        }
        set
        {
            float old = SpawnHeight;
            float v = Mathf.Clamp(value, SpawnHeightMin, SpawnHeightMax);
            if (Mathf.Abs(old - v) < 0.001f) return;
            PlayerPrefs.SetFloat(SpawnHeightPrefsKey, v);
            PlayerPrefs.Save();
            if (Active)
                ApplySpawnHeightDelta(v - old);
        }
    }

    /// <summary>下一组预览生成时的 Y 偏移（开落高度 + 预览抬高）。</summary>
    public static float PreviewYOffset => SpawnHeight + PreviewAboveSpawn;

    /// <summary>本局开始时刻（unscaled），用于 Game Over 时长。</summary>
    static float playStartUnscaled = -1f;

    /// <summary>按开关写入 moveType + 当前速度档 + 歌曲速率。</summary>
    public static void ApplyFallModeToStatus()
    {
        StatusContant.moveType = UseClassicFall ? 2 : 1;
        ApplyFallSpeedToStatus();
        ApplyClassicFallSpeedToStatus();
        EndlessClassicBgm.ApplyPitchFromTier();
    }

    /// <summary>写入自然下落速度；若正在按 ↓ 快落，只更新 Temp，落地后生效。</summary>
    public static void ApplyFallSpeedToStatus()
    {
        float s = FallSpeed;
        StatusContant.down1_speedTemp = s;
        if (PlayerController.Instance != null && PlayerController.Instance.IsFastDropAccelActive)
            return;
        StatusContant.down1_speed = s;
    }

    public static void ApplyClassicFallSpeedToStatus()
    {
        int frames = Mathf.Max(1, ClassicFallIntervalFrames);
        StatusContant.down2_speed = frames;
        StatusContant.down2_speedTemp = frames;
    }

    /// <summary>滑杆改高度时：当前下落件与预览件整体平移。</summary>
    public static void ApplySpawnHeightDelta(float dy)
    {
        if (Mathf.Abs(dy) < 0.001f) return;
        var pc = Object.FindObjectOfType<PlayerController>();
        if (pc == null) return;
        ShiftBlocksY(pc.clones, dy);
        ShiftBlocksY(pc.PreviewBlocks, dy);
    }

    static void ShiftBlocksY(System.Collections.Generic.List<GameObject> list, float dy)
    {
        if (list == null) return;
        for (int i = 0; i < list.Count; i++)
        {
            var c = list[i];
            if (c == null) continue;
            Vector3 p = c.transform.position;
            p.y += dy;
            c.transform.position = p;
        }
    }

    public static void Begin()
    {
        Active = true;
        SkinIndex = 0;
        playStartUnscaled = -1f;
        EndlessSpecialBlocks.ClearAll();
        EndlessSceneBootstrap.EnsureClones();
        DeactivateEndlessRoots();
        Score2Manager.Instance?.resetScore();
        EndlessGameOverUi.Hide();
        EndlessFallSpeedHud.Hide();
        // 后台预载全部 BGM，切歌时不卡（开打前不播放）
        EndlessClassicBgm.PreloadAll();
        CubewuManager.EnsureExists();
        LocalizationManager.HardenAllTmpTexts();
        // 进无限模式默认方案（DefaultFallScheme）
        ApplyFallScheme(DefaultFallScheme);
        EndlessClassicBgm.Stop();
        Debug.Log("[EndlessMode] Begin scheme=" + FallScheme +
                  " classic=" + UseClassicFall +
                  " tier=" + FallSpeedTier +
                  " soft=" + FallSpeed + " step=" + ClassicFallIntervalFrames +
                  " spawnH=" + SpawnHeight);
    }

    /// <summary>玩法真正开打时调用（3-2-1 / loading 之后）。</summary>
    public static void MarkPlayStarted()
    {
        if (!Active) return;
        playStartUnscaled = Time.unscaledTime;
        ApplyFallModeToStatus();
        GameUtils.ForceGrayBlocks = false;
        GameUtils.RefreshEndlessSchemeBlockVisuals();
        GameUtils.RecolorEndlessBlocksToSchemeColor();
        SyncSchemeAtmosphereColors();
        LocalizationManager.HardenAllTmpTexts();
        if (ShowDebugUi)
        {
            EndlessFallSpeedHud.Show();
            EndlessSchemeDebugUi.Show();
            EndlessFaceOverlayUi.Show();
        }
        else
        {
            EndlessFallSpeedHud.Hide();
            EndlessSchemeDebugUi.Hide();
            EndlessFaceOverlayUi.Hide();
        }
        EndlessClassicBgm.SyncWithFallMode();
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
            EndlessFallSpeedHud.Hide();
            EndlessSchemeDebugUi.Hide();
            EndlessFaceOverlayUi.Hide();
            EndlessClassicBgm.Stop();
            return;
        }

        Active = false;
        SkinIndex = 0;
        playStartUnscaled = -1f;
        EndlessSpecialBlocks.ClearAll();
        if (CubewuManager.Instance != null)
            CubewuManager.Instance.RecycleAllCubes();
        Chapter3TimedClearMode.End();
        Chapter3CurveBackdrop.Clear();
        EndlessGameOverUi.Hide();
        EndlessFallSpeedHud.Hide();
        EndlessSchemeDebugUi.Hide();
        EndlessFaceOverlayUi.Hide();
        EndlessClassicBgm.Stop();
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

        HousePanelClearPressure.StopAndRestore();
        Chapter3CurveBackdrop.Apply();
        SyncSchemeAtmosphereColors();
        // 再保险：开打后若气氛闸晚一拍，消除时仍会 Activate；此处确保画布已亮
        if (!ChapterUtil.IsChapter3)
            Debug.LogWarning($"[EndlessMode] levelIndex={StatusContant.levelIndex} 非第三章，但无限模式仍启用曲线画布");
        // 无限模式明确不走限时
        Chapter3TimedClearMode.End();

        GameUtils.ApplyPlayColorForCurrentLevel();

        // 无限模式全程无 BGM：不加载分轨，也不走消除升档
        try { AtmosphereProxy.HardSilence(); } catch { /* ignore */ }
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
