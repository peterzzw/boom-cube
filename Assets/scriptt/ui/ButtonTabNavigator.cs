using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ButtonTabNavigator : MonoBehaviour
{
    public static ButtonTabNavigator Instance;

    private List<Button> currentButtons = new List<Button>();
    private int selectedIndex = -1;
    private bool isNavigating = false;

    void Awake()
    {
        Instance = this;
    }

    void Update()
    {
        if (currentButtons.Count == 0) return;

        // 鼠标悬停检测
        GameObject hoveredObj = EventSystem.current.currentSelectedGameObject;
        if (hoveredObj != null && hoveredObj.GetComponent<Button>() != null && !isNavigating)
        {
            
            selectedIndex = currentButtons.IndexOf(hoveredObj.GetComponent<Button>());
            return;
        }

        // Tab键切换
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            isNavigating = true;

            bool shiftPressed = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

            if (shiftPressed)
                selectedIndex = (selectedIndex - 1 + currentButtons.Count) % currentButtons.Count;
            else
                selectedIndex = (selectedIndex + 1) % currentButtons.Count;

            SetSelectedButton(currentButtons[selectedIndex]);
        }
    }

    private void SetSelectedButton(Button button)
    {
        MusicManager.Instance.ButtonChioseMusic();
        EventSystem.current.SetSelectedGameObject(null);  // 清空
        EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    public void OnPanelOpened(List<Button> buttons)
    {
        currentButtons = buttons;
        selectedIndex = -1;

        if (currentButtons.Count == 1)
        {
            selectedIndex = 0;
            SetSelectedButton(currentButtons[0]);
        }
    }
}
