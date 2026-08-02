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

            // 切换对应字体（同步材质，避免 TMP fallback NRE）
            TMP_FontAsset font = LocalizationManager.GetCurrentFont();
            if (font != null)
            {
                textComponent.font = font;
                if (font.material != null)
                    textComponent.fontSharedMaterial = font.material;
            }
        }
    }
}
