using UnityEngine;
using UnityEngine.UI;

public class LanguageSwitchButton : MonoBehaviour
{
    public Language targetLanguage;
    
    private void Start()
    {
        GetComponent<Button>().onClick.AddListener(OnButtonClick);
    }

    private void OnButtonClick()
    {
        LocalizationManager.LoadLanguage(targetLanguage);
    }
}
