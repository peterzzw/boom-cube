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
        

        // 根据语言设置字体
        switch (LocalizationManager.CurrentLanguage)
        {
            case Language.ChineseSimplified:
                if (LocalizationManager.fontChineseSimplified != null)
                    textComponent.font = LocalizationManager.fontChineseSimplified;
                break;

            case Language.Japanese:
                if (LocalizationManager.fontJapanese != null)
                    textComponent.font = LocalizationManager.fontJapanese;
                break;

            case Language.Korean:
                if (LocalizationManager.fontKorean != null)
                    textComponent.font = LocalizationManager.fontKorean;
                break;

            case Language.Russian:
                if (LocalizationManager.fontRussian != null)
                    textComponent.font = LocalizationManager.fontRussian;
                break;

            case Language.English:
            default:
                if (LocalizationManager.fontEnglish != null)
                    textComponent.font = LocalizationManager.fontEnglish;
                break;
        }
    }
}
