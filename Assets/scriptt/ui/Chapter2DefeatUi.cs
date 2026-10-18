// SPDX-License-Identifier: MIT
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 第二章肉鸽失败：独立结算卡。失败后征途作废。
/// 按钮：返回地图 / 引导加入 Steam 心愿单。不改其它章节的 scene defeat 面板。
/// </summary>
public class Chapter2DefeatUi : MonoBehaviour
{
    public static Chapter2DefeatUi Instance { get; private set; }

    const int CanvasSort = 12100;
    const int UiVersion = 8;
    const float CardW = 520f;
    const float BtnH = 46f;
    static readonly Color Dim = new Color(0.04f, 0.02f, 0.03f, 0.22f);
    static readonly Color Ink = new Color(0.918f, 0.965f, 1f, 1f);
    static readonly Color Muted = new Color(0.745f, 0.843f, 0.922f, 0.72f);
    static readonly Color Hot = new Color(1f, 0.922f, 0.016f, 1f);
    static readonly Color Fail = new Color(1f, 0.42f, 0.32f, 1f);
    static readonly Color CardFill = new Color(0.055f, 0.094f, 0.149f, 0.96f);
    static readonly Color ConfirmInk = new Color(0.102f, 0.078f, 0f, 1f);
    static readonly Color GhostFill = new Color(0.05f, 0.09f, 0.16f, 0.88f);
    static readonly Color GhostLine = new Color(1f, 1f, 1f, 0.22f);

    static Sprite s_round22;
    static Sprite s_round12;

    Canvas canvas;
    CanvasGroup group;
    RectTransform cardRt;
    CanvasGroup cardGroup;
    Image dimImg;
    int builtVersion;
    Text eyebrowText;
    Text titleText;
    Text hintText;
    Text goldText;
    Text wishLabel;
    Text mapLabel;
    Button wishBtn;
    Button mapBtn;
    bool open;
    int lostUnsettledGold;
    Sequence showSeq;
    GameObject frostGo;
    Material frostMat;
    RenderTexture frostRt;
    Vector3 frostBaseScale = Vector3.one;
    float frostAmt;

    public static bool IsOpen => Instance != null && Instance.open;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => Ensure();

    public static Chapter2DefeatUi Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject(nameof(Chapter2DefeatUi));
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<Chapter2DefeatUi>();
        return Instance;
    }

    public static void Show(int unsettledGold = 0)
    {
        Ensure().ShowInternal(unsettledGold);
    }

    public static void Hide()
    {
        if (Instance != null)
            Instance.HideInternal();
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

    void ShowInternal(int unsettledGold)
    {
        lostUnsettledGold = Mathf.Max(0, unsettledGold);
        if (canvas == null || builtVersion != UiVersion)
        {
            if (canvas != null)
                Destroy(canvas.gameObject);
            canvas = null;
            Build();
        }
        RefreshTexts();
        open = true;
        try { MainManager.StopAll(); } catch { /* ignore */ }
        canvas.gameObject.SetActive(true);
        UnityEngine.Cursor.visible = true;
        ButtonTabNavigator.Bind(wishBtn, mapBtn);
        if (group != null)
            group.alpha = 1f;
        CaptureFrostBackdrop();
        try { Chapter2DefeatSfx.Play(); } catch { /* ignore */ }
        PlayHeartbeatAnim();
    }

    void HideInternal()
    {
        open = false;
        ButtonTabNavigator.Clear();
        if (showSeq != null && showSeq.IsActive())
            showSeq.Kill();
        showSeq = null;
        KillBeatTweens();
        try { Chapter2DefeatSfx.Stop(); } catch { /* ignore */ }
        if (group != null)
        {
            DOTween.Kill(group);
            group.alpha = 0f;
        }
        ReleaseFrostBackdrop();
        if (canvas != null)
            canvas.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (showSeq != null && showSeq.IsActive())
            showSeq.Kill();
        showSeq = null;
        KillBeatTweens();
        try { Chapter2DefeatSfx.Stop(); } catch { /* ignore */ }
        ReleaseFrostBackdrop();
        if (Instance == this)
            Instance = null;
    }

    void PlayHeartbeatAnim()
    {
        if (showSeq != null && showSeq.IsActive())
            showSeq.Kill();
        KillBeatTweens();

        if (cardRt != null)
            cardRt.localScale = Vector3.one * 0.62f;
        if (cardGroup != null)
            cardGroup.alpha = 0f;
        if (dimImg != null)
        {
            Color c = Dim;
            c.a = 0f;
            dimImg.color = c;
        }
        SetFrostAmt(0f);

        showSeq = DOTween.Sequence().SetUpdate(true);
        showSeq.Insert(0f, DOTween.To(() => frostAmt, SetFrostAmt, 0.58f, 0.08f).SetEase(Ease.OutQuad));
        if (dimImg != null)
            showSeq.Insert(0f, dimImg.DOFade(Dim.a, 0.12f).SetEase(Ease.OutQuad));

        float[] beats = Chapter2DefeatSfx.BeatTimes;
        for (int i = 0; i < beats.Length; i++)
        {
            int idx = i;
            showSeq.InsertCallback(beats[i], () => PunchBeat(idx));
        }
        showSeq.InsertCallback(Chapter2DefeatSfx.DingTime, SettleAfterDing);
    }

    void PunchBeat(int i)
    {
        if (!open) return;
        float peak = Chapter2DefeatSfx.BeatPeaks[i];
        float rest = i >= Chapter2DefeatSfx.BeatPeaks.Length - 1 ? 1f : 0.94f + i * 0.02f;
        float frostPeak = Mathf.Min(1f, 0.72f + i * 0.08f);
        float frostRest = 0.58f + i * 0.08f;
        float zoom = 1.038f - i * 0.007f;

        if (cardRt != null)
        {
            cardRt.DOKill();
            DOTween.Sequence().SetUpdate(true)
                .Append(cardRt.DOScale(peak, 0.07f).SetEase(Ease.OutQuad))
                .Append(cardRt.DOScale(rest, 0.16f).SetEase(Ease.InOutSine));
        }
        if (i == 0 && cardGroup != null)
        {
            cardGroup.DOKill();
            cardGroup.DOFade(1f, 0.08f).SetUpdate(true);
        }

        DOTween.Kill("Ch2DefeatFrostAmt");
        DOTween.Sequence().SetUpdate(true).SetId("Ch2DefeatFrostAmt")
            .Append(DOTween.To(() => frostAmt, SetFrostAmt, frostPeak, 0.07f).SetEase(Ease.OutQuad))
            .Append(DOTween.To(() => frostAmt, SetFrostAmt, frostRest, 0.18f).SetEase(Ease.InOutSine));

        if (frostGo != null)
        {
            frostGo.transform.DOKill();
            DOTween.Sequence().SetUpdate(true)
                .Append(frostGo.transform.DOScale(frostBaseScale * zoom, 0.07f).SetEase(Ease.OutQuad))
                .Append(frostGo.transform.DOScale(frostBaseScale, 0.2f).SetEase(Ease.InOutSine));
        }
        if (dimImg != null)
        {
            dimImg.DOKill();
            DOTween.Sequence().SetUpdate(true)
                .Append(dimImg.DOFade(0.34f, 0.07f).SetEase(Ease.OutQuad))
                .Append(dimImg.DOFade(Dim.a, 0.18f).SetEase(Ease.InOutSine));
        }
    }

    void SettleAfterDing()
    {
        if (!open) return;
        if (cardRt != null)
        {
            cardRt.DOKill();
            cardRt.DOScale(1f, 0.22f).SetEase(Ease.OutCubic).SetUpdate(true);
        }
        DOTween.Kill("Ch2DefeatFrostAmt");
        DOTween.To(() => frostAmt, SetFrostAmt, 0.9f, 0.4f).SetEase(Ease.OutCubic).SetUpdate(true).SetId("Ch2DefeatFrostAmt");
        if (dimImg != null)
        {
            dimImg.DOKill();
            dimImg.DOFade(0.2f, 0.35f).SetUpdate(true);
        }
    }

    void KillBeatTweens()
    {
        DOTween.Kill("Ch2DefeatFrostAmt");
        if (cardRt != null)
            cardRt.DOKill();
        if (cardGroup != null)
            cardGroup.DOKill();
        if (dimImg != null)
            dimImg.DOKill();
        if (frostGo != null)
            frostGo.transform.DOKill();
    }

    void CaptureFrostBackdrop()
    {
        ReleaseFrostBackdrop();
        Camera cam = Camera.main;
        if (cam == null)
            cam = FindObjectOfType<Camera>();
        if (cam == null)
            return;

        int w = Mathf.Max(160, Screen.width / 6);
        int h = Mathf.Max(90, Screen.height / 6);
        frostRt = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32);
        frostRt.filterMode = FilterMode.Bilinear;
        frostRt.wrapMode = TextureWrapMode.Clamp;
        frostRt.name = "Chapter2DefeatFrostRt";

        RenderTexture prev = cam.targetTexture;
        bool wasEnabled = cam.enabled;
        try
        {
            cam.targetTexture = frostRt;
            cam.Render();
        }
        catch
        {
            ReleaseFrostBackdrop();
            return;
        }
        finally
        {
            cam.targetTexture = prev;
            cam.enabled = wasEnabled;
        }

        Shader sh = Shader.Find("BoomCube/FrostedGlass");
        bool useFrost = sh != null && sh.isSupported;
        if (useFrost)
        {
            frostMat = new Material(sh);
            frostMat.name = "Chapter2DefeatFrostMat";
            frostMat.SetTexture("_MainTex", frostRt);
            frostMat.mainTexture = frostRt;
            frostMat.SetFloat("_BlurSize", 11f);
            frostMat.SetFloat("_NoiseStrength", 0.46f);
            frostMat.SetFloat("_Milk", 0.48f);
            frostMat.SetFloat("_MaxAlpha", 0.92f);
            frostMat.SetColor("_FrostColor", new Color(0.28f, 0.1f, 0.12f, 1f));
            if (frostMat.HasProperty("_Darken"))
                frostMat.SetFloat("_Darken", 0.58f);
            if (frostMat.HasProperty("_MosaicBlocks"))
                frostMat.SetFloat("_MosaicBlocks", 26f);
            if (frostMat.HasProperty("_MosaicStrength"))
                frostMat.SetFloat("_MosaicStrength", 1f);
        }
        else
        {
            Shader fallback = Shader.Find("Unlit/Transparent") ?? Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
            if (fallback == null)
            {
                ReleaseFrostBackdrop();
                return;
            }
            frostMat = new Material(fallback);
            frostMat.name = "Chapter2DefeatFrostFallback";
            if (frostMat.HasProperty("_MainTex"))
                frostMat.SetTexture("_MainTex", frostRt);
            frostMat.mainTexture = frostRt;
            Color c = new Color(0.18f, 0.08f, 0.1f, 0.72f);
            if (frostMat.HasProperty("_Color"))
                frostMat.SetColor("_Color", c);
            frostMat.color = c;
        }

        frostGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
        frostGo.name = "Chapter2DefeatFrost";
        var col = frostGo.GetComponent<Collider>();
        if (col != null)
            Destroy(col);
        frostGo.transform.SetParent(cam.transform, false);
        float z = cam.nearClipPlane + 0.08f;
        frostGo.transform.localPosition = new Vector3(0f, 0f, z);
        frostGo.transform.localRotation = Quaternion.identity;
        float hh;
        float ww;
        if (cam.orthographic)
        {
            hh = cam.orthographicSize * 2.04f;
            ww = hh * cam.aspect;
        }
        else
        {
            hh = 2f * z * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            ww = hh * cam.aspect;
        }
        frostBaseScale = new Vector3(ww * 1.02f, hh * 1.02f, 1f);
        frostGo.transform.localScale = frostBaseScale;
        var mr = frostGo.GetComponent<MeshRenderer>();
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        mr.sharedMaterial = frostMat;
        SetFrostAmt(0f);
    }

    void SetFrostAmt(float v)
    {
        frostAmt = Mathf.Clamp01(v);
        if (frostMat == null)
            return;
        if (frostMat.HasProperty("_FrostAmount"))
        {
            frostMat.SetFloat("_FrostAmount", frostAmt);
            return;
        }
        Color c = new Color(0.16f, 0.06f, 0.08f, 0.78f * frostAmt);
        if (frostMat.HasProperty("_Color"))
            frostMat.SetColor("_Color", c);
        frostMat.color = c;
    }

    void ReleaseFrostBackdrop()
    {
        if (frostGo != null)
        {
            frostGo.transform.DOKill();
            Destroy(frostGo);
            frostGo = null;
        }
        if (frostMat != null)
        {
            Destroy(frostMat);
            frostMat = null;
        }
        if (frostRt != null)
        {
            frostRt.Release();
            Destroy(frostRt);
            frostRt = null;
        }
        frostAmt = 0f;
    }

    void RefreshTexts()
    {
        Font titleFont = LocalizationManager.GetCurrentOsFont(40);
        Font bodyFont = LocalizationManager.GetCurrentOsFont(22);
        Font btnFont = LocalizationManager.GetCurrentOsFont(18);
        if (eyebrowText != null)
        {
            UiNumberFont.Apply(eyebrowText);
            eyebrowText.text = Loc("Chapter2_DefeatEyebrow", "RUN FAILED");
        }
        if (titleText != null)
        {
            if (titleFont != null) titleText.font = titleFont;
            titleText.text = Loc("Chapter2_DefeatTitle", "征途失败");
        }
        if (goldText != null)
        {
            if (bodyFont != null) goldText.font = bodyFont;
            goldText.fontSize = 22;
            goldText.color = Hot;
            goldText.text = string.Format(
                Loc("Chapter2_DefeatUnsettled", "可惜，{0} 金币未结算"),
                lostUnsettledGold);
        }
        if (hintText != null)
        {
            if (bodyFont != null) hintText.font = bodyFont;
            hintText.text = Loc("Chapter2_DefeatHint", "失败后征途作废，可加入心愿单关注完整版");
        }
        if (wishLabel != null)
        {
            if (btnFont != null) wishLabel.font = btnFont;
            wishLabel.fontSize = 18;
            wishLabel.text = Loc("Achievement_DemoAddWishlist", "加入心愿单");
        }
        if (mapLabel != null)
        {
            if (btnFont != null) mapLabel.font = btnFont;
            mapLabel.fontSize = 18;
            mapLabel.text = Loc("Chapter2_SectionBack", "返回");
        }
    }

    void OnWishlist()
    {
        if (!open) return;
        UiButtonClickSfx.PlayClick();
        DemoGate.OpenWishlistPage();
    }

    void OnBackToMap()
    {
        if (!open) return;
        UiButtonClickSfx.PlayClick();
        RoguelikeMap.ResetRun(clearSkills: false);
        Chapter2SectionComplete.ClearLatch();
        HideInternal();
        HtmlStyleLevelSelect.ShowChapter2Map();
    }

    void Build()
    {
        var root = new GameObject("Chapter2DefeatCanvas", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = CanvasSort;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();
        group = root.AddComponent<CanvasGroup>();
        Stretch(root.GetComponent<RectTransform>());

        dimImg = Img(root.transform, "Dim", Dim);
        Stretch(dimImg.rectTransform);
        dimImg.raycastTarget = true;

        var cardGo = new GameObject("DefeatCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter), typeof(Shadow), typeof(CanvasGroup));
        cardGo.transform.SetParent(root.transform, false);
        cardRt = cardGo.GetComponent<RectTransform>();
        cardGroup = cardGo.GetComponent<CanvasGroup>();
        cardGroup.alpha = 0f;
        cardRt.anchorMin = cardRt.anchorMax = cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(CardW, 360f);
        PaintSliced(cardGo.GetComponent<Image>(), Round22(), CardFill);
        var shadow = cardGo.GetComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
        shadow.effectDistance = new Vector2(0f, -10f);

        var vlg = cardGo.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(28, 28, 26, 24);
        vlg.spacing = 16f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var fitter = cardGo.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var head = Pane(cardRt, "Head", 86f);
        var headV = head.gameObject.AddComponent<VerticalLayoutGroup>();
        headV.spacing = 4f;
        headV.childAlignment = TextAnchor.MiddleCenter;
        headV.childControlWidth = true;
        headV.childControlHeight = true;
        headV.childForceExpandWidth = true;
        eyebrowText = UiText(head, "Eyebrow", 13, Fail, TextAnchor.MiddleCenter);
        LayoutH(eyebrowText.gameObject, 20f);
        titleText = UiText(head, "Title", 36, Color.white, TextAnchor.MiddleCenter);
        titleText.fontStyle = FontStyle.Bold;
        LayoutH(titleText.gameObject, 50f);

        var goldPane = Pane(cardRt, "GoldPane", 64f);
        PaintSliced(goldPane.GetComponent<Image>(), Round12(), new Color(0.18f, 0.08f, 0.04f, 0.88f));
        var goldV = goldPane.gameObject.AddComponent<VerticalLayoutGroup>();
        goldV.padding = new RectOffset(16, 16, 12, 12);
        goldV.childAlignment = TextAnchor.MiddleCenter;
        goldV.childControlWidth = true;
        goldV.childControlHeight = true;
        goldText = UiText(goldPane, "Gold", 22, Hot, TextAnchor.MiddleCenter);
        goldText.fontStyle = FontStyle.Bold;
        goldText.horizontalOverflow = HorizontalWrapMode.Wrap;
        LayoutH(goldText.gameObject, 40f);

        var hintPane = Pane(cardRt, "HintPane", 56f);
        PaintSliced(hintPane.GetComponent<Image>(), Round12(), new Color(1f, 1f, 1f, 0.045f));
        var hintV = hintPane.gameObject.AddComponent<VerticalLayoutGroup>();
        hintV.padding = new RectOffset(16, 16, 14, 14);
        hintV.childAlignment = TextAnchor.MiddleCenter;
        hintV.childControlWidth = true;
        hintV.childControlHeight = true;
        hintText = UiText(hintPane, "Hint", 16, Muted, TextAnchor.MiddleCenter);
        hintText.horizontalOverflow = HorizontalWrapMode.Wrap;
        LayoutH(hintText.gameObject, 28f);

        var btns = Pane(cardRt, "Btns", BtnH);
        var hlg = btns.gameObject.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 16f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        mapBtn = MakeButton(btns, "Map", GhostFill, Ink, out mapLabel, false);
        mapBtn.onClick.AddListener(OnBackToMap);
        wishBtn = MakeButton(btns, "Wish", Hot, ConfirmInk, out wishLabel, true);
        wishBtn.onClick.AddListener(OnWishlist);

        canvas.gameObject.SetActive(false);
        builtVersion = UiVersion;
    }

    static Button MakeButton(Transform parent, string name, Color fill, Color ink, out Text label, bool primary)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var le = go.GetComponent<LayoutElement>();
        le.minHeight = BtnH;
        le.preferredHeight = BtnH;
        le.flexibleWidth = 1f;
        le.minWidth = 0f;
        le.preferredWidth = 0f;
        var img = go.GetComponent<Image>();
        PaintSliced(img, Round12(), fill);
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;
        Outline ol = go.AddComponent<Outline>();
        Color lineOff;
        Color lineOn;
        Color fillOn;
        Color inkOn;
        if (primary)
        {
            lineOff = new Color(Hot.r, Hot.g, Hot.b, 0.28f);
            lineOn = new Color(0f, 0.941f, 1f, 1f);
            fillOn = new Color(1f, 0.82f, 0.08f, 1f);
            inkOn = ConfirmInk;
        }
        else
        {
            lineOff = GhostLine;
            lineOn = Hot;
            fillOn = new Color(0.12f, 0.2f, 0.32f, 0.96f);
            inkOn = Color.white;
        }
        ol.effectColor = lineOff;
        ol.effectDistance = new Vector2(1.2f, -1.2f);
        label = UiText(go.transform, "L", 18, ink, TextAnchor.MiddleCenter);
        Stretch(label.rectTransform);
        label.fontStyle = FontStyle.Bold;
        label.raycastTarget = false;
        DialogButtonVisual.Bind(btn, img, label, fill, fillOn, ink, inkOn, ol, lineOff, lineOn)
            ?.WithStrongFocus();
        return btn;
    }

    static RectTransform Pane(Transform parent, string name, float height)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var le = go.GetComponent<LayoutElement>();
        le.minHeight = height;
        le.preferredHeight = height;
        le.flexibleWidth = 1f;
        var img = go.GetComponent<Image>();
        img.color = Color.clear;
        img.raycastTarget = false;
        return go.GetComponent<RectTransform>();
    }

    static void LayoutH(GameObject go, float h)
    {
        var le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        le.minHeight = h;
        le.preferredHeight = h;
        le.flexibleWidth = 1f;
    }

    static string Loc(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        if (string.IsNullOrEmpty(t) || t == key) return fallback;
        return t;
    }

    static Image Img(Transform parent, string name, Color c)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = c;
        img.raycastTarget = true;
        return img;
    }

    static Text UiText(Transform parent, string name, int size, Color c, TextAnchor anchor)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.fontSize = size;
        t.color = c;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        Font font = LocalizationManager.GetCurrentOsFont(size);
        if (font != null) t.font = font;
        return t;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static void PaintSliced(Image img, Sprite sprite, Color color)
    {
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        img.pixelsPerUnitMultiplier = 1f;
    }

    static Sprite Round22()
    {
        if (s_round22 == null) s_round22 = MakeRound(64, 18);
        return s_round22;
    }

    static Sprite Round12()
    {
        if (s_round12 == null) s_round12 = MakeRound(64, 12);
        return s_round12;
    }

    static Sprite MakeRound(int size, int radius)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[size * size];
        float r = radius;
        float max = size - 1f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = 0f;
                float dy = 0f;
                if (x < r && y < r) { dx = r - x; dy = r - y; }
                else if (x > max - r && y < r) { dx = x - (max - r); dy = r - y; }
                else if (x < r && y > max - r) { dx = r - x; dy = y - (max - r); }
                else if (x > max - r && y > max - r) { dx = x - (max - r); dy = y - (max - r); }
                byte a = 255;
                if (dx != 0f || dy != 0f)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    a = d <= r - 0.6f ? (byte)255 : d >= r + 0.6f ? (byte)0 : (byte)Mathf.Clamp(Mathf.RoundToInt((r + 0.6f - d) / 1.2f * 255f), 0, 255);
                }
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        sp.name = "Chapter2DefeatRound" + radius;
        return sp;
    }
}
