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

    static readonly Color BoomCyan = new Color(0f, 0.94f, 1f, 1f);
    static readonly Color CubeGreen = new Color(0.15f, 1f, 0.35f, 1f);
    static readonly Color SelectedYellow = new Color(1f, 0.922f, 0.016f, 1f);

    bool styledInit;
    bool styledMain;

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
        ApplyMainStyle();
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main != null && main.activeInHierarchy)
            OnMainPanelShown();
    }

    public void OnMainPanelShown()
    {
        ApplyMainStyle();
        // 关闭 Unity 自动导航/Submit，只走 ButtonTabNavigator，避免 Enter 点到「开始游戏」
        if (EventSystem.current != null)
            EventSystem.current.sendNavigationEvents = false;
        SetMainMenuButtonsInteractableSafe(true);
        RegisterKeyboardNav();
    }

    static void SetMainMenuButtonsInteractableSafe(bool on)
    {
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main == null) return;
        foreach (var btn in main.GetComponentsInChildren<Button>(true))
        {
            if (btn != null) btn.interactable = on;
        }
    }

    void RegisterKeyboardNav()
    {
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main == null) return;

        var buttons = CollectMainMenuButtons(main.transform);
        var nav = ButtonTabNavigator.EnsureExists();
        if (nav != null)
            nav.OnPanelOpened(buttons);
    }

    // 固定菜单顺序，不依赖世界坐标（避免选「选择关卡」却触发「开始游戏」）
    static readonly string[] MainMenuKeyOrder =
    {
        "Button_StartGame",
        "Button_LevelSelect",
        "Button_Tutorial",
        "Button_Settings",
        "Button_PracticeMode",
        "Button_GuidedMode",
        "Button_ExitGame",
    };

    static List<Button> CollectMainMenuButtons(Transform main)
    {
        var list = new List<Button>();
        if (main == null) return list;

        // includeInactive：面板刚激活时个别子节点可能尚未 activeInHierarchy
        foreach (var btn in main.GetComponentsInChildren<Button>(true))
        {
            if (btn == null) continue;
            string n = btn.gameObject.name;
            if (n.Contains("HtmlSolid") || n.Contains("HtmlWorld") || n.Contains("HtmlCube"))
                continue;

            var loc = btn.GetComponentInChildren<LocalizedButtonText>(true);
            if (loc == null || string.IsNullOrEmpty(loc.localizationKey))
                continue;
            if (!loc.localizationKey.StartsWith("Button_"))
                continue;

            if (!btn.interactable)
                btn.interactable = true;

            list.Add(btn);
        }

        list.Sort((a, b) =>
        {
            int ia = MenuKeyRank(a);
            int ib = MenuKeyRank(b);
            if (ia != ib) return ia.CompareTo(ib);
            // 同 key 少见：按 Y
            return b.transform.position.y.CompareTo(a.transform.position.y);
        });
        return list;
    }

    static int MenuKeyRank(Button btn)
    {
        var loc = btn.GetComponentInChildren<LocalizedButtonText>(true);
        string key = loc != null ? loc.localizationKey : "";
        for (int i = 0; i < MainMenuKeyOrder.Length; i++)
        {
            if (MainMenuKeyOrder[i] == key) return i;
        }
        return 1000;
    }

    public void OnInitStarted()
    {
        ApplyInitStyle();
    }

    void ApplyInitStyle()
    {
        if (styledInit) return;
        var init = UIManager.Instance != null ? UIManager.Instance.GetPanel("init") : null;
        if (init == null) return;

        var img = init.GetComponent<Image>();
        if (img != null)
            img.color = Color.black;

        EnsureSolidBackdrop(init.transform as RectTransform);

        var tmps = init.GetComponentsInChildren<TextMeshProUGUI>(true);
        foreach (var tmp in tmps)
        {
            string t = (tmp.text ?? "").Trim();
            if (t.StartsWith("BOOM") || t.StartsWith("CUBE"))
            {
                // 开场改播 loading 方块，标题字不再显示
                tmp.gameObject.SetActive(false);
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
            bg.color = Color.black;
            bg.raycastTarget = true;
        }

        EnsureSolidBackdrop(main.transform as RectTransform);
        EnsureWorldBackdrop(main.transform as RectTransform);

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

        RemoveHint(main.transform as RectTransform);
        EnsureUiCubes(main.transform as RectTransform);
        styledMain = true;
    }

    /// <summary>最底层铺满不透明黑底，彻底挡住场景与其它 UI。</summary>
    void EnsureSolidBackdrop(RectTransform mainRt)
    {
        if (mainRt == null) return;
        var existing = mainRt.Find("HtmlSolidBackdrop");
        if (existing != null)
        {
            var img = existing.GetComponent<Image>();
            if (img != null) img.color = Color.black;
            existing.SetAsFirstSibling();
            return;
        }

        var go = new GameObject("HtmlSolidBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(mainRt, false);
        go.transform.SetAsFirstSibling();

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;

        var image = go.GetComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = true;
    }

    /// <summary>对齐 HTML .world：中心微亮径向 + 青/绿网格。</summary>
    void EnsureWorldBackdrop(RectTransform mainRt)
    {
        if (mainRt == null) return;

        Transform layer = mainRt.Find("HtmlWorldLayer");
        RawImage raw;
        if (layer == null)
        {
            var go = new GameObject("HtmlWorldLayer", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            go.transform.SetParent(mainRt, false);
            raw = go.GetComponent<RawImage>();
            raw.raycastTarget = false;
            raw.color = Color.white;

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
        else
        {
            raw = layer.GetComponent<RawImage>();
            if (raw == null)
                raw = layer.gameObject.AddComponent<RawImage>();
        }

        int backdropIndex = 0;
        var backdrop = mainRt.Find("HtmlSolidBackdrop");
        if (backdrop != null)
            backdropIndex = backdrop.GetSiblingIndex();
        layer = raw.transform;
        layer.SetSiblingIndex(backdropIndex + 1);

        if (raw.texture == null)
            raw.texture = BuildHtmlWorldTexture(640, 360);
    }

    static Texture2D BuildHtmlWorldTexture(int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            name = "HtmlWorldTex",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        Color center = new Color(0.078f, 0.094f, 0.125f, 1f); // #141820
        Color cyanLine = new Color(0f, 0.94f, 1f, 0.04f);
        Color greenLine = new Color(0f, 0.87f, 0.09f, 0.03f);
        float cell = 40f * (w / 1920f);
        if (cell < 18f) cell = 18f;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                float v = y / (float)(h - 1);

                // 椭圆径向：中心偏上 (50%, 40%)
                float dx = (u - 0.5f) / 0.35f;
                float dy = (v - 0.60f) / 0.25f; // 纹理 v 向上，对应屏幕约 40%
                float radial = 1f - Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                radial = radial * radial;

                Color c = Color.Lerp(Color.black, center, radial * 0.85f);

                // 网格 + 径向 mask
                float mask = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 0.55f);
                mask = Mathf.Pow(mask, 1.4f) * 0.7f;
                bool onH = (y % Mathf.RoundToInt(cell)) == 0;
                bool onV = (x % Mathf.RoundToInt(cell)) == 0;
                if (onH)
                    c = Color.Lerp(c, new Color(cyanLine.r, cyanLine.g, cyanLine.b, 1f), cyanLine.a * mask * 8f);
                if (onV)
                    c = Color.Lerp(c, new Color(greenLine.r, greenLine.g, greenLine.b, 1f), greenLine.a * mask * 8f);

                tex.SetPixel(x, y, c);
            }
        }

        tex.Apply(false, true);
        return tex;
    }

    /// <summary>黑底之上叠真 3D 方块（独立相机 RT）。</summary>
    void EnsureUiCubes(RectTransform mainRt)
    {
        if (mainRt == null) return;
        // 清掉旧的 2D 方块装饰
        var old = mainRt.Find("HtmlUiCubes");
        if (old != null)
            Destroy(old.gameObject);

        HomeMenuCubeField.Ensure(mainRt);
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

        // 键盘导航由 ButtonTabNavigator 处理，这里关掉 Automatic 避免重复响应
        var nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;

        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = SelectedYellow;
        colors.selectedColor = SelectedYellow;
        colors.pressedColor = new Color(0.9f, 0.82f, 0.1f, 1f);
        colors.fadeDuration = 0.08f;
        btn.colors = colors;

        // 中文用 Noto Medium，不再强行 Bold（会显得又粗又挤）
        var tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
        {
            tmp.fontStyle = LocalizationManager.IsChineseLanguage() ? FontStyles.Normal : FontStyles.Bold;
            tmp.fontSize = Mathf.Max(tmp.fontSize, 42f);
            tmp.characterSpacing = LocalizationManager.IsChineseLanguage() ? 4f : 12f;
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

    void RemoveHint(RectTransform mainRt)
    {
        if (mainRt == null) return;
        var hint = mainRt.Find("HtmlHint");
        if (hint != null)
            Destroy(hint.gameObject);
    }
}

/// <summary>菜单按钮选中/悬停：文字变黄并轻微放大，对齐 HTML。</summary>
public class HtmlMenuButtonVisual : MonoBehaviour,
    ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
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
        if (!hovering && MusicManager.Instance != null)
            MusicManager.Instance.ButtonChioseMusic();
        hovering = true;
        Apply(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovering = false;
        Apply(false);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (HomeMenuCubeField.Instance != null)
            HomeMenuCubeField.Instance.BoomBurstScreen(eventData.position, 22);
    }

    void Apply(bool on)
    {
        if (label != null)
        {
            label.color = on ? selected : normal;
            label.fontStyle = FontStyles.Bold;
        }
        transform.DOKill();
        transform.DOScale(on ? baseScale * 1.04f : baseScale, 0.12f).SetEase(Ease.OutQuad);
    }
}
