// SPDX-License-Identifier: MIT
using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 第三章开局规则卡：青电加速风，和第二章金币卡区分。
/// 提示倒计时前必须新消除，分数达线过关。
/// </summary>
public class Chapter3IntroUi : MonoBehaviour
{
    static Chapter3IntroUi instance;

    const int UiVersion = 1;
    const float CardW = 620f;
    const float CardH = 360f;
    static readonly Color DimColor = new Color(0.01f, 0.04f, 0.08f, 0.84f);
    static readonly Color CardFill = new Color(0.03f, 0.08f, 0.14f, 0.97f);
    static readonly Color CardLine = new Color(0.35f, 0.92f, 1f, 0.92f);
    static readonly Color Accent = new Color(0.28f, 0.92f, 1f, 1f);
    static readonly Color Hot = new Color(1f, 0.42f, 0.62f, 1f);
    static readonly Color TitleColor = new Color(0.86f, 0.98f, 1f, 1f);
    static readonly Color Mute = new Color(0.72f, 0.88f, 0.94f, 0.92f);
    static readonly Color BtnFill = new Color(0.22f, 0.88f, 0.98f, 1f);
    static readonly Color BtnInk = new Color(0.02f, 0.12f, 0.18f, 1f);

    static Sprite round22;
    static Sprite whiteSprite;
    static Sprite ringSprite;

    GameObject root;
    CanvasGroup group;
    RectTransform cardRt;
    Image ringFill;
    Text secondsLabel;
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
            var go = new GameObject("Chapter3IntroUi");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<Chapter3IntroUi>();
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
            PlayIntro();
            SelectOk();
            return;
        }

        if (root != null)
        {
            if (group != null) group.DOKill();
            Destroy(root);
            root = null;
        }

        root = new GameObject("Chapter3IntroCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        DontDestroyOnLoad(root);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30060;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        group = root.GetComponent<CanvasGroup>();
        var rt = root.GetComponent<RectTransform>();
        StretchFull(rt);

        var dimGo = new GameObject("Dim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        dimGo.transform.SetParent(root.transform, false);
        StretchFull(dimGo.GetComponent<RectTransform>());
        var dimImg = dimGo.GetComponent<Image>();
        dimImg.sprite = WhiteSprite();
        dimImg.color = DimColor;
        dimImg.raycastTarget = true;

        var frame = new GameObject("CardFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        frame.transform.SetParent(root.transform, false);
        cardRt = frame.GetComponent<RectTransform>();
        cardRt.anchorMin = cardRt.anchorMax = cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(CardW + 8f, CardH + 8f);
        var frameImg = frame.GetComponent<Image>();
        frameImg.sprite = Round22();
        frameImg.type = Image.Type.Sliced;
        frameImg.color = CardLine;
        frameImg.raycastTarget = false;

        var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(HorizontalLayoutGroup));
        panelGo.transform.SetParent(frame.transform, false);
        StretchFull(panelGo.GetComponent<RectTransform>());
        var panelImg = panelGo.GetComponent<Image>();
        panelImg.sprite = Round22();
        panelImg.type = Image.Type.Sliced;
        panelImg.color = CardFill;
        var h = panelGo.GetComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(28, 28, 28, 24);
        h.spacing = 22f;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = true;

        var badgeGo = new GameObject("TimerBadge", typeof(RectTransform), typeof(LayoutElement));
        badgeGo.transform.SetParent(panelGo.transform, false);
        var badgeLe = badgeGo.GetComponent<LayoutElement>();
        badgeLe.preferredWidth = 132f;
        badgeLe.minWidth = 132f;
        badgeLe.flexibleWidth = 0f;

        var trackGo = new GameObject("RingTrack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        trackGo.transform.SetParent(badgeGo.transform, false);
        var trackRt = trackGo.GetComponent<RectTransform>();
        trackRt.anchorMin = trackRt.anchorMax = trackRt.pivot = new Vector2(0.5f, 0.5f);
        trackRt.anchoredPosition = Vector2.zero;
        trackRt.sizeDelta = new Vector2(118f, 118f);
        var trackImg = trackGo.GetComponent<Image>();
        trackImg.sprite = RingSprite();
        trackImg.type = Image.Type.Filled;
        trackImg.fillMethod = Image.FillMethod.Radial360;
        trackImg.fillAmount = 1f;
        trackImg.color = new Color(Accent.r, Accent.g, Accent.b, 0.22f);
        trackImg.raycastTarget = false;

        var fillGo = new GameObject("RingFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fillGo.transform.SetParent(badgeGo.transform, false);
        var fillRt = fillGo.GetComponent<RectTransform>();
        fillRt.anchorMin = fillRt.anchorMax = fillRt.pivot = new Vector2(0.5f, 0.5f);
        fillRt.anchoredPosition = Vector2.zero;
        fillRt.sizeDelta = new Vector2(118f, 118f);
        ringFill = fillGo.GetComponent<Image>();
        ringFill.sprite = RingSprite();
        ringFill.type = Image.Type.Filled;
        ringFill.fillMethod = Image.FillMethod.Radial360;
        ringFill.fillClockwise = false;
        ringFill.fillOrigin = (int)Image.Origin360.Top;
        ringFill.fillAmount = 0.72f;
        ringFill.color = Accent;
        ringFill.raycastTarget = false;

        secondsLabel = CreatePlainLabel(badgeGo.transform, "Seconds", 42, Accent, FontStyle.Bold);
        var secRt = secondsLabel.rectTransform;
        secRt.anchorMin = secRt.anchorMax = secRt.pivot = new Vector2(0.5f, 0.5f);
        secRt.anchoredPosition = new Vector2(0f, 4f);
        secRt.sizeDelta = new Vector2(110f, 56f);

        var copyGo = new GameObject("Copy", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        copyGo.transform.SetParent(panelGo.transform, false);
        var copyLe = copyGo.GetComponent<LayoutElement>();
        copyLe.flexibleWidth = 1f;
        var v = copyGo.GetComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(4, 4, 8, 4);
        v.spacing = 10f;
        v.childAlignment = TextAnchor.MiddleLeft;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        var eye = CreateFlowLabel(copyGo.transform, "Eyebrow", 13, Hot, FontStyle.Bold, 22f);
        eye.alignment = TextAnchor.MiddleLeft;

        titleLabel = CreateFlowLabel(copyGo.transform, "Title", 32, TitleColor, FontStyle.Bold, 44f);
        titleLabel.alignment = TextAnchor.MiddleLeft;

        var stripe = new GameObject("Stripe", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        stripe.transform.SetParent(copyGo.transform, false);
        var stripeLe = stripe.GetComponent<LayoutElement>();
        stripeLe.preferredHeight = 3f;
        stripeLe.preferredWidth = 72f;
        stripeLe.flexibleWidth = 0f;
        var stripeImg = stripe.GetComponent<Image>();
        stripeImg.sprite = WhiteSprite();
        stripeImg.color = Accent;
        stripeImg.raycastTarget = false;

        rule1Label = CreateFlowLabel(copyGo.transform, "Rule1", 22, Mute, FontStyle.Normal, 52f);
        rule1Label.alignment = TextAnchor.UpperLeft;
        rule1Label.horizontalOverflow = HorizontalWrapMode.Wrap;
        rule2Label = CreateFlowLabel(copyGo.transform, "Rule2", 20, Accent, FontStyle.Bold, 36f);
        rule2Label.alignment = TextAnchor.MiddleLeft;

        var btnGo = new GameObject("OkBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
        btnGo.transform.SetParent(copyGo.transform, false);
        var btnLe = btnGo.GetComponent<LayoutElement>();
        btnLe.preferredHeight = 48f;
        btnLe.preferredWidth = 200f;
        btnLe.flexibleWidth = 0f;
        var btnImg = btnGo.GetComponent<Image>();
        btnImg.sprite = Round22();
        btnImg.type = Image.Type.Sliced;
        btnImg.color = BtnFill;
        okBtn = btnGo.GetComponent<Button>();
        okBtn.transition = Selectable.Transition.None;
        okBtn.onClick.AddListener(OnConfirm);
        UiButtonClickSfx.Bind(okBtn);
        var btnLabel = CreateFlowLabel(btnGo.transform, "Label", 20, BtnInk, FontStyle.Bold, 48f);
        StretchFull(btnLabel.rectTransform);
        btnLabel.alignment = TextAnchor.MiddleCenter;
        DialogButtonVisual.BindPrimary(okBtn, btnImg, btnLabel, BtnFill, BtnInk);

        var hint = CreateFlowLabel(copyGo.transform, "EnterHint", 13,
            new Color(Accent.r, Accent.g, Accent.b, 0.7f), FontStyle.Normal, 20f);
        hint.alignment = TextAnchor.MiddleLeft;

        builtVersion = UiVersion;
        visible = true;
        ApplyLocalizedTexts();
        PlayIntro();
        SelectOk();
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
            cardRt.localScale = new Vector3(0.92f, 0.92f, 1f);
            cardRt.DOScale(1f, 0.28f).SetEase(Ease.OutBack).SetUpdate(true);
        }
        if (ringFill != null)
        {
            ringFill.DOKill();
            ringFill.fillAmount = 1f;
            ringFill.DOFillAmount(0.18f, 1.4f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true);
        }
    }

    void SelectOk()
    {
        if (EventSystem.current == null || okBtn == null)
            return;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(okBtn.gameObject);
    }

    void ApplyLocalizedTexts()
    {
        Transform eyeT = root != null ? root.transform.Find("CardFrame/Panel/Copy/Eyebrow") : null;
        var eye = eyeT != null ? eyeT.GetComponent<Text>() : null;
        if (eye != null)
        {
            eye.font = LocalizationManager.GetCurrentOsFont(13);
            eye.text = Loc("Chapter3_Intro_Eyebrow", "PACE RULE");
        }
        if (titleLabel != null)
        {
            titleLabel.font = LocalizationManager.GetCurrentOsFont(32);
            titleLabel.text = Loc("Chapter3_Intro_Title", "加速规则");
        }
        if (rule1Label != null)
        {
            rule1Label.font = LocalizationManager.GetCurrentOsFont(22);
            rule1Label.text = Loc("Chapter3_Intro_Body1", "倒计时结束前，必须完成一次新的消除");
        }
        if (rule2Label != null)
        {
            rule2Label.font = LocalizationManager.GetCurrentOsFont(20);
            rule2Label.text = Loc("Chapter3_Intro_Body2", "分数达到目标即可过关");
        }
        if (secondsLabel != null)
        {
            secondsLabel.font = LocalizationManager.GetCurrentOsFont(42);
            secondsLabel.text = Mathf.CeilToInt(HousePanelClearPressure.FadeSeconds).ToString();
        }
        if (okBtn != null)
        {
            var label = okBtn.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.font = LocalizationManager.GetCurrentOsFont(20);
                label.text = Loc("Chapter3_Intro_Button", "知道了");
            }
        }
        Transform hintT = root != null ? root.transform.Find("CardFrame/Panel/Copy/EnterHint") : null;
        var hint = hintT != null ? hintT.GetComponent<Text>() : null;
        if (hint != null)
        {
            hint.font = LocalizationManager.GetCurrentOsFont(13);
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
        if (ringFill != null) ringFill.DOKill();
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
        var t = CreatePlainLabel(parent, name, fontSize, color, style);
        var le = t.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.minHeight = height * 0.7f;
        le.flexibleWidth = 1f;
        return t;
    }

    static Text CreatePlainLabel(
        Transform parent,
        string name,
        int fontSize,
        Color color,
        FontStyle style)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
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

    static Sprite RingSprite()
    {
        if (ringSprite != null) return ringSprite;
        int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[size * size];
        float cx = (size - 1) * 0.5f;
        float outer = size * 0.46f;
        float inner = size * 0.32f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - cx;
                float dy = y - cx;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(Mathf.Min(outer + 0.8f - d, d - (inner - 0.8f)));
                px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return ringSprite;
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
