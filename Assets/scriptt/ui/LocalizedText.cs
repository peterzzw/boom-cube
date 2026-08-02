using UnityEngine;
using TMPro;

public class LocalizedText : MonoBehaviour
{
    [Tooltip("本地化Key，用于获取不同语言的翻译文本")]
    public string localizationKey;

    private TextMeshProUGUI textComponent;

    private void OnEnable()
    {
        textComponent = GetComponent<TextMeshProUGUI>();
        LocalizationManager.OnLanguageChanged += UpdateText;
        UpdateText();
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= UpdateText;
    }

    private void UpdateText()
    {
        if (textComponent == null)
        {
            Debug.LogWarning($"[{name}] 上找不到 TextMeshProUGUI 组件！");
            return;
        }

        // 获取翻译后的文本
        if(localizationKey!=""){
            textComponent.text = LocalizationManager.GetText(localizationKey);
        }
        

        // 根据语言设置字体（必须同步材质，否则 TMP fallback 会 NRE）
        TMP_FontAsset font = null;
        switch (LocalizationManager.CurrentLanguage)
        {
            case Language.ChineseSimplified:
                font = LocalizationManager.fontChineseSimplified;
                break;

            case Language.Japanese:
                font = LocalizationManager.fontJapanese;
                break;

            case Language.Korean:
                font = LocalizationManager.fontKorean;
                break;

            case Language.Russian:
                font = LocalizationManager.fontRussian;
                break;

            case Language.English:
            default:
                font = LocalizationManager.fontEnglish;
                break;
        }

        if (font != null)
        {
            textComponent.font = font;
            if (font.material != null)
                textComponent.fontSharedMaterial = font.material;
        }
    }
}
