// SPDX-License-Identifier: MIT
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 第 2 关：第一组落地后出 toast；底边 2 秒进度条走完后再出「继续」。
/// </summary>
public class Level2ClearHintUi : MonoBehaviour
{
    static readonly Color ToastFill = new Color(0.06f, 0.08f, 0.16f, 0.94f);
    static readonly Color ToastBorder = new Color(0.45f, 0.92f, 1f, 1f);
    static readonly Color ProgressTrack = new Color(0.45f, 0.92f, 1f, 0.22f);
    static readonly Color DimFill = new Color(0f, 0f, 0f, 0.72f);
    const float DefaultProgressDur = 2f;
    const float ProgressHeight = 3f;
    const float ToastWidth = 980f;
    const float ToastHeightMin = 120f;
    const float ToastHeightMax = 480f;
    const float TextPadX = 24f;
    const float TextPadY = 16f;
    const float IconSize = 96f;
    const float IconGap = 18f;

    static Level2ClearHintUi instance;
    static Sprite whiteSprite;

    GameObject root;
    GameObject dimGo;
    GameObject continueBtn;
    RectTransform toastRt;
    RectTransform progressFillRt;
    Text toastLabel;
    Text buttonLabel;
    Text enterHintLabel;
    Action onContinue;
    string bodyLocKey = "Info_yindi_Level2Clear";
    string bodyFallback = "像经典俄罗斯方块一样，把相同的方块凑成一排就能消除，推进过关进度";
    string[] bodyKeyActions;
    Sprite bodyIcon;
    Image bodyIconImage;
    bool dimBackdrop = true;
    float progressDur = DefaultProgressDur;
    bool visible;
    bool busy;
    bool waitingForProgress;
    float progressT;
    float ignoreInputUntil;

    public static bool IsVisible =>
        instance != null && instance.visible && instance.root != null && instance.root.activeInHierarchy;

    public static void Show(Action onContinue)
    {
        Show(onContinue, "Info_yindi_Level2Clear",
            "像经典俄罗斯方块一样，把相同的方块凑成一排就能消除，推进过关进度");
    }

    public static void Show(Action onContinue, string locKey, string fallback, params string[] keyActions)
    {
        Show(onContinue, locKey, fallback, true, keyActions);
    }

    public static void Show(Action onContinue, string locKey, string fallback, bool dimBackdrop, params string[] keyActions)
    {
        Show(onContinue, locKey, fallback, dimBackdrop, DefaultProgressDur, keyActions);
    }

    public static void Show(
        Action onContinue,
        string locKey,
        string fallback,
        bool dimBackdrop,
        float progressSeconds,
        params string[] keyActions)
    {
        if (instance == null)
        {
            var go = new GameObject("Level2ClearHintUi");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<Level2ClearHintUi>();
        }
        instance.bodyLocKey = string.IsNullOrEmpty(locKey) ? "Info_yindi_Level2Clear" : locKey;
        instance.bodyFallback = fallback;
        instance.bodyKeyActions = keyActions;
        instance.bodyIcon = pendingIcon;
        pendingIcon = null;
        instance.dimBackdrop = dimBackdrop;
        instance.progressDur = Mathf.Max(0.05f, progressSeconds);
        instance.ShowInternal(onContinue);
    }

    static Sprite pendingIcon;

    /// <summary>带一张贴图的进度条强提示。其它提示不受影响。</summary>
    public static void ShowWithIcon(Action onContinue, string locKey, string fallback, Sprite icon)
    {
        pendingIcon = icon;
        Show(onContinue, locKey, fallback);
    }

    public static void Hide()
    {
        if (instance == null)
            return;
        instance.HideInternal();
    }

    public static bool TryGetToastScreenPoint(out Vector2 screen)
    {
        screen = default;
        if (instance == null || instance.toastRt == null || !instance.visible)
            return false;
        Canvas canvas = instance.toastRt.GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
        screen = RectTransformUtility.WorldToScreenPoint(cam, instance.toastRt.position);
        return true;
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
        if (!visible || busy || root == null || !root.activeInHierarchy)
            return;
        if (PauseMenuUi.IsOpen)
            return;

        if (waitingForProgress)
        {
            progressT += Time.unscaledDeltaTime / progressDur;
            if (progressT >= 1f)
            {
                progressT = 1f;
                waitingForProgress = false;
                SetProgress(1f);
                if (continueBtn != null)
                {
                    continueBtn.SetActive(true);
                    SelectContinueButton();
                }
                ignoreInputUntil = Time.unscaledTime + 0.15f;
            }
            else
            {
                SetProgress(progressT);
            }
            return;
        }

        if (Time.unscaledTime < ignoreInputUntil)
            return;
        if (!PressedEnter())
            return;
        OnContinueClicked();
    }

    static bool PressedEnter()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                return true;
        }
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
    }

    static void SelectContinueButton(GameObject btn = null)
    {
        if (EventSystem.current == null)
            return;
        GameObject target = btn != null ? btn : (instance != null ? instance.continueBtn : null);
        if (target == null || !target.activeInHierarchy)
            return;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(target);
    }

    void ShowInternal(Action callback)
    {
        onContinue = callback;
        busy = false;
        waitingForProgress = true;
        progressT = 0f;
        ignoreInputUntil = float.PositiveInfinity;
        EnsureEventSystem();
        if (root == null)
            BuildUi();
        if (dimGo != null)
            dimGo.SetActive(dimBackdrop);
        SetProgress(0f);
        if (continueBtn != null)
            continueBtn.SetActive(false);
        root.SetActive(true);
        bool wasVisible = visible;
        visible = true;
        if (!wasVisible)
            HintOverlayAudio.Pause();
        ApplyLocalizedTexts();
        UiButtonClickSfx.PlayPopupAppear();
    }

    void HideInternal()
    {
        bool wasVisible = visible;
        visible = false;
        busy = false;
        waitingForProgress = false;
        progressT = 0f;
        onContinue = null;
        if (root != null)
            root.SetActive(false);
        if (wasVisible)
            HintOverlayAudio.Resume();
    }

    void BuildUi()
    {
        root = new GameObject("Level2ClearHintCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(root);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30100;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        var rt = root.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var dimGo = new GameObject("Dim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        dimGo.transform.SetParent(root.transform, false);
        this.dimGo = dimGo;
        var dimRt = dimGo.GetComponent<RectTransform>();
        dimRt.anchorMin = Vector2.zero;
        dimRt.anchorMax = Vector2.one;
        dimRt.offsetMin = Vector2.zero;
        dimRt.offsetMax = Vector2.zero;
        var dimImg = dimGo.GetComponent<Image>();
        dimImg.sprite = WhiteSprite();
        dimImg.color = DimFill;
        dimImg.raycastTarget = true;

        var toastGo = new GameObject("Toast", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        toastGo.transform.SetParent(root.transform, false);
        toastRt = toastGo.GetComponent<RectTransform>();
        toastRt.anchorMin = new Vector2(0.5f, 1f);
        toastRt.anchorMax = new Vector2(0.5f, 1f);
        toastRt.pivot = new Vector2(0.5f, 1f);
        toastRt.anchoredPosition = new Vector2(0f, -120f);
        toastRt.sizeDelta = new Vector2(ToastWidth, ToastHeightMin);
        var toastImg = toastGo.GetComponent<Image>();
        toastImg.sprite = WhiteSprite();
        toastImg.color = ToastFill;
        toastImg.raycastTarget = false;
        var toastOutline = toastGo.AddComponent<Outline>();
        toastOutline.effectColor = ToastBorder;
        toastOutline.effectDistance = new Vector2(2f, -2f);

        toastLabel = CreateLabel(
            toastGo.transform, "Text", 28, Vector2.zero, Vector2.zero,
            Vector2.zero, Vector2.one, Color.white, FontStyle.Bold, stretch: true, wrap: true);

        var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        iconGo.transform.SetParent(toastGo.transform, false);
        var iconRt = iconGo.GetComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0f, 0.5f);
        iconRt.anchorMax = new Vector2(0f, 0.5f);
        iconRt.pivot = new Vector2(0f, 0.5f);
        iconRt.anchoredPosition = new Vector2(TextPadX, ProgressHeight * 0.5f);
        iconRt.sizeDelta = new Vector2(IconSize, IconSize);
        bodyIconImage = iconGo.GetComponent<Image>();
        bodyIconImage.preserveAspect = true;
        bodyIconImage.raycastTarget = false;
        iconGo.SetActive(false);

        var trackGo = new GameObject("ProgressTrack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        trackGo.transform.SetParent(toastGo.transform, false);
        var trackRt = trackGo.GetComponent<RectTransform>();
        trackRt.anchorMin = new Vector2(0f, 0f);
        trackRt.anchorMax = new Vector2(1f, 0f);
        trackRt.pivot = new Vector2(0.5f, 0f);
        trackRt.anchoredPosition = Vector2.zero;
        trackRt.sizeDelta = new Vector2(0f, ProgressHeight);
        var trackImg = trackGo.GetComponent<Image>();
        trackImg.sprite = WhiteSprite();
        trackImg.color = ProgressTrack;
        trackImg.raycastTarget = false;

        var fillGo = new GameObject("ProgressFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fillGo.transform.SetParent(trackGo.transform, false);
        progressFillRt = fillGo.GetComponent<RectTransform>();
        progressFillRt.anchorMin = Vector2.zero;
        progressFillRt.anchorMax = new Vector2(0f, 1f);
        progressFillRt.pivot = new Vector2(0f, 0.5f);
        progressFillRt.offsetMin = Vector2.zero;
        progressFillRt.offsetMax = Vector2.zero;
        var fillImg = fillGo.GetComponent<Image>();
        fillImg.sprite = WhiteSprite();
        fillImg.color = ToastBorder;
        fillImg.raycastTarget = false;

        continueBtn = new GameObject("ContinueBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        continueBtn.transform.SetParent(root.transform, false);
        continueBtn.SetActive(false);
        var btnRt = continueBtn.GetComponent<RectTransform>();
        GuideContinueButtonStyle.PlaceAndStyle(btnRt);
        var btn = continueBtn.GetComponent<Button>();
        btn.onClick.AddListener(OnContinueClicked);
        buttonLabel = GuideContinueButtonStyle.GetLabel(btnRt);
        enterHintLabel = GuideContinueButtonStyle.GetHint(btnRt);
    }

    void ApplyLocalizedTexts()
    {
        Font font = LocalizationManager.GetCurrentOsFont(28);
        if (toastLabel != null)
        {
            toastLabel.font = font;
            toastLabel.text = FormatBody(Loc(bodyLocKey, bodyFallback));
            ApplyBodyIcon();
            FitToastToText();
        }
        if (continueBtn != null)
            GuideContinueButtonStyle.RefreshTexts(continueBtn.GetComponent<RectTransform>());
    }

    void FitToastToText()
    {
        if (toastRt == null || toastLabel == null)
            return;

        bool hasIcon = bodyIconImage != null && bodyIconImage.gameObject.activeSelf;
        float iconSpace = hasIcon ? IconSize + IconGap : 0f;
        var labelRt = toastLabel.rectTransform;
        labelRt.offsetMin = new Vector2(TextPadX + iconSpace, TextPadY);
        labelRt.offsetMax = new Vector2(-TextPadX, -TextPadY);
        toastLabel.alignment = hasIcon ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;

        toastRt.sizeDelta = new Vector2(ToastWidth, ToastHeightMin);
        Canvas.ForceUpdateCanvases();

        float textWidth = Mathf.Max(1f, ToastWidth - TextPadX * 2f - iconSpace);
        float preferred = toastLabel.preferredHeight;
        if (preferred <= 0.01f)
        {
            TextGenerator gen = toastLabel.cachedTextGeneratorForLayout;
            var settings = toastLabel.GetGenerationSettings(new Vector2(textWidth, 0f));
            preferred = gen.GetPreferredHeight(toastLabel.text, settings) / toastLabel.pixelsPerUnit;
        }

        float needed = preferred + TextPadY * 2f + ProgressHeight;
        if (hasIcon)
            needed = Mathf.Max(needed, IconSize + TextPadY * 2f + ProgressHeight);
        float h = Mathf.Clamp(needed, ToastHeightMin, ToastHeightMax);
        toastRt.sizeDelta = new Vector2(ToastWidth, h);
    }

    void SetProgress(float t)
    {
        if (progressFillRt == null)
            return;
        t = Mathf.Clamp01(t);
        progressFillRt.anchorMin = Vector2.zero;
        progressFillRt.anchorMax = new Vector2(t, 1f);
        progressFillRt.offsetMin = Vector2.zero;
        progressFillRt.offsetMax = Vector2.zero;
    }

    void OnContinueClicked()
    {
        if (!visible || busy || waitingForProgress)
            return;
        if (Time.unscaledTime < ignoreInputUntil)
            return;
        busy = true;
        Action cb = onContinue;
        onContinue = null;
        UiButtonClickSfx.PlayClick();
        UiButtonClickSfx.PlayPopupFly();
        if (PlayerController.Instance != null)
            PlayerController.Instance.SuppressDropUntilKeyRelease();
        cb?.Invoke();
        HideInternal();
    }

    static string Loc(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        return string.IsNullOrEmpty(t) || t == key ? fallback : t;
    }

    string FormatBody(string template)
    {
        if (string.IsNullOrEmpty(template) || bodyKeyActions == null || bodyKeyActions.Length == 0)
            return template;
        var glyphs = new object[bodyKeyActions.Length];
        for (int i = 0; i < bodyKeyActions.Length; i++)
            glyphs[i] = GameUtils.GetKeyDisplaySymbol(bodyKeyActions[i]);
        try
        {
            return string.Format(template, glyphs);
        }
        catch
        {
            return template;
        }
    }

    static void EnsureEventSystem()
    {
        if (EventSystem.current != null)
            return;
        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        DontDestroyOnLoad(es);
    }

    static Sprite WhiteSprite()
    {
        if (whiteSprite != null)
            return whiteSprite;
        Texture2D tex = Texture2D.whiteTexture;
        whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        return whiteSprite;
    }

    /// <summary>把场景里的引导「下一步」改成与后续关卡蒙层「继续」同一套样式。</summary>
    public static void ApplyContinueButtonStyle(RectTransform btnRt)
    {
        if (btnRt == null)
            return;

        GameObject visibilityRoot = null;
        GuideHighlight gh = btnRt.GetComponentInParent<GuideHighlight>();
        if (gh != null)
            visibilityRoot = gh.gameObject;

        RectTransform host = EnsureGuideContinueHost(btnRt, visibilityRoot);
        if (host != null && btnRt.parent != host)
            btnRt.SetParent(host, false);
        if (host != null)
            host.gameObject.SetActive(true);

        GuideContinueButtonStyle.PlaceAndStyle(btnRt);
    }

    static RectTransform continueHostRt;

    public static void ApplyContinueButtonStyle(RectTransform btnRt, GameObject visibilityRoot)
    {
        ApplyContinueButtonStyle(btnRt);
        BindContinueHostSync(btnRt, visibilityRoot);
    }

    static void BindContinueHostSync(RectTransform btnRt, GameObject visibilityRoot)
    {
        if (continueHostRt == null)
            return;
        var sync = continueHostRt.GetComponent<GuideContinueHostSync>();
        if (sync == null)
            sync = continueHostRt.gameObject.AddComponent<GuideContinueHostSync>();
        if (visibilityRoot == null)
        {
            GuideHighlight gh = btnRt != null ? btnRt.GetComponentInParent<GuideHighlight>() : null;
            visibilityRoot = gh != null ? gh.gameObject : sync.yindao;
        }
        sync.yindao = visibilityRoot;
        sync.button = btnRt != null ? btnRt.gameObject : null;
    }

    static RectTransform EnsureGuideContinueHost(RectTransform btnRt, GameObject visibilityRoot)
    {
        if (continueHostRt != null)
        {
            ConfigureContinueHost(continueHostRt, btnRt, visibilityRoot);
            return continueHostRt;
        }

        GameObject existingGo = GameObject.Find("GuideContinueHost");
        Transform existing = existingGo != null ? existingGo.transform : null;
        if (existing == null && visibilityRoot != null)
            existing = visibilityRoot.transform.Find("GuideContinueHost");
        if (existing == null && btnRt != null)
        {
            GuideHighlight gh = btnRt.GetComponentInParent<GuideHighlight>();
            if (gh != null)
                existing = gh.transform.Find("GuideContinueHost");
        }

        RectTransform rt;
        if (existing != null)
        {
            existing.SetParent(null, false);
            rt = existing as RectTransform;
            if (rt == null)
                rt = existing.gameObject.AddComponent<RectTransform>();
        }
        else
        {
            var go = new GameObject("GuideContinueHost", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            rt = go.GetComponent<RectTransform>();
        }

        continueHostRt = rt;
        ConfigureContinueHost(rt, btnRt, visibilityRoot);
        return rt;
    }

    static void ConfigureContinueHost(RectTransform rt, RectTransform btnRt, GameObject visibilityRoot)
    {
        if (rt == null)
            return;

        if (rt.parent != null)
            rt.SetParent(null, false);

        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;

        var canvas = rt.GetComponent<Canvas>();
        if (canvas == null)
            canvas = rt.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 32767;

        var scaler = rt.GetComponent<CanvasScaler>();
        if (scaler == null)
            scaler = rt.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;

        if (rt.GetComponent<GraphicRaycaster>() == null)
            rt.gameObject.AddComponent<GraphicRaycaster>();

        BindContinueHostSync(btnRt, visibilityRoot);
    }

    static Text CreateLabel(
        Transform parent,
        string name,
        int fontSize,
        Vector2 anchoredPos,
        Vector2 size,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Color color,
        FontStyle style,
        bool stretch = false,
        bool wrap = false)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        if (stretch)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(TextPadX, TextPadY);
            rt.offsetMax = new Vector2(-TextPadX, -TextPadY);
        }
        else
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = (anchorMin + anchorMax) * 0.5f;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
        }

        var label = go.GetComponent<Text>();
        label.font = LocalizationManager.GetCurrentOsFont(fontSize);
        label.fontSize = fontSize;
        label.fontStyle = style;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = color;
        label.raycastTarget = false;
        label.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.supportRichText = false;
        return label;
    }

    void ApplyBodyIcon()
    {
        if (bodyIconImage == null)
            return;
        bool on = bodyIcon != null;
        bodyIconImage.gameObject.SetActive(on);
        if (!on)
            return;
        bodyIconImage.sprite = bodyIcon;
        bodyIconImage.color = Color.white;
    }
}

class GuideContinueHostSync : MonoBehaviour
{
    public GameObject yindao;
    public GameObject button;
    GraphicRaycaster raycaster;

    void Awake()
    {
        raycaster = GetComponent<GraphicRaycaster>();
    }

    void LateUpdate()
    {
        if (button == null)
            return;

        bool yindaoOn = yindao == null || yindao.activeInHierarchy;
        if (!yindaoOn && button.activeSelf)
            button.SetActive(false);

        if (raycaster == null)
            raycaster = GetComponent<GraphicRaycaster>();
        if (raycaster != null)
            raycaster.enabled = button.activeInHierarchy;
    }
}
