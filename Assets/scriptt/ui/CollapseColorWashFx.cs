// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 第三章 / 无限模式多排崩塌：直接切换背景色（不再做屏幕色带下落）。
/// </summary>
public class CollapseColorWashFx : MonoBehaviour
{
    static CollapseColorWashFx instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        Ensure();
    }

    static CollapseColorWashFx Ensure()
    {
        if (instance != null) return instance;
        var go = new GameObject("CollapseColorWashFx");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<CollapseColorWashFx>();
        return instance;
    }

    /// <summary>崩塌时调用：立刻换背景色。</summary>
    public static void Play()
    {
        if (!ChapterUtil.UsesChapter3Scene && !EndlessMode.Active)
            return;
        Ensure().PlayInternal();
    }

    void PlayInternal()
    {
        // 无限：崩塌时保持方案统一色底，不要随机换色
        if (EndlessMode.Active && EndlessMode.UsesSchemeBlockColor)
        {
            Chapter3CurveBackdrop.SetBackdropColor(EndlessMode.CurrentBlockColor);
            return;
        }

        Color tint = PickColor();
        Chapter3CurveBackdrop.SetBackdropColor(tint);
        AtmosphereProxy.SetTheme(tint);
    }

    static Color PickColor()
    {
        // 无限模式：背景跟当前方案方块色（SetBackdropColor 内会压深）
        if (EndlessMode.Active && EndlessMode.UsesSchemeBlockColor)
            return EndlessMode.CurrentBlockColor;

        // 多排已刷主题色时，背景跟主题色走
        if (GameUtils.ForceGrayBlocks)
            return GameUtils.ForcedPlayColor;

        var palette = GameUtils.MultiClearThemePalette;
        if (palette != null && palette.Length > 0)
        {
            Color raw = palette[Random.Range(0, palette.Length)];
            return GameUtils.ProcessMultiClearThemeColor(raw);
        }
        return new Color(
            Random.Range(0.2f, 1f),
            Random.Range(0.2f, 1f),
            Random.Range(0.2f, 1f),
            1f);
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
