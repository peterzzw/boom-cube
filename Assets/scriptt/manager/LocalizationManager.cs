using System.Collections.Generic;
using System.Text;
using UnityEngine;
using System.IO;
using Newtonsoft.Json;
using TMPro;
using UnityEngine.TextCore.LowLevel;
#if UNITY_EDITOR
using UnityEditor;
#endif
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

    /// <summary>安全设置 TMP 字体 + 材质。</summary>
    public static void ApplyFont(TMP_Text tmp, TMP_FontAsset font)
    {
        if (tmp == null || font == null) return;
        if (!IsUsableTmpFont(font))
            return;
        tmp.font = font;
        if (font.material != null)
            tmp.fontSharedMaterial = font.material;
    }

    /// <summary>安全改字；不禁用组件（禁用会导致引导/结算 UI 整段失效）。</summary>
    public static void SafeSetText(TMP_Text tmp, string text, TMP_FontAsset preferredFont = null)
    {
        if (tmp == null) return;

        var font = preferredFont;
        if (font == null)
            font = tmp.font;
        if (font == null)
            font = GetCurrentFont();
        if (font == null)
            font = GetChineseUiFont();
        if (font == null)
            font = TMP_Settings.defaultFontAsset;

        if (font != null)
            ApplyFont(tmp, font);

        tmp.text = text ?? "";
    }

    /// <summary>仅去掉 null fallback 条目，不删可用中文字体。</summary>
    public static void SanitizeFontFallbacks(TMP_FontAsset font)
    {
        if (font == null || font.fallbackFontAssetTable == null) return;

        for (int i = font.fallbackFontAssetTable.Count - 1; i >= 0; i--)
        {
            if (font.fallbackFontAssetTable[i] == null)
                font.fallbackFontAssetTable.RemoveAt(i);
        }
    }

    /// <summary>只关 matchMaterialPreset，避免 GetFallbackMaterial 对空 MainTex NRE。绝不再改字体/禁用 TMP。</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void SanitizeGlobalTmpFallbacksOnLoad()
    {
        SanitizeGlobalTmpFallbacks();
        EnsureLanguageFontsAssigned();
    }

    public static void SanitizeGlobalTmpFallbacks()
    {
        try
        {
            DisableMatchMaterialPreset();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[LocalizationManager] Sanitize TMP: " + e.Message);
        }
    }

    /// <summary>给中文主字体挂 LiberationSans，用于 ←→↑↓ 等符号。</summary>
    public static void EnsureSymbolFallback(TMP_FontAsset primary)
    {
        if (primary == null)
            return;

        TMP_FontAsset symbolFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (symbolFont == null)
            symbolFont = TMP_Settings.defaultFontAsset;
        if (symbolFont == null || symbolFont == primary)
            return;

        if (primary.fallbackFontAssetTable == null)
            primary.fallbackFontAssetTable = new List<TMP_FontAsset>();

        if (!primary.fallbackFontAssetTable.Contains(symbolFont))
            primary.fallbackFontAssetTable.Add(symbolFont);
    }

    static void DisableMatchMaterialPreset()
    {
        try
        {
            var settingsType = typeof(TMP_Settings);
            var instanceProp = settingsType.GetProperty(
                "instance",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            object instance = instanceProp != null ? instanceProp.GetValue(null) : null;
            if (instance == null) return;

            var field = settingsType.GetField(
                "m_matchMaterialPreset",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (field != null && field.FieldType == typeof(bool))
                field.SetValue(instance, false);
        }
        catch
        {
            // ignore
        }
    }

    /// <summary>兼容旧调用：不再扫描/替换/禁用场景 TMP。</summary>
    public static void HardenAllTmpTexts()
    {
        DisableMatchMaterialPreset();
    }

    /// <summary>中文界面字体（优先普惠体 Light）。</summary>
    public static TMP_FontAsset GetChineseUiFont()
    {
        if (fontChineseUi != null)
        {
            // Resources 里的 Regular 图集不完整，套上会让中文空白
            bool regular = fontChineseUi.name != null
                && fontChineseUi.name.IndexOf("3-55-Regular", System.StringComparison.OrdinalIgnoreCase) >= 0;
            if (regular || !IsUsableTmpFont(fontChineseUi))
                fontChineseUi = null;
            else
            {
                EnsureSymbolFallback(fontChineseUi);
                return fontChineseUi;
            }
        }

        // 编辑器里 Light（Assets/Fonts）图集完整；Resources 的 Regular 图集不完整，
        // 一旦套上去所有中文会变成空白。打包后再用 Resources Regular 兜底。
        TMP_FontAsset picked = FindUsableTmpFontByNameContains("AlibabaPuHuiTi-3-45-Light");
        if (picked == null && fontChineseSimplified != null && IsUsableTmpFont(fontChineseSimplified))
            picked = fontChineseSimplified;

        if (picked == null)
        {
            var res = Resources.Load<TMP_FontAsset>(ChineseUiFontResourcePath);
            if (IsUsableTmpFont(res))
                picked = res;
        }
        if (picked == null)
        {
            var any = FindUsableTmpFontByNameContains("AlibabaPuHuiTi");
            if (any != null
                && (any.name == null
                    || any.name.IndexOf("3-55-Regular", System.StringComparison.OrdinalIgnoreCase) < 0))
                picked = any;
        }
        if (picked == null)
            picked = FindUsableTmpFontByNameContains("NotoSansSC-Medium");
        if (picked == null && fontChineseTraditional != null && IsUsableTmpFont(fontChineseTraditional))
            picked = fontChineseTraditional;

        fontChineseUi = picked;

        if (fontChineseUi != null)
            EnsureSymbolFallback(fontChineseUi);

        return fontChineseUi;
    }

    /// <summary>兼容旧调用。</summary>
    public static TMP_FontAsset GetAlibabaPuHuiTiFont() => GetChineseUiFont();

    static TMP_FontAsset FindUsableTmpFontByNameContains(string namePart)
    {
        if (string.IsNullOrEmpty(namePart)) return null;
        TMP_FontAsset soft = null;
        foreach (var f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
        {
            if (f == null || string.IsNullOrEmpty(f.name)) continue;
            if (f.name.IndexOf(" Atlas", System.StringComparison.OrdinalIgnoreCase) >= 0)
                continue;
            if (f.name.IndexOf(namePart, System.StringComparison.OrdinalIgnoreCase) < 0)
                continue;
            if (IsUsableTmpFont(f)) return f;
            if (soft == null && f.material != null)
                soft = f;
        }
        return soft;
    }

    /// <summary>优先从 Resources / 已知路径加载，避免 FindObjectsOfTypeAll 找不到未引用字体。</summary>
    static TMP_FontAsset LoadKnownTmpFont(string resourcePath, string editorAssetPath, string nameContains)
    {
        TMP_FontAsset f = null;
        if (!string.IsNullOrEmpty(resourcePath))
            f = Resources.Load<TMP_FontAsset>(resourcePath);
        if (IsUsableTmpFont(f) || (f != null && f.material != null))
            return f;

#if UNITY_EDITOR
        if (!string.IsNullOrEmpty(editorAssetPath))
        {
            f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(editorAssetPath);
            if (IsUsableTmpFont(f) || (f != null && f.material != null))
                return f;
        }
#endif
        return FindUsableTmpFontByNameContains(nameContains);
    }

    static readonly Dictionary<Language, Font> osFontCache = new Dictionary<Language, Font>();

    static void ClearOsFontCache() => osFontCache.Clear();

    /// <summary>UI.Text 用系统字体：按语言选日/韩/西里尔/中文，避免全用雅黑导致假名/谚文/俄文乱码。</summary>
    public static Font GetOsFontForLanguage(Language lang, int size = 32)
    {
        if (osFontCache.TryGetValue(lang, out var cached) && cached != null)
            return cached;

        string[] names;
        switch (lang)
        {
            case Language.Japanese:
                names = new[]
                {
                    "Yu Gothic UI", "Yu Gothic", "Meiryo UI", "Meiryo", "MS Gothic",
                    "Hiragino Sans", "Noto Sans CJK JP", "Arial Unicode MS", "Segoe UI"
                };
                break;
            case Language.Korean:
                names = new[]
                {
                    "Malgun Gothic", "Gulim", "Dotum",
                    "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial Unicode MS", "Segoe UI"
                };
                break;
            case Language.Russian:
            case Language.English:
                names = new[]
                {
                    "Segoe UI", "Arial", "Roboto", "Tahoma", "Times New Roman", "Liberation Sans"
                };
                break;
            case Language.ChineseTraditional:
                names = new[]
                {
                    "Microsoft JhengHei UI", "Microsoft JhengHei", "PingFang TC",
                    "Noto Sans CJK TC", "Arial Unicode MS", "Microsoft YaHei UI"
                };
                break;
            case Language.ChineseSimplified:
            default:
                names = new[]
                {
                    "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "PingFang SC",
                    "Noto Sans CJK SC", "Arial Unicode MS", "Segoe UI", "Arial"
                };
                break;
        }

        Font font = Font.CreateDynamicFontFromOSFont(names, size);
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        osFontCache[lang] = font;
        return font;
    }

    public static Font GetCurrentOsFont(int size = 32)
        => GetOsFontForLanguage(CurrentLanguage, size);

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
        ReloadFallbackDictionaries();

        string path = ResolveLocalizationPath(lang);
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            Debug.LogError("Localization file not found for: " + lang);
            currentLanguageTexts = new Dictionary<string, string>();
        }
        else
        {
            string json = File.ReadAllText(path, Encoding.UTF8);
            currentLanguageTexts = JsonConvert.DeserializeObject<Dictionary<string, string>>(json)
                ?? new Dictionary<string, string>();
        }

        CurrentLanguage = lang;
        PlayerPrefs.SetInt(PrefsKey, (int)lang);
        PlayerPrefs.Save();
        EnsureLanguageFontsAssigned();
        PrepareLanguageFont(lang);
        ClearOsFontCache();
        Debug.Log($"Loaded language: {lang}, keys={currentLanguageTexts.Count}, path={path}, font={(GetCurrentFont() != null ? GetCurrentFont().name : "null")}");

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

    /// <summary>强制重读 fallback JSON（新增键后无需重启）。</summary>
    public static void ReloadFallbackDictionaries()
    {
        fallbackEnglishTexts = LoadDictFile("Localization_English.json");
        fallbackChineseTexts = LoadDictFile("Localization_ChineseSimplified.json");
    }

    static Dictionary<string, string> LoadDictFile(string fileName)
    {
        string path = Path.Combine(Application.streamingAssetsPath, fileName);
        if (!File.Exists(path)) return new Dictionary<string, string>();
        try
        {
            return JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(path, Encoding.UTF8))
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

    /// <summary>把 Inspector 未绑的日/韩/俄/繁体字体从 Resources / 工程路径自动找出来。</summary>
    public static void EnsureLanguageFontsAssigned()
    {
        if (fontJapanese == null)
        {
            fontJapanese = LoadKnownTmpFont(
                "Fonts/NotoSansJP-Medium SDF",
                "Assets/Fonts/NotoSansJP-Medium SDF.asset",
                "NotoSansJP");
        }
        if (fontKorean == null)
        {
            fontKorean = LoadKnownTmpFont(
                "Fonts/NotoSansKR-Medium SDF",
                "Assets/Fonts/NotoSansKR-Medium SDF.asset",
                "NotoSansKR");
        }
        if (fontChineseTraditional == null)
        {
            fontChineseTraditional = LoadKnownTmpFont(
                "Fonts/NotoSansTC-Medium SDF",
                "Assets/Fonts/NotoSansTC-Medium SDF.asset",
                "NotoSansTC");
        }
        if (fontRussian == null)
        {
            fontRussian = LoadKnownTmpFont(
                "Fonts/Roboto_Condensed-Medium SDF",
                "Assets/Fonts/Roboto_Condensed-Medium SDF.asset",
                "Roboto_Condensed")
                ?? LoadKnownTmpFont(null, "Assets/Fonts/test/Roboto-VariableFont_wdth,wght SDF.asset", "Roboto")
                ?? FindUsableTmpFontByNameContains("LiberationSans");
        }
        if (fontEnglish == null)
        {
            fontEnglish = FindUsableTmpFontByNameContains("LiberationSans")
                ?? fontRussian
                ?? FindUsableTmpFontByNameContains("Roboto")
                ?? TMP_Settings.defaultFontAsset;
        }
    }

    static readonly Dictionary<Language, TMP_FontAsset> runtimeLanguageFonts = new Dictionary<Language, TMP_FontAsset>();
    static readonly Dictionary<Language, string> locCharCache = new Dictionary<Language, string>();
    const string LatinAscii =
        " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~";

    /// <summary>
    /// 日/韩/繁中 SDF 图集只烤了约 100 字，1024 图集已满且未开 multi-atlas，缺字会显示方框。
    /// 从源 TTF 建运行时动态字体，并预热当前语言 JSON 里的全部字符。
    /// </summary>
    static void PrepareLanguageFont(Language lang)
    {
        TMP_FontAsset baked = GetAssignedFont(lang);
        if (baked == null) return;

        if (!NeedsRuntimeGlyphRebuild(lang))
        {
            TryAddChars(baked, CollectCharsForLanguage(lang));
            return;
        }

        TMP_FontAsset ready = GetOrCreateRuntimeFont(lang, baked);
        if (ready != null)
            SetAssignedFont(lang, ready);
    }

    static bool NeedsRuntimeGlyphRebuild(Language lang)
    {
        return lang == Language.Japanese
            || lang == Language.Korean
            || lang == Language.ChineseTraditional;
    }

    static TMP_FontAsset GetAssignedFont(Language lang)
    {
        switch (lang)
        {
            case Language.Japanese: return fontJapanese;
            case Language.Korean: return fontKorean;
            case Language.ChineseTraditional: return fontChineseTraditional;
            case Language.Russian: return fontRussian;
            case Language.English: return fontEnglish;
            default: return GetChineseUiFont();
        }
    }

    static void SetAssignedFont(Language lang, TMP_FontAsset font)
    {
        if (font == null) return;
        switch (lang)
        {
            case Language.Japanese: fontJapanese = font; break;
            case Language.Korean: fontKorean = font; break;
            case Language.ChineseTraditional: fontChineseTraditional = font; break;
            case Language.Russian: fontRussian = font; break;
            case Language.English: fontEnglish = font; break;
        }
    }

    static TMP_FontAsset GetOrCreateRuntimeFont(Language lang, TMP_FontAsset baked)
    {
        if (runtimeLanguageFonts.TryGetValue(lang, out var cached) && cached != null)
        {
            TryAddChars(cached, CollectCharsForLanguage(lang));
            return cached;
        }

        Font src = baked != null ? baked.sourceFontFile : null;
        TMP_FontAsset created = null;
        if (src != null)
        {
            try
            {
                created = TMP_FontAsset.CreateFontAsset(
                    src, 72, 5, GlyphRenderMode.SDFAA, 2048, 2048,
                    AtlasPopulationMode.Dynamic);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[LocalizationManager] CreateFontAsset: " + e.Message);
            }
        }

        if (created == null)
        {
            if (baked != null)
            {
                baked.isMultiAtlasTexturesEnabled = true;
                TryAddChars(baked, CollectCharsForLanguage(lang));
            }
            return baked;
        }

        created.name = (baked != null ? baked.name : lang.ToString()) + "_Runtime";
        TryAddChars(created, CollectCharsForLanguage(lang));
        runtimeLanguageFonts[lang] = created;
        return created;
    }

    static void TryAddChars(TMP_FontAsset font, string chars)
    {
        if (font == null || string.IsNullOrEmpty(chars)) return;
        if (font.atlasPopulationMode != AtlasPopulationMode.Dynamic) return;
        try
        {
            font.isMultiAtlasTexturesEnabled = true;
            font.TryAddCharacters(chars);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[LocalizationManager] TryAddCharacters: " + e.Message);
        }
    }

    static string CollectCharsForLanguage(Language lang)
    {
        if (locCharCache.TryGetValue(lang, out var cached) && !string.IsNullOrEmpty(cached))
        {
            if (lang == CurrentLanguage)
                return MergeUnique(cached, CollectFromLoadedDicts());
            return cached;
        }

        var set = new HashSet<char>();
        AddString(set, LatinAscii);
        AddDict(set, LoadDictFile(LocFileName(lang)));
        if (lang == Language.ChineseTraditional)
            AddDict(set, LoadDictFile("Localization_ChineseTraditional.json.json"));
        if (lang == CurrentLanguage)
            AddString(set, CollectFromLoadedDicts());

        var sb = new StringBuilder(set.Count);
        foreach (var c in set)
            sb.Append(c);
        string result = sb.ToString();
        locCharCache[lang] = result;
        return result;
    }

    static string CollectFromLoadedDicts()
    {
        var set = new HashSet<char>();
        AddDict(set, currentLanguageTexts);
        EnsureFallbackDictionaries();
        AddDict(set, fallbackEnglishTexts);
        AddDict(set, fallbackChineseTexts);
        var sb = new StringBuilder(set.Count);
        foreach (var c in set)
            sb.Append(c);
        return sb.ToString();
    }

    static string MergeUnique(string a, string b)
    {
        var set = new HashSet<char>();
        AddString(set, a);
        AddString(set, b);
        var sb = new StringBuilder(set.Count);
        foreach (var c in set)
            sb.Append(c);
        return sb.ToString();
    }

    static void AddDict(HashSet<char> set, Dictionary<string, string> dict)
    {
        if (set == null || dict == null) return;
        foreach (var kv in dict)
            AddString(set, kv.Value);
    }

    static void AddString(HashSet<char> set, string s)
    {
        if (set == null || string.IsNullOrEmpty(s)) return;
        for (int i = 0; i < s.Length; i++)
            set.Add(s[i]);
    }

    static string LocFileName(Language lang)
    {
        switch (lang)
        {
            case Language.ChineseTraditional: return "Localization_ChineseTraditional.json";
            case Language.ChineseSimplified: return "Localization_ChineseSimplified.json";
            case Language.Japanese: return "Localization_Japanese.json";
            case Language.Korean: return "Localization_Korean.json";
            case Language.Russian: return "Localization_Russian.json";
            default: return "Localization_English.json";
        }
    }

    /// <summary>指定语言应使用的 TMP 字体（用于语言列表预览等）。</summary>
    public static TMP_FontAsset GetFontForLanguage(Language lang)
    {
        EnsureLanguageFontsAssigned();
        PrepareLanguageFont(lang);
        switch (lang)
        {
            case Language.ChineseSimplified:
                return GetChineseUiFont() ?? TMP_Settings.defaultFontAsset;
            case Language.ChineseTraditional:
                return fontChineseTraditional
                    ?? LoadKnownTmpFont(
                        "Fonts/NotoSansTC-Medium SDF",
                        "Assets/Fonts/NotoSansTC-Medium SDF.asset",
                        "NotoSansTC")
                    ?? GetChineseUiFont()
                    ?? TMP_Settings.defaultFontAsset;
            case Language.Japanese:
                return fontJapanese
                    ?? LoadKnownTmpFont(
                        "Fonts/NotoSansJP-Medium SDF",
                        "Assets/Fonts/NotoSansJP-Medium SDF.asset",
                        "NotoSansJP")
                    ?? TMP_Settings.defaultFontAsset;
            case Language.Korean:
                return fontKorean
                    ?? LoadKnownTmpFont(
                        "Fonts/NotoSansKR-Medium SDF",
                        "Assets/Fonts/NotoSansKR-Medium SDF.asset",
                        "NotoSansKR")
                    ?? TMP_Settings.defaultFontAsset;
            case Language.Russian:
                return fontRussian
                    ?? LoadKnownTmpFont(
                        "Fonts/Roboto_Condensed-Medium SDF",
                        "Assets/Fonts/Roboto_Condensed-Medium SDF.asset",
                        "Roboto")
                    ?? FindUsableTmpFontByNameContains("LiberationSans")
                    ?? fontEnglish
                    ?? TMP_Settings.defaultFontAsset;
            case Language.English:
            default:
                return fontEnglish
                    ?? FindUsableTmpFontByNameContains("LiberationSans")
                    ?? TMP_Settings.defaultFontAsset;
        }
    }

    /// <summary>当前语言对应的 TMP 字体。</summary>
    public static TMP_FontAsset GetCurrentFont()
    {
        return GetFontForLanguage(CurrentLanguage);
    }
}
