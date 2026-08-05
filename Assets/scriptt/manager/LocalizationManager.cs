using System.Collections.Generic;
using UnityEngine;
using System.IO;
using Newtonsoft.Json;
using TMPro;
public enum Language
{
    English,
    ChineseTraditional,
    ChineseSimplified,
    Japanese,
    Korean,
    Russian
}

public static class LocalizationManager 
{
    const string PrefsKey = "GameLanguage";

    public static Language CurrentLanguage = Language.English;
    private static Dictionary<string, string> currentLanguageTexts = new Dictionary<string, string>();

    public static event System.Action OnLanguageChanged;

    public static TMP_FontAsset fontEnglish;
    public static TMP_FontAsset fontChineseSimplified;
    public static TMP_FontAsset fontChineseTraditional;
    public static TMP_FontAsset fontJapanese;
    public static TMP_FontAsset fontKorean;
    public static TMP_FontAsset fontRussian;

    /// <summary>中文 UI：普惠体 Light（字形更细、且图集更完整，避免 TMP Fallback NRE）。</summary>
    const string ChineseUiFontResourcePath = "Fonts/AlibabaPuHuiTi-3-55-Regular SDF";
    static TMP_FontAsset fontChineseUi;

    /// <summary>材质/图集齐全才可用，否则 TMP Fallback 会 NRE。</summary>
    public static bool IsUsableTmpFont(TMP_FontAsset font)
    {
        if (font == null) return false;
        if (font.material == null) return false;
        try
        {
            var tex = font.material.HasProperty(ShaderUtilities.ID_MainTex)
                ? font.material.GetTexture(ShaderUtilities.ID_MainTex)
                : null;
            if (tex != null) return true;
        }
        catch
        {
            // ignore
        }

        if (font.atlasTextures != null)
        {
            for (int i = 0; i < font.atlasTextures.Length; i++)
            {
                if (font.atlasTextures[i] != null) return true;
            }
        }
        return font.atlasTexture != null;
    }

    /// <summary>安全设置 TMP 字体 + 材质，避免旧材质与新字体混用触发 Fallback NRE。</summary>
    public static void ApplyFont(TMP_Text tmp, TMP_FontAsset font)
    {
        if (tmp == null || !IsUsableTmpFont(font)) return;
        SanitizeFontFallbacks(font);
        // 彻底清空该字体 fallback：缺字显示方框，也不要崩
        if (font.fallbackFontAssetTable != null)
            font.fallbackFontAssetTable.Clear();
        tmp.font = font;
        if (font.material != null)
            tmp.fontSharedMaterial = font.material;
    }

    /// <summary>安全改字并刷新网格；Fallback 材质异常时吞掉 NRE，避免整页白字/崩。</summary>
    public static void SafeSetText(TMP_Text tmp, string text, TMP_FontAsset preferredFont = null)
    {
        if (tmp == null) return;

        var font = preferredFont;
        if (!IsUsableTmpFont(font))
            font = tmp.font;
        if (!IsUsableTmpFont(font))
            font = GetCurrentFont();
        if (!IsUsableTmpFont(font))
            font = GetChineseUiFont();
        if (!IsUsableTmpFont(font))
            font = TMP_Settings.defaultFontAsset;

        if (IsUsableTmpFont(font))
            ApplyFont(tmp, font);

        tmp.text = text ?? "";

        try
        {
            if (tmp.font != null && tmp.fontSharedMaterial != null)
            {
                Texture tex = null;
                if (tmp.fontSharedMaterial.HasProperty(ShaderUtilities.ID_MainTex))
                    tex = tmp.fontSharedMaterial.GetTexture(ShaderUtilities.ID_MainTex);
                if (tex != null)
                    tmp.ForceMeshUpdate(true);
            }
        }
        catch (System.Exception)
        {
            // TMP GetFallbackMaterial 在缺 atlas 时会 NRE；忽略以免打断 UI
        }
    }

    /// <summary>去掉 atlas 为空的 fallback，避免 TMP GetFallbackMaterial NRE。</summary>
    public static void SanitizeFontFallbacks(TMP_FontAsset font)
    {
        if (font == null) return;

        if (font.fallbackFontAssetTable != null)
        {
            for (int i = font.fallbackFontAssetTable.Count - 1; i >= 0; i--)
            {
                if (!IsUsableTmpFont(font.fallbackFontAssetTable[i]))
                    font.fallbackFontAssetTable.RemoveAt(i);
            }
        }
    }

    /// <summary>启动时清理全局 TMP fallback，防止任意 UI 刷新时 NRE。</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void SanitizeGlobalTmpFallbacksOnLoad() => SanitizeGlobalTmpFallbacks();

    public static void SanitizeGlobalTmpFallbacks()
    {
        try
        {
            if (TMP_Settings.fallbackFontAssets != null)
            {
                for (int i = TMP_Settings.fallbackFontAssets.Count - 1; i >= 0; i--)
                {
                    if (!IsUsableTmpFont(TMP_Settings.fallbackFontAssets[i]))
                        TMP_Settings.fallbackFontAssets.RemoveAt(i);
                }
            }

            if (TMP_Settings.defaultFontAsset != null)
                SanitizeFontFallbacks(TMP_Settings.defaultFontAsset);

            foreach (var font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (font != null)
                    SanitizeFontFallbacks(font);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[LocalizationManager] Sanitize TMP fallbacks: " + e.Message);
        }
    }

    /// <summary>中文界面字体（优先普惠体 Light）。</summary>
    public static TMP_FontAsset GetChineseUiFont()
    {
        if (IsUsableTmpFont(fontChineseUi)) return fontChineseUi;

        // 1) 场景 Inspector 已绑的简体字体（Light）
        if (IsUsableTmpFont(fontChineseSimplified))
        {
            fontChineseUi = fontChineseSimplified;
            return fontChineseUi;
        }

        // 2) 按名称找 Light（比 Regular 更细更好看）
        fontChineseUi = FindUsableTmpFontByNameContains("AlibabaPuHuiTi-3-45-Light");
        if (fontChineseUi != null) return fontChineseUi;

        // 3) Resources Regular
        fontChineseUi = Resources.Load<TMP_FontAsset>(ChineseUiFontResourcePath);
        if (IsUsableTmpFont(fontChineseUi)) return fontChineseUi;

        // 4) 任意可用普惠体
        fontChineseUi = FindUsableTmpFontByNameContains("AlibabaPuHuiTi");
        if (fontChineseUi != null) return fontChineseUi;

        // 5) Noto（Dynamic，缺字易崩，最后才试）
        fontChineseUi = FindUsableTmpFontByNameContains("NotoSansSC-Medium");
        if (fontChineseUi != null) return fontChineseUi;

        if (IsUsableTmpFont(fontChineseTraditional))
            fontChineseUi = fontChineseTraditional;

        return fontChineseUi;
    }

    /// <summary>兼容旧调用。</summary>
    public static TMP_FontAsset GetAlibabaPuHuiTiFont() => GetChineseUiFont();

    static TMP_FontAsset FindUsableTmpFontByNameContains(string namePart)
    {
        if (string.IsNullOrEmpty(namePart)) return null;
        foreach (var f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
        {
            if (f == null || string.IsNullOrEmpty(f.name)) continue;
            if (f.name.IndexOf(" Atlas", System.StringComparison.OrdinalIgnoreCase) >= 0)
                continue;
            if (f.name.IndexOf(namePart, System.StringComparison.OrdinalIgnoreCase) < 0)
                continue;
            if (IsUsableTmpFont(f)) return f;
        }
        return null;
    }

    /// <summary>启动时调用：读上次选择的语言，没有则默认英语。</summary>
    public static void LoadSavedLanguage()
    {
        Language lang = Language.English;
        if (PlayerPrefs.HasKey(PrefsKey))
        {
            int v = PlayerPrefs.GetInt(PrefsKey, (int)Language.English);
            if (System.Enum.IsDefined(typeof(Language), v))
                lang = (Language)v;
        }
        LoadLanguage(lang);
    }

    static Dictionary<string, string> fallbackEnglishTexts;
    static Dictionary<string, string> fallbackChineseTexts;

    public static void LoadLanguage(Language lang)
    {
        EnsureFallbackDictionaries();

        string path = ResolveLocalizationPath(lang);
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            Debug.LogError("Localization file not found for: " + lang);
            currentLanguageTexts = new Dictionary<string, string>();
        }
        else
        {
            string json = File.ReadAllText(path);
            currentLanguageTexts = JsonConvert.DeserializeObject<Dictionary<string, string>>(json)
                ?? new Dictionary<string, string>();
        }

        CurrentLanguage = lang;
        PlayerPrefs.SetInt(PrefsKey, (int)lang);
        PlayerPrefs.Save();
        Debug.Log($"Loaded language: {lang}, keys={currentLanguageTexts.Count}, path={path}");

        OnLanguageChanged?.Invoke();
    }

    static string ResolveLocalizationPath(Language lang)
    {
        string root = Application.streamingAssetsPath;
        // 繁中文件名 historically 写成了 .json.json
        string[] candidates =
        {
            Path.Combine(root, $"Localization_{lang}.json"),
            lang == Language.ChineseTraditional
                ? Path.Combine(root, "Localization_ChineseTraditional.json.json")
                : null,
            lang == Language.ChineseTraditional
                ? Path.Combine(root, "Localization_ChineseTraditional.json")
                : null,
        };
        for (int i = 0; i < candidates.Length; i++)
        {
            string p = candidates[i];
            if (!string.IsNullOrEmpty(p) && File.Exists(p))
                return p;
        }
        return null;
    }

    static void EnsureFallbackDictionaries()
    {
        if (fallbackEnglishTexts == null)
            fallbackEnglishTexts = LoadDictFile("Localization_English.json");
        if (fallbackChineseTexts == null)
            fallbackChineseTexts = LoadDictFile("Localization_ChineseSimplified.json");
    }

    static Dictionary<string, string> LoadDictFile(string fileName)
    {
        string path = Path.Combine(Application.streamingAssetsPath, fileName);
        if (!File.Exists(path)) return new Dictionary<string, string>();
        try
        {
            return JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(path))
                ?? new Dictionary<string, string>();
        }
        catch
        {
            return new Dictionary<string, string>();
        }
    }

    public static string GetText(string key, params object[] args)
    {
        if (string.IsNullOrEmpty(key)) return key;

        if (!TryGetTemplate(key, out string template))
            return key;

        if (args == null || args.Length == 0)
            return template;
        try
        {
            return string.Format(template, args);
        }
        catch
        {
            return template;
        }
    }

    static bool TryGetTemplate(string key, out string template)
    {
        if (currentLanguageTexts != null && currentLanguageTexts.TryGetValue(key, out template)
            && !string.IsNullOrEmpty(template))
            return true;

        EnsureFallbackDictionaries();
        if (fallbackChineseTexts != null && fallbackChineseTexts.TryGetValue(key, out template)
            && !string.IsNullOrEmpty(template))
            return true;
        if (fallbackEnglishTexts != null && fallbackEnglishTexts.TryGetValue(key, out template)
            && !string.IsNullOrEmpty(template))
            return true;

        template = null;
        return false;
    }

    public static bool IsChineseLanguage()
    {
        return CurrentLanguage == Language.ChineseSimplified
            || CurrentLanguage == Language.ChineseTraditional;
    }

    /// <summary>当前语言对应的 TMP 字体（可能为 null，调用方需兜底）。</summary>
    public static TMP_FontAsset GetCurrentFont()
    {
        switch (CurrentLanguage)
        {
            case Language.ChineseSimplified:
                return GetChineseUiFont();
            case Language.ChineseTraditional:
            {
                var tc = FindUsableTmpFontByNameContains("NotoSansTC-Medium");
                if (tc != null) return tc;
                if (IsUsableTmpFont(fontChineseTraditional)) return fontChineseTraditional;
                return GetChineseUiFont();
            }
            case Language.Japanese:
                return IsUsableTmpFont(fontJapanese) ? fontJapanese : null;
            case Language.Korean:
                return IsUsableTmpFont(fontKorean) ? fontKorean : null;
            case Language.Russian:
                return IsUsableTmpFont(fontRussian) ? fontRussian : null;
            case Language.English:
            default:
                return IsUsableTmpFont(fontEnglish) ? fontEnglish : null;
        }
    }
}
