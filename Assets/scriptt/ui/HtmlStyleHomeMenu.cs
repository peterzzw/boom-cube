using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using DG.Tweening;

/// <summary>
/// 把开场 / 主菜单改成 demo/index.html 同款视觉：黑底、青绿标题、黄字选中、两侧 3D 方块。
/// 运行时改样式与新增装饰，不改已有节点的 AnchoredPosition。
/// </summary>
public class HtmlStyleHomeMenu : MonoBehaviour
{
    public static HtmlStyleHomeMenu Instance { get; private set; }

    static readonly Color BoomCyan = new Color(0f, 0.941f, 1f, 1f);
    static readonly Color CubeGreen = new Color(0f, 0.867f, 0.093f, 1f);
    static readonly Color SelectedYellow = new Color(1f, 0.922f, 0.016f, 1f);
    static readonly Color HintGray = new Color(1f, 1f, 1f, 0.35f);

    bool styledInit;
    bool styledMain;
    TextMeshProUGUI hintText;
    HomeMenuCubeField cubeField;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("HtmlStyleHomeMenu");
        DontDestroyOnLoad(go);
        go.AddComponent<HtmlStyleHomeMenu>();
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

    void Start()
    {
        ApplyInitStyle();
        // main 可能稍后才显示，先尝试一次
        ApplyMainStyle();
        EnsureCubeField();
        SyncCubeFieldVisibility();
    }

    void Update()
    {
        // 面板开关时同步方块氛围
        SyncCubeFieldVisibility();
    }

    public void OnMainPanelShown()
    {
        ApplyMainStyle();
        EnsureCubeField();
        if (cubeField != null)
            cubeField.SetActive(true);
        FadeInHint();
    }

    public void OnInitStarted()
    {
        ApplyInitStyle();
        EnsureCubeField();
        if (cubeField != null)
            cubeField.SetActive(true);
    }

    void EnsureCubeField()
    {
        if (cubeField != null) return;
        var go = new GameObject("HomeMenuCubeField");
        cubeField = go.AddComponent<HomeMenuCubeField>();
    }

    void SyncCubeFieldVisibility()
    {
        if (cubeField == null || UIManager.Instance == null) return;
        bool show = IsPanelActive("init") || IsPanelActive("main");
        // 进关后 ready/no 等面板出现时关掉
        if (IsPanelActive("ready") || IsGameplayLike())
            show = false;
        cubeField.SetActive(show);
    }

    bool IsGameplayLike()
    {
        // main/init 都不在时视为离开首页
        return !IsPanelActive("main") && !IsPanelActive("init");
    }

    bool IsPanelActive(string key)
    {
        var panel = UIManager.Instance != null ? UIManager.Instance.GetPanel(key) : null;
        return panel != null && panel.activeInHierarchy;
    }

    void ApplyInitStyle()
    {
        if (styledInit) return;
        var init = UIManager.Instance != null ? UIManager.Instance.GetPanel("init") : null;
        if (init == null) return;

        var img = init.GetComponent<Image>();
        if (img != null)
            img.color = Color.black;

        var tmps = init.GetComponentsInChildren<TextMeshProUGUI>(true);
        foreach (var tmp in tmps)
        {
            string t = (tmp.text ?? "").Trim();
            if (t.StartsWith("BOOM"))
            {
                tmp.color = BoomCyan;
                tmp.fontSize = Mathf.Max(tmp.fontSize, 110f);
                tmp.fontStyle = FontStyles.Bold;
                tmp.characterSpacing = 8f;
                tmp.enableWordWrapping = false;
            }
            else if (t.StartsWith("CUBE"))
            {
                tmp.color = CubeGreen;
                tmp.fontSize = Mathf.Max(tmp.fontSize, 110f);
                tmp.fontStyle = FontStyles.Bold;
                tmp.characterSpacing = 8f;
                tmp.enableWordWrapping = false;
            }
        }

        styledInit = true;
    }

    void ApplyMainStyle()
    {
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main == null) return;

        var bg = main.GetComponent<Image>();
        if (bg != null)
        {
            // 半透明黑，透出后方 3D 方块
            bg.color = new Color(0f, 0f, 0f, 0.72f);
            bg.raycastTarget = true;
        }

        // Logo：只调透明度/显示，不改 Transform
        foreach (Transform child in main.transform)
        {
            if (child.name == "Image")
            {
                var logo = child.GetComponent<Image>();
                if (logo != null)
                    logo.color = Color.white;
            }
        }

        var buttons = main.GetComponentsInChildren<Button>(true);
        foreach (var btn in buttons)
        {
            StyleMenuButton(btn);
        }

        EnsureHint(main.transform as RectTransform);
        styledMain = true;
    }

    void StyleMenuButton(Button btn)
    {
        // 透明底，突出文字
        var img = btn.GetComponent<Image>();
        if (img != null)
        {
            var c = img.color;
            c.a = 0f;
            img.color = c;
        }

        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = SelectedYellow;
        colors.selectedColor = SelectedYellow;
        colors.pressedColor = new Color(0.9f, 0.82f, 0.1f, 1f);
        colors.fadeDuration = 0.08f;
        btn.colors = colors;

        var tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
        {
            tmp.fontStyle = FontStyles.Bold | FontStyles.Italic;
            tmp.fontSize = Mathf.Max(tmp.fontSize, 42f);
            tmp.characterSpacing = 12f;
            tmp.alignment = TextAlignmentOptions.Center;
            if (tmp.color.a < 0.5f || tmp.color == Color.black)
                tmp.color = Color.white;

            var startBu = btn.GetComponent<StartBu>();
            if (startBu != null)
            {
                startBu.selectedColor = SelectedYellow;
                startBu.normalColor = Color.white;
                if (startBu.textElement == null)
                    startBu.textElement = tmp;
            }

            if (btn.GetComponent<HtmlMenuButtonVisual>() == null)
            {
                var vis = btn.gameObject.AddComponent<HtmlMenuButtonVisual>();
                vis.Bind(tmp, SelectedYellow, Color.white);
            }
        }
    }

    void EnsureHint(RectTransform mainRt)
    {
        if (hintText != null || mainRt == null) return;

        var go = new GameObject("HtmlHint", typeof(RectTransform));
        go.transform.SetParent(mainRt, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 36f);
        rt.sizeDelta = new Vector2(600f, 40f);

        hintText = go.AddComponent<TextMeshProUGUI>();
        hintText.text = "↑↓ 选择 · Enter 确认";
        hintText.fontSize = 22f;
        hintText.color = HintGray;
        hintText.alignment = TextAlignmentOptions.Center;
        hintText.characterSpacing = 10f;
        hintText.raycastTarget = false;

        // 复用场景里已有字体
        var anyTmp = mainRt.GetComponentInChildren<TextMeshProUGUI>(true);
        if (anyTmp != null && anyTmp.font != null)
            hintText.font = anyTmp.font;

        hintText.alpha = 0f;
    }

    void FadeInHint()
    {
        if (hintText == null) return;
        hintText.DOFade(HintGray.a, 0.5f).SetDelay(0.15f);
    }
}

/// <summary>菜单按钮选中/悬停：文字变黄并轻微放大，对齐 HTML。</summary>
public class HtmlMenuButtonVisual : MonoBehaviour,
    ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
{
    TextMeshProUGUI label;
    Color selected;
    Color normal;
    Vector3 baseScale = Vector3.one;
    bool hovering;
    bool selectedNow;

    public void Bind(TextMeshProUGUI tmp, Color selectedColor, Color normalColor)
    {
        label = tmp;
        selected = selectedColor;
        normal = normalColor;
        baseScale = transform.localScale;
        Apply(false);
    }

    public void OnSelect(BaseEventData eventData)
    {
        selectedNow = true;
        Apply(true);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        selectedNow = false;
        Apply(hovering);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovering = true;
        Apply(true);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovering = false;
        Apply(selectedNow);
    }

    void Apply(bool on)
    {
        if (label != null)
        {
            label.color = on ? selected : normal;
            label.fontStyle = FontStyles.Bold | FontStyles.Italic;
        }
        transform.DOKill();
        transform.DOScale(on ? baseScale * 1.04f : baseScale, 0.12f).SetEase(Ease.OutQuad);
    }
}
