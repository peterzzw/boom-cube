// SPDX-License-Identifier: MIT
using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 第二章开局：居中金币规则卡。不是挖洞引导，中间用回收三角贴图说明结算方式。
/// </summary>
public class Chapter2GoldRecycleIntroUi : MonoBehaviour
{
    static Chapter2GoldRecycleIntroUi instance;

    const int UiVersion = 3;
    const float CardW = 540f;
    const float CardH = 560f;
    const float TriSize = 108f;
    static readonly Color DimColor = new Color(0.02f, 0.01f, 0.0f, 0.82f);
    static readonly Color CardFill = new Color(0.08f, 0.06f, 0.025f, 0.98f);
    static readonly Color CardLine = new Color(1f, 0.86f, 0.28f, 0.88f);
    static readonly Color Accent = new Color(1f, 0.86f, 0.34f, 1f);
    static readonly Color TitleColor = new Color(1f, 0.95f, 0.78f, 1f);
    static readonly Color RuleMute = new Color(0.92f, 0.84f, 0.66f, 0.92f);
    static readonly Color RuleHot = new Color(1f, 0.9f, 0.48f, 1f);
    static readonly Color RuleFill = new Color(1f, 0.86f, 0.28f, 0.07f);
    static readonly Color GlowTint = new Color(0.45f, 0.92f, 1f, 1f);
    static readonly Color CoreTint = new Color(0.04f, 0.04f, 0.05f, 1f);
    static readonly Color BtnFill = new Color(1f, 0.86f, 0.28f, 1f);
    static readonly Color BtnInk = new Color(0.12f, 0.08f, 0.02f, 1f);

    static Sprite round22;
    static Sprite round14;
    static Sprite whiteSprite;

    GameObject root;
    CanvasGroup group;
    RectTransform cardRt;
    Image glowImg;
    Text titleLabel;
    Text rule1Label;
    Text rule2Label;
    Button okBtn;
    int builtVersion;
    Action onClosed;
    bool visible;
    bool overlayAudioHeld;
    float ignoreInputUntil;

    public static bool IsVisible =>
        instance != null && instance.visible && instance.root != null && instance.root.activeInHierarchy;

    public static void Show(Action onClosed)
    {
        if (instance == null)
        {
            var go = new GameObject("Chapter2GoldRecycleIntroUi");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<Chapter2GoldRecycleIntroUi>();
        }
        instance.onClosed = onClosed;
        instance.BuildAndShow();
        instance.HoldOverlayAudio();
    }

    public static void Hide()
    {
        if (instance == null)
            return;
        instance.HideInternal(false);
    }

    void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += ApplyLocalizedTexts;
    }

    void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= ApplyLocalizedTexts;
    }

    void Update()
    {
        if (!visible || root == null || !root.activeInHierarchy)
            return;
        if (PauseMenuUi.IsOpen)
            return;
        if (Time.unscaledTime < ignoreInputUntil)
            return;
        if (!Input.GetKeyDown(KeyCode.Return)
            && !Input.GetKeyDown(KeyCode.KeypadEnter)
            && !Input.GetKeyDown(KeyCode.Space))
            return;
        OnConfirm();
    }

    void BuildAndShow()
    {
        ignoreInputUntil = Time.unscaledTime + 0.35f;
        EnsureEventSystem();

        if (root != null && builtVersion == UiVersion)
        {
            root.SetActive(true);
            visible = true;
            ApplyLocalizedTexts();
            BindTriangleSprites();
            PlayIntro();
            SelectOk();
            return;
        }

        if (root != null)
        {
            if (glowImg != null) glowImg.DOKill();
            Destroy(root);
            root = null;
        }

        root = new GameObject("GoldRecycleIntroUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        DontDestroyOnLoad(root);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30010;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        group = root.GetComponent<CanvasGroup>();
        group.alpha = 0f;

        var rt = root.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var dimGo = new GameObject("Dim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        dimGo.transform.SetParent(root.transform, false);
        StretchFull(dimGo.GetComponent<RectTransform>());
        var dimImg = dimGo.GetComponent<Image>();
        dimImg.sprite = WhiteSprite();
        dimImg.color = DimColor;
        dimImg.raycastTarget = true;

        var frameGo = new GameObject("CardFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        frameGo.transform.SetParent(root.transform, false);
        cardRt = frameGo.GetComponent<RectTransform>();
        cardRt.anchorMin = cardRt.anchorMax = cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(CardW + 4f, CardH + 4f);
        var frameImg = frameGo.GetComponent<Image>();
        frameImg.sprite = Round22();
        frameImg.type = Image.Type.Sliced;
        frameImg.color = CardLine;
        frameImg.raycastTarget = true;

        var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(VerticalLayoutGroup));
        panelGo.transform.SetParent(frameGo.transform, false);
        var panelRt = panelGo.GetComponent<RectTransform>();
        panelRt.anchorMin = Vector2.zero;
        panelRt.anchorMax = Vector2.one;
        panelRt.offsetMin = new Vector2(2.5f, 2.5f);
        panelRt.offsetMax = new Vector2(-2.5f, -2.5f);
        var panelImg = panelGo.GetComponent<Image>();
        panelImg.sprite = Round22();
        panelImg.type = Image.Type.Sliced;
        panelImg.color = CardFill;
        panelImg.raycastTarget = true;
        var vlg = panelGo.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(36, 36, 28, 28);
        vlg.spacing = 14f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = false;
        vlg.childForceExpandHeight = false;

        var accentGo = new GameObject("Accent", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        accentGo.transform.SetParent(panelGo.transform, false);
        var accentLe = accentGo.GetComponent<LayoutElement>();
        accentLe.preferredHeight = 3f;
        accentLe.preferredWidth = 72f;
        accentLe.flexibleWidth = 0f;
        var accentRt = accentGo.GetComponent<RectTransform>();
        accentRt.sizeDelta = new Vector2(72f, 3f);
        var accentImg = accentGo.GetComponent<Image>();
        accentImg.sprite = WhiteSprite();
        accentImg.color = Accent;
        accentImg.raycastTarget = false;

        titleLabel = CreateFlowLabel(panelGo.transform, "Title", 34, TitleColor, FontStyle.Bold, 44f);

        var triHold = new GameObject("Triangle", typeof(RectTransform), typeof(LayoutElement));
        triHold.transform.SetParent(panelGo.transform, false);
        var triLe = triHold.GetComponent<LayoutElement>();
        triLe.preferredHeight = TriSize + 8f;
        triLe.minHeight = TriSize;
        triLe.preferredWidth = TriSize;
        triLe.flexibleWidth = 0f;
        var triRt = triHold.GetComponent<RectTransform>();
        triRt.sizeDelta = new Vector2(TriSize, TriSize);

        glowImg = MakeTriImg("Glow", triRt, TriSize, GlowTint);
        MakeTriImg("Core", triRt, TriSize * 0.55f, CoreTint);
        BindTriangleSprites();
        glowImg.DOFade(0.55f, 0.9f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true);

        var rulesGo = new GameObject("Rules", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        rulesGo.transform.SetParent(panelGo.transform, false);
        var rulesLe = rulesGo.GetComponent<LayoutElement>();
        rulesLe.preferredHeight = 148f;
        rulesLe.flexibleWidth = 1f;
        var rulesImg = rulesGo.GetComponent<Image>();
        rulesImg.sprite = Round14();
        rulesImg.type = Image.Type.Sliced;
        rulesImg.color = RuleFill;
        rulesImg.raycastTarget = false;
        var rulesV = rulesGo.GetComponent<VerticalLayoutGroup>();
        rulesV.padding = new RectOffset(18, 18, 16, 16);
        rulesV.spacing = 10f;
        rulesV.childAlignment = TextAnchor.MiddleCenter;
        rulesV.childControlWidth = true;
        rulesV.childControlHeight = true;
        rulesV.childForceExpandWidth = true;
        rulesV.childForceExpandHeight = false;

        rule1Label = CreateFlowLabel(rulesGo.transform, "Rule1", 24, RuleMute, FontStyle.Normal, 48f);
        rule1Label.horizontalOverflow = HorizontalWrapMode.Wrap;
        var div = new GameObject("RuleDiv", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        div.transform.SetParent(rulesGo.transform, false);
        var divLe = div.GetComponent<LayoutElement>();
        divLe.preferredHeight = 2f;
        divLe.preferredWidth = 160f;
        divLe.flexibleWidth = 0f;
        var divImg = div.GetComponent<Image>();
        divImg.sprite = WhiteSprite();
        divImg.color = new Color(Accent.r, Accent.g, Accent.b, 0.35f);
        divImg.raycastTarget = false;
        rule2Label = CreateFlowLabel(rulesGo.transform, "Rule2", 26, RuleHot, FontStyle.Bold, 52f);
        rule2Label.horizontalOverflow = HorizontalWrapMode.Wrap;

        var gap = new GameObject("BtnGap", typeof(RectTransform), typeof(LayoutElement));
        gap.transform.SetParent(panelGo.transform, false);
        var gapLe = gap.GetComponent<LayoutElement>();
        gapLe.preferredHeight = 28f;
        gapLe.minHeight = 28f;
        gapLe.flexibleWidth = 1f;

        var btnGo = new GameObject("OkBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
        btnGo.transform.SetParent(panelGo.transform, false);
        var btnLe = btnGo.GetComponent<LayoutElement>();
        btnLe.preferredHeight = 52f;
        btnLe.preferredWidth = 240f;
        btnLe.flexibleWidth = 0f;
        var btnRt = btnGo.GetComponent<RectTransform>();
        btnRt.sizeDelta = new Vector2(240f, 52f);
        var btnImg = btnGo.GetComponent<Image>();
        btnImg.sprite = Round22();
        btnImg.type = Image.Type.Sliced;
        btnImg.color = BtnFill;
        okBtn = btnGo.GetComponent<Button>();
        okBtn.transition = Selectable.Transition.None;
        okBtn.onClick.AddListener(OnConfirm);
        UiButtonClickSfx.Bind(okBtn);

        var btnLabel = CreateFlowLabel(btnGo.transform, "Label", 20, BtnInk, FontStyle.Bold, 52f);
        StretchFull(btnLabel.rectTransform);
        btnLabel.alignment = TextAnchor.MiddleCenter;
        DialogButtonVisual.BindPrimary(okBtn, btnImg, btnLabel, BtnFill, BtnInk);

        var hint = CreateFlowLabel(panelGo.transform, "EnterHint", 14,
            new Color(1f, 0.86f, 0.34f, 0.7f), FontStyle.Normal, 22f);
        hint.text = Loc("Button_ContinueEnterHint", "（按Enter键）");

        builtVersion = UiVersion;
        visible = true;
        ApplyLocalizedTexts();
        PlayIntro();
        SelectOk();
    }

    void BindTriangleSprites()
    {
        if (root == null) return;
        Transform tri = root.transform.Find("CardFrame/Panel/Triangle");
        if (tri == null) return;
        Transform glow = tri.Find("Glow");
        Transform core = tri.Find("Core");
        if (glow != null)
        {
            var img = glow.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = GoldRecycleFace.GetGlowSprite();
                img.color = GlowTint;
                img.preserveAspect = true;
            }
        }
        if (core != null)
        {
            var img = core.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = GoldRecycleFace.GetCoreSprite();
                img.color = CoreTint;
                img.preserveAspect = true;
            }
        }
    }

    void PlayIntro()
    {
        if (group != null)
        {
            group.DOKill();
            group.alpha = 0f;
            group.DOFade(1f, 0.22f).SetUpdate(true).SetEase(Ease.OutQuad);
        }
        if (cardRt != null)
        {
            cardRt.DOKill();
            cardRt.localScale = Vector3.one * 0.9f;
            cardRt.DOScale(1f, 0.34f).SetUpdate(true).SetEase(Ease.OutBack);
        }
    }

    void SelectOk()
    {
        if (EventSystem.current == null || okBtn == null || !okBtn.gameObject.activeInHierarchy)
            return;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(okBtn.gameObject);
    }

    void ApplyLocalizedTexts()
    {
        if (titleLabel != null)
        {
            titleLabel.font = LocalizationManager.GetCurrentOsFont(34);
            titleLabel.text = Loc("Chapter2_GoldIntro_Title", "金币结算");
        }
        if (rule1Label != null)
        {
            rule1Label.font = LocalizationManager.GetCurrentOsFont(24);
            rule1Label.text = Loc("Chapter2_GoldIntro_Body1", "小节过关不结算");
        }
        if (rule2Label != null)
        {
            rule2Label.font = LocalizationManager.GetCurrentOsFont(26);
            rule2Label.text = Loc("Chapter2_GoldIntro_Body2", "消除三角形方块才结算");
        }
        if (okBtn != null)
        {
            var label = okBtn.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.font = LocalizationManager.GetCurrentOsFont(20);
                label.text = Loc("Chapter2_GoldIntro_Button", "知道了");
            }
        }
        Transform hintT = root != null ? root.transform.Find("CardFrame/Panel/EnterHint") : null;
        var hint = hintT != null ? hintT.GetComponent<Text>() : null;
        if (hint != null)
        {
            hint.font = LocalizationManager.GetCurrentOsFont(14);
            hint.text = Loc("Button_ContinueEnterHint", "（按Enter键）");
        }
    }

    void OnConfirm()
    {
        if (!visible) return;
        UiButtonClickSfx.PlayClick();
        HideInternal(true);
    }

    void HideInternal(bool invoke)
    {
        if (!visible && (root == null || !root.activeInHierarchy))
        {
            if (invoke)
                FireClosed();
            return;
        }
        visible = false;
        if (group != null) group.DOKill();
        if (cardRt != null) cardRt.DOKill();
        if (root != null)
            root.SetActive(false);
        ReleaseOverlayAudio();
        if (invoke)
            FireClosed();
        else
            onClosed = null;
    }

    void FireClosed()
    {
        Action cb = onClosed;
        onClosed = null;
        cb?.Invoke();
    }

    void HoldOverlayAudio()
    {
        if (overlayAudioHeld) return;
        overlayAudioHeld = true;
        HintOverlayAudio.Pause();
    }

    void ReleaseOverlayAudio()
    {
        if (!overlayAudioHeld) return;
        overlayAudioHeld = false;
        HintOverlayAudio.Resume();
    }

    static void EnsureEventSystem()
    {
        if (EventSystem.current != null)
            return;
        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        DontDestroyOnLoad(es);
    }

    static Text CreateFlowLabel(
        Transform parent,
        string name,
        int fontSize,
        Color color,
        FontStyle style,
        float height)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var le = go.GetComponent<LayoutElement>();
        le.preferredHeight = height;
        le.minHeight = height * 0.7f;
        le.flexibleWidth = 1f;
        var t = go.GetComponent<Text>();
        t.font = LocalizationManager.GetCurrentOsFont(fontSize);
        t.fontSize = fontSize;
        t.color = color;
        t.fontStyle = style;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static Image MakeTriImg(string name, RectTransform parent, float size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(size, size);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static string Loc(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        return string.IsNullOrEmpty(t) || t == key ? fallback : t;
    }

    static Sprite WhiteSprite()
    {
        if (whiteSprite != null) return whiteSprite;
        var tex = Texture2D.whiteTexture;
        whiteSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        return whiteSprite;
    }

    static Sprite Round22()
    {
        if (round22 != null) return round22;
        round22 = MakeRoundSprite(64, 18);
        return round22;
    }

    static Sprite Round14()
    {
        if (round14 != null) return round14;
        round14 = MakeRoundSprite(64, 12);
        return round14;
    }

    static Sprite MakeRoundSprite(int size, int radius)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[size * size];
        float r = radius;
        float max = size - 1f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = 0f, dy = 0f;
                if (x < r && y < r) { dx = r - x; dy = r - y; }
                else if (x > max - r && y < r) { dx = x - (max - r); dy = r - y; }
                else if (x < r && y > max - r) { dx = r - x; dy = y - (max - r); }
                else if (x > max - r && y > max - r) { dx = x - (max - r); dy = y - (max - r); }
                byte a = 255;
                if (dx != 0f || dy != 0f)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    a = d <= r - 0.6f ? (byte)255 : d >= r + 0.6f ? (byte)0
                        : (byte)Mathf.Clamp(Mathf.RoundToInt((r + 0.6f - d) / 1.2f * 255f), 0, 255);
                }
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return Sprite.Create(
            tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
    }
}
