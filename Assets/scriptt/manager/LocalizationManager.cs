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

    public static void LoadLanguage(Language lang)
    {
        string fileName = $"Localization_{lang}.json";
        string path = Path.Combine(Application.streamingAssetsPath, fileName);

        if (!File.Exists(path))
        {
            Debug.LogError("Localization file not found: " + path);
            return;
        }

        string json = File.ReadAllText(path);

        // 每个文件只包含该语言的 key-value 字典
        currentLanguageTexts = JsonConvert.DeserializeObject<Dictionary<string, string>>(json);

        CurrentLanguage = lang;
        PlayerPrefs.SetInt(PrefsKey, (int)lang);
        PlayerPrefs.Save();
        Debug.Log("Loaded language: " + lang);

        OnLanguageChanged?.Invoke();  // 事件广播
    }
    public static string GetText(string key, params object[] args)
    {
        if (currentLanguageTexts.TryGetValue(key, out string template))
        {
            return string.Format(template, args);
        }
        return key;
    }

    /// <summary>当前语言对应的 TMP 字体（可能为 null，调用方需兜底）。</summary>
    public static TMP_FontAsset GetCurrentFont()
    {
        switch (CurrentLanguage)
        {
            case Language.ChineseSimplified:
                return fontChineseSimplified;
            case Language.ChineseTraditional:
                return fontChineseTraditional;
            case Language.Japanese:
                return fontJapanese;
            case Language.Korean:
                return fontKorean;
            case Language.Russian:
                return fontRussian;
            case Language.English:
            default:
                return fontEnglish;
        }
    }
}
