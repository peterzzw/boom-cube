// SPDX-License-Identifier: MIT
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 试玩结束弹窗：第二章打完前 10 节 → 心愿单；第一章第 8 关通关 → 是否体验第二章 + 心愿单。
/// </summary>
public class DemoExperienceEndUi : MonoBehaviour
{
    static DemoExperienceEndUi instance;

    const int CanvasSort = 30240;
    const float CardW = 620f;
    const float CardH = 300f;
    enum Mode
    {
        Chapter2Done,
        Chapter1Done
    }
    static readonly Color DimColor = new Color(0.008f, 0.016f, 0.039f, 0.78f);
    static readonly Color CardFill = new Color(0.016f, 0.039f, 0.071f, 0.98f);
    static readonly Color Boom = new Color(0f, 0.941f, 1f, 1f);
    static readonly Color Ink = new Color(0.918f, 0.965f, 1f, 1f);
    static readonly Color Muted = new Color(0.745f, 0.843f, 0.922f, 0.86f);
    static readonly Color ConfirmFill = new Color(1f, 0.902f, 0.290f, 1f);
    static readonly Color ConfirmInk = new Color(0.086f, 0.071f, 0f, 1f);
    static readonly Color GhostFill = new Color(0f, 0.941f, 1f, 0.12f);
    static readonly Color GhostLine = new Color(0f, 0.941f, 1f, 0.40f);

    GameObject root;
    CanvasGroup group;
    Text titleLabel;
    Text bodyLabel;
    Text backLabel;
    Text wishLabel;
    Text continueLabel;
    Button backBtn;
    Button wishBtn;
    Button continueBtn;
    Mode mode = Mode.Chapter2Done;
    bool visible;
    float ignoreInputUntil;

    public static bool IsVisible =>
        instance != null && instance.visible && instance.root != null && instance.root.activeInHierarchy;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => Ensure();

    static DemoExperienceEndUi Ensure()
    {
        if (instance != null) return instance;
        var go = new GameObject(nameof(DemoExperienceEndUi));
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<DemoExperienceEndUi>();
        return instance;
    }

    public static void Show()
    {
        Ensure().ShowInternal(Mode.Chapter2Done);
    }

    public static void ShowChapter1Offer()
    {
        if (!DemoGate.IsDemo)
            return;
        Ensure().ShowInternal(Mode.Chapter1Done);
    }

    public static void Hide()
    {
        if (instance == null) return;
        instance.HideInternal();
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += ApplyTexts;
    }

    void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= ApplyTexts;
    }

    void Update()
    {
        if (!visible || root == null || !root.activeInHierarchy)
            return;
        if (Time.unscaledTime < ignoreInputUntil)
            return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            OnBack();
            return;
        }
        if (Input.GetKeyDown(KeyCode.Return)
            || Input.GetKeyDown(KeyCode.KeypadEnter)
            || Input.GetKeyDown(KeyCode.Space))
        {
            if (mode == Mode.Chapter1Done)
                OnContinueChapter2();
            else
                OnWishlist();
        }
    }

    void ShowInternal(Mode next)
    {
        mode = next;
        EnsureEventSystem();
        BuildIfNeeded();
        ApplyLayout();
        ApplyTexts();
        visible = true;
        ignoreInputUntil = Time.unscaledTime + 0.2f;
        root.SetActive(true);
        UnityEngine.Cursor.visible = true;
        if (group != null)
            group.alpha = 1f;
        BindNav();
    }

    void HideInternal()
    {
        visible = false;
        if (root != null)
            root.SetActive(false);
        ButtonTabNavigator.Clear();
    }

    void OnBack()
    {
        if (!visible) return;
        UiButtonClickSfx.PlayClick();
        HideInternal();
    }

    void OnWishlist()
    {
        if (!visible) return;
        UiButtonClickSfx.PlayClick();
        DemoGate.OpenWishlistPage();
        if (mode != Mode.Chapter1Done)
            HideInternal();
    }

    void OnContinueChapter2()
    {
        if (!visible || mode != Mode.Chapter1Done)
            return;
        UiButtonClickSfx.PlayClick();
        HideInternal();
        RoguelikeMap.SetCampaign(RoguelikeMap.CampaignChapter2);
        HtmlStyleLevelSelect.ShowChapter2Map();
    }

    void BindNav()
    {
        var list = new List<Button>();
        if (mode == Mode.Chapter1Done && continueBtn != null)
            list.Add(continueBtn);
        if (wishBtn != null)
            list.Add(wishBtn);
        if (backBtn != null)
            list.Add(backBtn);
        ButtonTabNavigator.Bind(list);
        Button prefer = mode == Mode.Chapter1Done ? continueBtn : wishBtn;
        if (EventSystem.current != null && prefer != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(prefer.gameObject);
        }
    }

    void ApplyLayout()
    {
        bool ch1 = mode == Mode.Chapter1Done;
        if (continueBtn != null)
            continueBtn.gameObject.SetActive(ch1);
        if (backBtn != null)
        {
            var rt = backBtn.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(ch1 ? -200f : -110f, 28f);
            rt.sizeDelta = new Vector2(ch1 ? 168f : 188f, 48f);
        }
        if (wishBtn != null)
        {
            var rt = wishBtn.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(ch1 ? 0f : 110f, 28f);
            rt.sizeDelta = new Vector2(ch1 ? 168f : 188f, 48f);
        }
        if (continueBtn != null)
        {
            var rt = continueBtn.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(200f, 28f);
            rt.sizeDelta = new Vector2(168f, 48f);
        }
        RestyleWish(!ch1);
    }

    void RestyleWish(bool asPrimary)
    {
        if (wishBtn == null || wishLabel == null)
            return;
        var img = wishBtn.GetComponent<Image>();
        var ol = wishBtn.GetComponent<Outline>();
        if (asPrimary)
        {
            DialogButtonVisual.BindPrimary(wishBtn, img, wishLabel, ConfirmFill, ConfirmInk)?.WithStrongFocus();
            return;
        }
        if (ol == null)
            ol = wishBtn.gameObject.AddComponent<Outline>();
        ol.enabled = true;
        ol.effectColor = GhostLine;
        ol.effectDistance = new Vector2(1.2f, -1.2f);
        DialogButtonVisual.BindGhost(wishBtn, img, wishLabel, GhostFill, Ink, ol)?.WithStrongFocus();
    }

    void ApplyTexts()
    {
        bool ch1 = mode == Mode.Chapter1Done;
        if (titleLabel != null)
        {
            titleLabel.font = LocalizationManager.GetCurrentOsFont(28);
            titleLabel.text = ch1
                ? Loc("Demo_Chapter1EndTitle", "第一章体验结束")
                : Loc("Demo_ExperienceEndTitle", "体验结束");
        }
        if (bodyLabel != null)
        {
            bodyLabel.font = LocalizationManager.GetCurrentOsFont(20);
            bodyLabel.text = ch1
                ? Loc("Demo_Chapter1EndBody", "是否继续体验第二章？也可以先加入心愿单，关注完整版。")
                : Loc("Demo_ExperienceEndBody", "试玩体验已结束，加入心愿单即可关注完整版。");
        }
        if (backLabel != null)
        {
            backLabel.font = LocalizationManager.GetCurrentOsFont(18);
            backLabel.text = Loc("Chapter2_SectionBack", "返回");
        }
        if (wishLabel != null)
        {
            wishLabel.font = LocalizationManager.GetCurrentOsFont(18);
            wishLabel.text = Loc("Achievement_DemoAddWishlist", "加入心愿单");
        }
        if (continueLabel != null)
        {
            continueLabel.font = LocalizationManager.GetCurrentOsFont(18);
            continueLabel.text = Loc("Demo_Chapter1EndContinue", "体验第二章");
        }
        backBtn?.GetComponent<DialogButtonVisual>()?.Refresh();
        wishBtn?.GetComponent<DialogButtonVisual>()?.Refresh();
        continueBtn?.GetComponent<DialogButtonVisual>()?.Refresh();
    }

    void BuildIfNeeded()
    {
        if (root != null) return;

        root = new GameObject("DemoExperienceEndCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        root.transform.SetParent(transform, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = CanvasSort;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        group = root.GetComponent<CanvasGroup>();
        Stretch(root.GetComponent<RectTransform>());

        var dim = MakeImage(root.transform, "Dim", DimColor);
        Stretch(dim.rectTransform);
        dim.raycastTarget = true;

        var card = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        card.transform.SetParent(root.transform, false);
        Place(card.GetComponent<RectTransform>(), 0.5f, 0.5f, 0.5f, 0.5f, 0f, 0f, CardW, CardH);
        var cardImg = card.GetComponent<Image>();
        cardImg.color = CardFill;
        cardImg.raycastTarget = true;
        var ol = card.GetComponent<Outline>();
        ol.effectColor = new Color(Boom.r, Boom.g, Boom.b, 0.55f);
        ol.effectDistance = new Vector2(1.6f, -1.6f);

        titleLabel = MakeText(card.transform, "Title", 28, Ink, TextAnchor.MiddleCenter);
        titleLabel.fontStyle = FontStyle.Bold;
        Place(titleLabel.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -28f, 560f, 40f);

        bodyLabel = MakeText(card.transform, "Body", 20, Muted, TextAnchor.MiddleCenter);
        bodyLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
        bodyLabel.verticalOverflow = VerticalWrapMode.Overflow;
        Place(bodyLabel.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0f, 16f, 540f, 88f);

        backLabel = MakeGhost(card.transform, "Back", -110f, 28f, 188f, 48f, OnBack, out backBtn);
        wishLabel = MakeHot(card.transform, "Wish", 110f, 28f, 188f, 48f, OnWishlist, out wishBtn);
        continueLabel = MakeHot(card.transform, "Continue", 200f, 28f, 168f, 48f, OnContinueChapter2, out continueBtn);
        continueBtn.gameObject.SetActive(false);

        root.SetActive(false);
    }

    static string Loc(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        if (string.IsNullOrEmpty(t) || t == key) return fallback;
        return t;
    }

    static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        Object.DontDestroyOnLoad(es);
    }

    static Image MakeImage(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        return img;
    }

    static Text MakeText(Transform parent, string name, int size, Color color, TextAnchor align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        Font font = LocalizationManager.GetCurrentOsFont(size);
        if (font != null) t.font = font;
        return t;
    }

    static Text MakeGhost(Transform parent, string name, float x, float y, float w, float h, UnityEngine.Events.UnityAction click, out Button btn)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(Outline));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), 0.5f, 0f, 0.5f, 0f, x, y, w, h);
        var img = go.GetComponent<Image>();
        img.color = GhostFill;
        btn = go.GetComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(click);
        var line = go.GetComponent<Outline>();
        line.effectColor = GhostLine;
        line.effectDistance = new Vector2(1.2f, -1.2f);
        var label = MakeText(go.transform, "L", 18, Ink, TextAnchor.MiddleCenter);
        Stretch(label.rectTransform);
        label.fontStyle = FontStyle.Bold;
        DialogButtonVisual.Bind(btn, img, label, GhostFill,
            new Color(0.12f, 0.2f, 0.32f, 0.96f), Ink, Color.white,
            line, GhostLine, Boom)?.WithStrongFocus();
        return label;
    }

    static Text MakeHot(Transform parent, string name, float x, float y, float w, float h, UnityEngine.Events.UnityAction click, out Button btn)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), 0.5f, 0f, 0.5f, 0f, x, y, w, h);
        var img = go.GetComponent<Image>();
        img.color = ConfirmFill;
        btn = go.GetComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(click);
        var label = MakeText(go.transform, "L", 18, ConfirmInk, TextAnchor.MiddleCenter);
        Stretch(label.rectTransform);
        label.fontStyle = FontStyle.Bold;
        DialogButtonVisual.BindPrimary(btn, img, label, ConfirmFill, ConfirmInk)?.WithStrongFocus();
        return label;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static void Place(RectTransform rt, float ax, float ay, float px, float py, float x, float y, float w, float h)
    {
        rt.anchorMin = new Vector2(ax, ay);
        rt.anchorMax = new Vector2(ax, ay);
        rt.pivot = new Vector2(px, py);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }
}
