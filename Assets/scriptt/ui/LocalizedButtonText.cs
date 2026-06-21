using UnityEngine;
using TMPro;

public class LocalizedButtonText : MonoBehaviour
{
    public string localizationKey;

    private TextMeshProUGUI textComponent;

    private void OnEnable()
    {
        // 找到子节点 TextMeshProUGUI
        textComponent = GetComponentInChildren<TextMeshProUGUI>();
        LocalizationManager.OnLanguageChanged += UpdateText;
        UpdateText();
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= UpdateText;
    }

    private void UpdateText()
    {
        if (textComponent != null)
        {
            // 切换文本内容
            textComponent.text = LocalizationManager.GetText(localizationKey);

            // 切换对应字体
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
}
