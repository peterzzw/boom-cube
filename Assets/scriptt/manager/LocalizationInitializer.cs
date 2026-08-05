using UnityEngine;
using TMPro;

public class LocalizationInitializer : MonoBehaviour
{
    public TMP_FontAsset fontEnglish;
    public TMP_FontAsset fontChineseSimplified;
    public TMP_FontAsset fontChineseTraditional;
    public TMP_FontAsset fontJapanese;
    public TMP_FontAsset fontKorean;
    public TMP_FontAsset fontRussian;

    private void Awake()
    {
        LocalizationManager.fontEnglish = fontEnglish;
        LocalizationManager.fontChineseSimplified = fontChineseSimplified;
        LocalizationManager.fontChineseTraditional = fontChineseTraditional;
        LocalizationManager.fontJapanese = fontJapanese;
        LocalizationManager.fontKorean = fontKorean;
        LocalizationManager.fontRussian = fontRussian;

        LocalizationManager.SanitizeFontFallbacks(fontEnglish);
        LocalizationManager.SanitizeFontFallbacks(fontChineseSimplified);
        LocalizationManager.SanitizeFontFallbacks(fontChineseTraditional);
        LocalizationManager.SanitizeFontFallbacks(fontJapanese);
        LocalizationManager.SanitizeFontFallbacks(fontKorean);
        LocalizationManager.SanitizeFontFallbacks(fontRussian);
        LocalizationManager.SanitizeGlobalTmpFallbacks();
    }
}
