using UnityEngine;
using TMPro;

public class LocalizedButtonText : MonoBehaviour
{
    public string localizationKey;

    private TextMeshProUGUI textComponent;

    private void OnEnable()
    {
        // 找到子节点 TextMeshProUGUI
        textComponent = GetComponentInChildren<TextMeshProUGUI>(true);
        LocalizationManager.OnLanguageChanged += UpdateText;
        UpdateText();
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= UpdateText;
    }

    public void RefreshText()
    {
        if (textComponent == null)
            textComponent = GetComponentInChildren<TextMeshProUGUI>(true);
        UpdateText();
    }

    private void UpdateText()
    {
        if (textComponent == null)
            textComponent = GetComponentInChildren<TextMeshProUGUI>(true);
        if (textComponent == null)
            return;

        string text = LocalizationManager.GetText(localizationKey);
        TMP_FontAsset font = LocalizationManager.GetCurrentFont();
        if (font == null)
            font = LocalizationManager.GetChineseUiFont();
        LocalizationManager.SafeSetText(textComponent, text, font);
    }
}
