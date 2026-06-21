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
    public static Language CurrentLanguage = Language.English;
    private static Dictionary<string, string> currentLanguageTexts = new Dictionary<string, string>();

    public static event System.Action OnLanguageChanged;

    public static TMP_FontAsset fontEnglish;
    public static TMP_FontAsset fontChineseSimplified;
    public static TMP_FontAsset fontChineseTraditional;
    public static TMP_FontAsset fontJapanese;
    public static TMP_FontAsset fontKorean;
    public static TMP_FontAsset fontRussian;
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
}
