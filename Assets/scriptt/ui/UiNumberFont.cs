// SPDX-License-Identifier: MIT
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>局内数字用 Orbitron（与过关 demo 同款）。TMP 挂中文 fallback，避免夹杂文案缺字。</summary>
public static class UiNumberFont
{
    const string OrbitronResource = "Fonts/Orbitron SDF";

    static TMP_FontAsset s_tmp;
    static Font s_legacy;

    public static TMP_FontAsset GetTmp()
    {
        if (s_tmp != null) return s_tmp;
        s_tmp = Resources.Load<TMP_FontAsset>(OrbitronResource);
#if UNITY_EDITOR
        if (s_tmp == null)
            s_tmp = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/Fonts/N/Orbitron-VariableFont_wght SDF.asset");
#endif
        if (s_tmp == null)
        {
            foreach (var a in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (a != null && a.name.IndexOf("Orbitron", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    s_tmp = a;
                    break;
                }
            }
        }
        EnsureFallbacks();
        EnsureDigitGlyphs();
        return s_tmp;
    }

    public static Font GetLegacy()
    {
        if (s_legacy != null) return s_legacy;
        TMP_FontAsset tmp = GetTmp();
        if (tmp != null && tmp.sourceFontFile != null)
            s_legacy = tmp.sourceFontFile;
#if UNITY_EDITOR
        if (s_legacy == null)
            s_legacy = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>(
                "Assets/Fonts/N/Orbitron-VariableFont_wght.ttf");
#endif
        if (s_legacy == null)
            s_legacy = LocalizationManager.GetCurrentOsFont(36);
        return s_legacy;
    }

    public static void Apply(Text label)
    {
        if (label == null) return;
        Font font = GetLegacy();
        if (font != null)
            label.font = font;
    }

    public static void Apply(TMP_Text tmp)
    {
        if (tmp == null) return;
        LocalizationManager.ApplyFont(tmp, GetTmp());
    }

    static void EnsureDigitGlyphs()
    {
        if (s_tmp == null) return;
        if (s_tmp.atlasPopulationMode != AtlasPopulationMode.Dynamic) return;
        try
        {
            s_tmp.isMultiAtlasTexturesEnabled = true;
            s_tmp.TryAddCharacters("+-0123456789 ");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[UiNumberFont] TryAddCharacters: " + e.Message);
        }
    }

    static void EnsureFallbacks()
    {
        if (s_tmp == null) return;
        LocalizationManager.EnsureSymbolFallback(s_tmp);
        TMP_FontAsset body = LocalizationManager.GetCurrentFont()
            ?? LocalizationManager.GetChineseUiFont();
        if (body == null || body == s_tmp) return;
        if (s_tmp.fallbackFontAssetTable == null)
            s_tmp.fallbackFontAssetTable = new List<TMP_FontAsset>();
        if (!s_tmp.fallbackFontAssetTable.Contains(body))
            s_tmp.fallbackFontAssetTable.Insert(0, body);
    }
}
