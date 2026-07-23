using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class StartBu : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
{
    public TextMeshProUGUI textElement;
    public Color selectedColor = new Color(1f, 0.922f, 0.016f, 1f);
    public Color normalColor = Color.white;
    public GameObject overlayPanel;
    public GameObject goNextPanel;

    void Start()
    {
        if (textElement == null)
            textElement = GetComponentInChildren<TextMeshProUGUI>(true);
        ApplyColor(false);
    }

    public void OnButtonClick()
    {
        UIManager.Instance.ShowOnly("ready");
        Debug.Log("按钮被点击了！");
    }

    public void ShowOverlay()
    {
        if (overlayPanel != null)
            overlayPanel.SetActive(true);
    }

    public void HideOverlay()
    {
        if (overlayPanel != null)
            overlayPanel.SetActive(false);
    }

    public void OnSelect(BaseEventData eventData) => ApplyColor(true);
    public void OnDeselect(BaseEventData eventData) => ApplyColor(false);
    public void OnPointerEnter(PointerEventData eventData) => ApplyColor(true);
    public void OnPointerExit(PointerEventData eventData)
    {
        bool selected = EventSystem.current != null &&
                        EventSystem.current.currentSelectedGameObject == gameObject;
        ApplyColor(selected);
    }

    void ApplyColor(bool on)
    {
        if (textElement != null)
            textElement.color = on ? selectedColor : normalColor;
    }
}
