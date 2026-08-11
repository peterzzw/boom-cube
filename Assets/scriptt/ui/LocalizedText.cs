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

    /// <summary>改 localizationKey 后立刻刷新（不依赖重新 Enable）。</summary>
    public void RefreshText()
    {
        if (textComponent == null)
            textComponent = GetComponent<TextMeshProUGUI>();
        UpdateText();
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

        // 中文：普惠体 Light；其它语言用对应字体
        TMP_FontAsset font = LocalizationManager.GetCurrentFont();
        if (font == null)
            font = LocalizationManager.GetChineseUiFont();
        LocalizationManager.ApplyFont(textComponent, font);
    }
}
