using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 面板内按钮键盘导航：↑↓←→ / Tab 切换，Enter/空格确认。
/// 注意：主菜单关闭 sendNavigationEvents，避免与 InputModule 重复提交点错按钮。
/// </summary>
public class ButtonTabNavigator : MonoBehaviour
{
    public static ButtonTabNavigator Instance;

    private List<Button> currentButtons = new List<Button>();
    private int selectedIndex = -1;
    private bool isNavigating;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        EnsureExists();
    }

    public static ButtonTabNavigator EnsureExists()
    {
        if (Instance != null) return Instance;
        var existing = Object.FindObjectOfType<ButtonTabNavigator>();
        if (existing != null)
        {
            Instance = existing;
            return Instance;
        }
        var go = new GameObject("ButtonTabNavigator");
        Object.DontDestroyOnLoad(go);
        Instance = go.AddComponent<ButtonTabNavigator>();
        return Instance;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Update()
    {
        if (currentButtons.Count == 0) return;
        if (EventSystem.current == null) return;

        if (!PauseMenuUi.IsOpen)
        {
            // 关卡选择页自己处理键盘
            if (HtmlStyleLevelSelect.Instance != null && HtmlStyleLevelSelect.Instance.IsOpen)
                return;
            if (SkillUseOverlayUi.IsOpen)
                return;
            // 选技能主界面自己走格子导航；确认/空槽等子弹窗交给这里
            if (SkillPickPageUi.IsVisible && !SkillPickPageUi.HasDialog)
                return;
            if (Level2ClearHintUi.IsVisible)
                return;
            if (Level2KeysIntroUi.IsBlocking)
                return;
            if (Level2StageReveal.IsBlocking)
                return;
            if (Level3RotateUnlock.IsBlocking)
                return;
            if (InGameKeyBindPopupUi.IsOpen)
                return;
            if (Level5ExpertDemoUi.IsOpen)
                return;
            if (Chapter2GoldRecycleIntroUi.IsVisible)
                return;
            if (Chapter3IntroUi.IsVisible)
                return;
            if (DemoExperienceEndUi.IsVisible)
                return;
            if (Chapter2UpgradeUi.IsOpen)
                return;
        }

        // 同步鼠标点选到索引
        GameObject selectedObj = EventSystem.current.currentSelectedGameObject;
        if (selectedObj != null && !isNavigating)
        {
            var btn = selectedObj.GetComponent<Button>();
            if (btn != null)
            {
                int idx = currentButtons.IndexOf(btn);
                if (idx >= 0) selectedIndex = idx;
            }
        }

        if (Input.GetKeyDown(KeyCode.Tab))
        {
            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            MoveSelection(shift ? -1 : 1);
            return;
        }

        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.RightArrow))
        {
            MoveSelection(1);
            return;
        }

        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.LeftArrow))
        {
            MoveSelection(-1);
            return;
        }

        if (Input.GetKeyDown(KeyCode.Return)
            || Input.GetKeyDown(KeyCode.KeypadEnter)
            || Input.GetKeyDown(KeyCode.Space))
        {
            ActivateSelected();
        }
    }

    void MoveSelection(int delta)
    {
        if (currentButtons.Count == 0) return;
        isNavigating = true;

        if (selectedIndex < 0)
            selectedIndex = delta > 0 ? 0 : currentButtons.Count - 1;
        else
            selectedIndex = (selectedIndex + delta + currentButtons.Count) % currentButtons.Count;

        int guard = currentButtons.Count;
        bool found = false;
        while (guard-- > 0)
        {
            var b = currentButtons[selectedIndex];
            if (b != null && b.gameObject.activeInHierarchy && b.interactable)
            {
                found = true;
                break;
            }
            selectedIndex = (selectedIndex + (delta >= 0 ? 1 : -1) + currentButtons.Count) % currentButtons.Count;
        }

        if (found)
            SetSelectedButton(currentButtons[selectedIndex]);
        isNavigating = false;
    }

    void ActivateSelected()
    {
        if (currentButtons.Count == 0) return;
        if (selectedIndex < 0 || selectedIndex >= currentButtons.Count)
            MoveSelection(1);
        if (selectedIndex < 0 || selectedIndex >= currentButtons.Count) return;
        var button = currentButtons[selectedIndex];
        if (button == null || !button.interactable || !button.gameObject.activeInHierarchy)
            return;

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(button.gameObject);

        button.onClick.Invoke();
    }

    static string DescribeButton(Button button)
    {
        if (button == null) return "null";
        var loc = button.GetComponentInChildren<LocalizedButtonText>(true);
        if (loc != null && !string.IsNullOrEmpty(loc.localizationKey))
            return loc.localizationKey;
        var tmp = button.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
        if (tmp != null) return tmp.text;
        return button.gameObject.name;
    }

    void SetSelectedButton(Button button, bool playFocusSfx = true)
    {
        if (button == null || EventSystem.current == null) return;
        if (playFocusSfx && MusicManager.Instance != null)
            MusicManager.Instance.ButtonHoverMusic();
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    public void OnPanelOpened(List<Button> buttons)
    {
        currentButtons = buttons ?? new List<Button>();
        selectedIndex = -1;
        isNavigating = false;

        if (currentButtons.Count == 0)
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
            return;
        }

        for (int i = 0; i < currentButtons.Count; i++)
        {
            var b = currentButtons[i];
            if (b != null && b.gameObject.activeInHierarchy && b.interactable)
            {
                selectedIndex = i;
                // 面板刚打开时的默认选中：不要播焦点音
                SetSelectedButton(b, playFocusSfx: false);
                return;
            }
        }
    }

    public static void Bind(params Button[] buttons)
    {
        EnsureExists().OnPanelOpened(buttons != null ? new List<Button>(buttons) : new List<Button>());
    }

    public static void Bind(List<Button> buttons)
    {
        EnsureExists().OnPanelOpened(buttons);
    }

    public static void Clear()
    {
        if (Instance != null)
            Instance.OnPanelOpened(new List<Button>());
    }
}
