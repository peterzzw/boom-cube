using UnityEngine;
using UnityEngine.EventSystems;

public class CursorManager : MonoBehaviour
{
    private bool isKeyboardMode = false;
    public GameObject panel;
    void Update()
    {
        if (HouseSupplyUi.IsOpen)
            return;
        if (SkillUseOverlayUi.IsOpen)
            return;
        if (Chapter2UpgradeUi.IsOpen)
            return;
        if (InGameKeyBindPopupUi.IsOpen)
            return;
        if (Level5ExpertDemoUi.IsOpen)
            return;
        if (DemoExperienceEndUi.IsVisible)
            return;
        if (PauseMenuUi.IsOpen)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
                PauseMenuUi.HandleEscape();
            return;
        }
        // Tab键进入键盘导航模式
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            if(panel.activeSelf){
                return;
            }
            isKeyboardMode = true;
            Cursor.visible = false;
        }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (PauseMenuUi.CanOpen())
                PauseMenuUi.Show();
        }
        // 鼠标移动时退出键盘导航模式
        if (Input.GetAxis("Mouse X") != 0 || Input.GetAxis("Mouse Y") != 0)
        {
            if (isKeyboardMode)
            {
                isKeyboardMode = false;
                Cursor.visible = true;

                // 取消当前选中，回到鼠标Hover模式
                EventSystem.current.SetSelectedGameObject(null);
            }
        }
    }
}
