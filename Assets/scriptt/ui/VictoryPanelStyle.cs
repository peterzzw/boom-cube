// SPDX-License-Identifier: MIT
using System.Collections.Generic;
using TMPro;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>通关弹窗运行时收成 demo 样式：正中卡片、成就 + 金币余额/本场获得。不改场景 YAML。</summary>
public static class VictoryPanelStyle
{
    const string CardName = "VictoryCard";
    const float CardW = 560f;

    static readonly Color Overlay = new Color(0.008f, 0.024f, 0.055f, 0.48f);
    static readonly Color CardFill = new Color(0.055f, 0.094f, 0.149f, 0.96f);
    static readonly Color CardLine = new Color(0f, 0.941f, 1f, 0.28f);
    static readonly Color Boom = new Color(0f, 0.941f, 1f, 1f);
    static readonly Color Cube = new Color(0f, 0.867f, 0.094f, 1f);
    static readonly Color Hot = new Color(1f, 0.922f, 0.016f, 1f);
    static readonly Color Muted = new Color(0.745f, 0.843f, 0.922f, 0.62f);
    static readonly Color DockFill = new Color(0.22f, 0.18f, 0.04f, 0.82f);
    static readonly Color DockLine = new Color(1f, 0.922f, 0.016f, 0.38f);
    static readonly Color GhostLine = new Color(0f, 0.941f, 1f, 0.62f);
    static readonly Color GhostFill = new Color(0.07f, 0.13f, 0.21f, 0.96f);
    static readonly Color GhostInk = new Color(0.88f, 0.98f, 1f, 1f);
    static readonly Color NextFill = new Color(1f, 0.922f, 0.016f, 1f);
    static readonly Color NextInk = new Color(0.102f, 0.078f, 0f, 1f);
    static readonly Color NextRing = new Color(1f, 0.96f, 0.55f, 0.95f);
    static readonly Color Fail = new Color(1f, 0.42f, 0.32f, 1f);

    static Sprite s_round22;
    static Sprite s_round14;
    static Sprite s_round12;
    static Sprite s_yellowRound;
    static Sprite s_ghostRound;
    static Sprite s_accent;
    static Sprite s_white;
    static GameObject s_screenDim;
    static TextMeshProUGUI s_balanceValue;

    const int ScreenDimSort = 15000;
    const int VictoryPanelSort = 15010;

    public static void Apply(Transform victoryRoot)
    {
        if (victoryRoot == null) return;

        DimOverlay(victoryRoot);
        Transform start = victoryRoot.Find("start");
        if (start == null) start = victoryRoot;

        HideQuiet(start, "VictoryIcon");
        HideQuiet(start, "StarStampAnimator ");
        HideQuiet(start, "StarStampAnimator");
        HideQuiet(start, "leftTIME");
        HideQuiet(start, "rightTIME");
        Transform stray = DirectChild(start, "Image");
        if (stray != null)
            stray.gameObject.SetActive(false);

        RectTransform card = EnsureCard(start);
        victoryRemark remark = victoryRoot.GetComponent<victoryRemark>();
        if (remark == null)
            remark = victoryRoot.GetComponentInChildren<victoryRemark>(true);

        MoveIntoCard(card, DirectChild(start, "Image (1)"));
        MoveIntoCard(card, DirectChild(start, "Image (2)"));
        MoveIntoCard(card, DirectChild(start, "bu"));

        Transform ach = card.Find("Image (1)") ?? DirectChild(start, "Image (1)");
        Transform stats = card.Find("Image (2)") ?? DirectChild(start, "Image (2)");
        Transform bu = card.Find("bu") ?? DirectChild(start, "bu");

        StyleAchievements(ach as RectTransform, remark);
        StyleScoreDock(stats as RectTransform, remark);
        StyleButtons(bu as RectTransform);
        RefreshTitles(card);
        ApplyNumberFonts(remark);
        LayoutRebuilder.ForceRebuildLayoutImmediate(card);
        DOVirtual.DelayedCall(0f, () => Restyle(bu as RectTransform, stats as RectTransform, remark)).SetUpdate(true);
        DOVirtual.DelayedCall(0.12f, () => Restyle(bu as RectTransform, stats as RectTransform, remark)).SetUpdate(true);
        DOVirtual.DelayedCall(0.28f, () => Restyle(bu as RectTransform, stats as RectTransform, remark)).SetUpdate(true);
    }

    /// <summary>失败弹窗收成与通关卡同一套卡片：青描边、黄主按钮、幽灵次按钮。不改场景 YAML。</summary>
    public static void ApplyDefeat(Transform defeatRoot)
    {
        if (defeatRoot == null) return;

        DimOverlay(defeatRoot);
        HideQuiet(defeatRoot, "bg");
        HideQuiet(defeatRoot, "Text (TMP)");
        HideQuiet(defeatRoot, "Image (1)");
        HideQuiet(defeatRoot, "Image");

        RectTransform card = EnsureCard(defeatRoot);
        RectTransform wish = EnsureDefeatWishlist(card);
        RectTransform bu = EnsureDefeatButtons(card);
        Transform retry = FindNamed(defeatRoot, "try");
        Transform home = FindNamed(defeatRoot, "bmain");
        if (retry != null)
            retry.SetParent(bu, false);
        if (home != null)
            home.SetParent(bu, false);

        Transform head = card.Find("Head");
        if (head != null)
            wish.SetSiblingIndex(head.GetSiblingIndex() + 1);
        bu.SetAsLastSibling();

        StyleDefeatWishlist(wish);
        StyleDefeatButtons(bu, retry as RectTransform, home as RectTransform);
        RefreshDefeatTitles(card);
        LayoutRebuilder.ForceRebuildLayoutImmediate(card);
        DOVirtual.DelayedCall(0f, () =>
        {
            StyleDefeatWishlist(wish);
            StyleDefeatButtons(bu, retry as RectTransform, home as RectTransform);
        }).SetUpdate(true);
        DOVirtual.DelayedCall(0.12f, () =>
        {
            StyleDefeatWishlist(wish);
            StyleDefeatButtons(bu, retry as RectTransform, home as RectTransform);
        }).SetUpdate(true);
    }

    static void Restyle(RectTransform bu, RectTransform stats, victoryRemark remark)
    {
        if (stats != null)
            StyleScoreDock(stats, remark);
        if (bu != null)
            StyleButtons(bu);
    }

    public static void StyleEmptyState(GameObject textbox)
    {
        if (textbox == null) return;
        for (int i = 0; i < textbox.transform.childCount; i++)
        {
            var img = textbox.transform.GetChild(i).GetComponent<Image>();
            if (img != null)
                img.gameObject.SetActive(false);
        }

        var tmp = textbox.GetComponent<TextMeshProUGUI>();
        if (tmp == null) return;
        LocalizationManager.ApplyFont(tmp, LocalizationManager.GetCurrentFont());
        tmp.text = Loc("Info_achievement_text_no", "本局暂无新成就");
        tmp.fontSize = 14f;
        tmp.color = Muted;
        tmp.enableAutoSizing = false;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableWordWrapping = true;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        var rt = tmp.rectTransform;
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.offsetMin = new Vector2(16f, 8f);
        rt.offsetMax = new Vector2(-16f, -36f);
        rt.localScale = Vector3.one;
    }

    static void DimOverlay(Transform victoryRoot)
    {
        Image overlay = victoryRoot.GetComponent<Image>();
        if (overlay != null)
        {
            overlay.color = Overlay;
            overlay.raycastTarget = true;
        }
    }

    public static void PresentOverlay(Transform victoryRoot)
    {
        ShowScreenDim();
        LevelScorePanel.HideForVictoryOverlay();

        if (victoryRoot == null) return;
        Canvas c = victoryRoot.GetComponent<Canvas>();
        if (c == null)
            c = victoryRoot.gameObject.AddComponent<Canvas>();
        c.enabled = true;
        c.overrideSorting = true;
        c.sortingOrder = VictoryPanelSort;
        if (victoryRoot.GetComponent<GraphicRaycaster>() == null)
            victoryRoot.gameObject.AddComponent<GraphicRaycaster>();
    }

    public static void DismissOverlay()
    {
        HideScreenDim();
        LevelScorePanel.ReleaseVictoryHide();
        if (s_screenDim != null)
            s_screenDim.SetActive(false);
    }

    public static void ShowScreenDim()
    {
        if (s_screenDim == null)
        {
            s_screenDim = new GameObject(
                "VictoryScreenDim",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(CanvasRenderer),
                typeof(Image));

            var canvas = s_screenDim.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = ScreenDimSort;
            canvas.pixelPerfect = false;

            var scaler = s_screenDim.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var img = s_screenDim.GetComponent<Image>();
            img.sprite = WhiteSprite();
            img.type = Image.Type.Simple;
            img.color = Overlay;
            img.raycastTarget = true;
            s_screenDim.SetActive(false);
        }

        var dimCanvas = s_screenDim.GetComponent<Canvas>();
        if (dimCanvas != null)
        {
            dimCanvas.enabled = true;
            dimCanvas.overrideSorting = true;
            dimCanvas.sortingOrder = ScreenDimSort;
        }
        s_screenDim.SetActive(true);
    }

    public static void HideScreenDim()
    {
        if (s_screenDim != null)
            s_screenDim.SetActive(false);
    }

    static Sprite WhiteSprite()
    {
        if (s_white != null)
            return s_white;
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply(false, true);
        s_white = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        s_white.name = "VictoryDimWhite";
        return s_white;
    }

    static RectTransform EnsureCard(Transform start)
    {
        Transform exist = start.Find(CardName);
        if (exist != null)
            return exist as RectTransform;

        var go = new GameObject(CardName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        go.transform.SetParent(start, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(CardW, 480f);
        rt.anchoredPosition = Vector2.zero;

        var img = go.GetComponent<Image>();
        PaintSliced(img, Round22(), CardFill);
        img.raycastTarget = true;

        var sh = go.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.5f);
        sh.effectDistance = new Vector2(0f, -10f);

        var vlg = go.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(22, 22, 22, 18);
        vlg.spacing = 12f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var fitter = go.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var accent = new GameObject("Accent", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        accent.transform.SetParent(rt, false);
        accent.GetComponent<LayoutElement>().ignoreLayout = true;
        var accRt = accent.GetComponent<RectTransform>();
        accRt.anchorMin = new Vector2(0.18f, 1f);
        accRt.anchorMax = new Vector2(0.82f, 1f);
        accRt.pivot = new Vector2(0.5f, 1f);
        accRt.sizeDelta = new Vector2(0f, 3f);
        accRt.anchoredPosition = Vector2.zero;
        var accImg = accent.GetComponent<Image>();
        accImg.sprite = Accent();
        accImg.color = Color.white;
        accImg.raycastTarget = false;

        BuildTitles(rt);
        return rt;
    }

    static void BuildTitles(RectTransform card)
    {
        var head = new GameObject("Head", typeof(RectTransform), typeof(LayoutElement), typeof(VerticalLayoutGroup));
        head.transform.SetParent(card, false);
        var le = head.GetComponent<LayoutElement>();
        le.minHeight = 70f;
        le.preferredHeight = 76f;
        var vlg = head.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 4f;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        MakeTmp(head.transform, "Eyebrow", 12f, Boom, FontStyles.Bold, 18f);
        MakeTmp(head.transform, "Title", 36f, Color.white, FontStyles.Bold, 48f);
    }

    static void RefreshTitles(RectTransform card)
    {
        Transform head = card.Find("Head");
        if (head == null) return;
        var eyebrow = head.Find("Eyebrow")?.GetComponent<TextMeshProUGUI>();
        var title = head.Find("Title")?.GetComponent<TextMeshProUGUI>();
        if (eyebrow != null)
        {
            UiNumberFont.Apply(eyebrow);
            eyebrow.text = Loc("Victory_StageClear", "STAGE CLEAR");
            eyebrow.color = Boom;
            eyebrow.characterSpacing = 12f;
        }
        if (title != null)
        {
            LocalizationManager.ApplyFont(title, LocalizationManager.GetCurrentFont());
            title.text = Loc("Victory_Title", "过关");
            title.fontSize = 36f;
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = 14f;
            title.enableVertexGradient = true;
            title.colorGradient = new VertexGradient(
                Color.white, Boom,
                Boom, Hot);
            title.color = Color.white;
        }
    }

    static void RefreshDefeatTitles(RectTransform card)
    {
        Transform head = card.Find("Head");
        if (head == null) return;
        var eyebrow = head.Find("Eyebrow")?.GetComponent<TextMeshProUGUI>();
        var title = head.Find("Title")?.GetComponent<TextMeshProUGUI>();
        if (eyebrow != null)
        {
            UiNumberFont.Apply(eyebrow);
            eyebrow.text = Loc("Defeat_Eyebrow", "FAILED");
            eyebrow.color = Fail;
            eyebrow.characterSpacing = 12f;
        }
        if (title != null)
        {
            LocalizationManager.ApplyFont(title, LocalizationManager.GetCurrentFont());
            title.text = Loc("Defeat_Title", "失败");
            title.fontSize = 36f;
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = 14f;
            title.enableVertexGradient = true;
            title.colorGradient = new VertexGradient(
                Color.white, Fail,
                Fail, Hot);
            title.color = Color.white;
        }
    }

    static RectTransform EnsureDefeatButtons(RectTransform card)
    {
        Transform exist = card.Find("bu");
        if (exist != null)
            return exist as RectTransform;

        var go = new GameObject("bu", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        go.transform.SetParent(card, false);
        var rt = go.GetComponent<RectTransform>();
        StretchLayout(rt, 50f);
        return rt;
    }

    const string DefeatWishName = "DefeatWishlist";

    static RectTransform EnsureDefeatWishlist(RectTransform card)
    {
        Transform exist = card.Find(DefeatWishName);
        if (exist != null)
            return exist as RectTransform;

        var go = new GameObject(DefeatWishName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(card, false);
        return go.GetComponent<RectTransform>();
    }

    static void StyleDefeatWishlist(RectTransform wish)
    {
        if (wish == null) return;
        if (!DemoGate.IsDemo)
        {
            wish.gameObject.SetActive(false);
            return;
        }

        wish.gameObject.SetActive(true);
        StretchLayout(wish, 208f);
        var img = wish.GetComponent<Image>();
        if (img != null)
            PaintSliced(img, Round14(), new Color(1f, 1f, 1f, 0.04f));

        ApplyAchievementWishlistMask(wish);
        Transform mask = wish.Find(WishlistMaskName);
        if (mask is RectTransform maskRt)
        {
            maskRt.offsetMin = Vector2.zero;
            maskRt.offsetMax = Vector2.zero;
        }
    }

    static void StyleDefeatButtons(RectTransform bu, RectTransform retry, RectTransform home)
    {
        if (bu == null) return;
        StretchLayout(bu, 58f);
        var hlg = ReplaceLayoutGroup<HorizontalLayoutGroup>(bu.gameObject);
        if (hlg != null)
        {
            hlg.spacing = 28f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            hlg.padding = new RectOffset(0, 0, 0, 0);
        }

        if (home != null)
            home.SetSiblingIndex(0);
        if (retry != null)
            retry.SetSiblingIndex(1);

        Button homeBtn = home != null ? home.GetComponent<Button>() : null;
        Button retryBtn = retry != null ? retry.GetComponent<Button>() : null;
        if (homeBtn != null)
        {
            PaintButton(homeBtn, false);
            SetButtonLoc(homeBtn, "Button_Back", "返回");
        }
        if (retryBtn != null)
        {
            PaintButton(retryBtn, true);
            SetButtonLoc(retryBtn, "Button_Retry", "重试");
        }
    }

    static Transform FindNamed(Transform root, string name)
    {
        Transform direct = DirectChild(root, name);
        if (direct != null) return direct;
        RectTransform card = root.Find(CardName) as RectTransform;
        if (card != null)
        {
            Transform inCard = DirectChild(card, name);
            if (inCard != null) return inCard;
            Transform bu = card.Find("bu");
            if (bu != null)
            {
                Transform inBu = DirectChild(bu, name);
                if (inBu != null) return inBu;
            }
        }
        return null;
    }

    static void StyleAchievements(RectTransform ach, victoryRemark remark)
    {
        if (ach == null) return;
        StretchLayout(ach, DemoGate.IsDemo ? 208f : 168f);
        var img = ach.GetComponent<Image>();
        if (img != null)
            PaintSliced(img, Round14(), new Color(1f, 1f, 1f, 0.04f));

        if (remark != null)
        {
            if (remark.textbox != null)
                remark.textbox.gameObject.SetActive(false);
            if (remark.contentParent != null)
                remark.contentParent.gameObject.SetActive(false);
        }

        TextMeshProUGUI title = null;
        TextMeshProUGUI[] tmps = ach.GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < tmps.Length; i++)
        {
            if (tmps[i] == null) continue;
            if (tmps[i].transform.parent == ach)
            {
                title = tmps[i];
                break;
            }
        }
        if (title != null)
        {
            LocalizationManager.ApplyFont(title, LocalizationManager.GetCurrentFont());
            title.text = Loc("Info_achievement_text", "本局获得成就");
            title.fontSize = 13f;
            title.color = Muted;
            title.enableAutoSizing = false;
            title.alignment = TextAlignmentOptions.Left;
            var titleRt = title.rectTransform;
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0f, 1f);
            titleRt.anchoredPosition = new Vector2(10f, -6f);
            titleRt.sizeDelta = new Vector2(-20f, 24f);
            title.gameObject.SetActive(true);
        }

        for (int i = 0; i < ach.childCount; i++)
        {
            Transform child = ach.GetChild(i);
            if (child == null) continue;
            if (title != null && child == title.transform) continue;
            if (child.name == "FakeAchs" || child.name == "EmptyAchs" || child.name == WishlistMaskName) continue;
            child.gameObject.SetActive(false);
        }

        if (DemoGate.IsDemo)
        {
            FillFakeAchievements(ach, playStamp: false);
            ApplyAchievementWishlistMask(ach);
        }
        else
        {
            HideAchievementWishlistMask(ach);
            ShowEmptyAchievements(ach);
        }
    }

    const string WishlistMaskName = "WishlistMask";

    static void HideAchievementWishlistMask(RectTransform ach)
    {
        if (ach == null) return;
        Transform exist = ach.Find(WishlistMaskName);
        if (exist != null)
            exist.gameObject.SetActive(false);
    }

    static void ApplyAchievementWishlistMask(RectTransform ach)
    {
        if (ach == null) return;

        Transform exist = ach.Find(WishlistMaskName);
        RectTransform mask;
        if (exist == null)
        {
            var go = new GameObject(
                WishlistMaskName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(VerticalLayoutGroup));
            go.transform.SetParent(ach, false);
            mask = go.GetComponent<RectTransform>();
        }
        else
        {
            mask = exist as RectTransform;
        }

        mask.gameObject.SetActive(true);
        mask.anchorMin = Vector2.zero;
        mask.anchorMax = Vector2.one;
        mask.offsetMin = Vector2.zero;
        mask.offsetMax = new Vector2(0f, -28f);
        mask.localScale = Vector3.one;
        mask.SetAsLastSibling();

        var dim = mask.GetComponent<Image>();
        PaintSliced(dim, Round14(), new Color(0.01f, 0.03f, 0.06f, 0.86f));
        dim.raycastTarget = true;

        var vlg = mask.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(18, 18, 14, 12);
        vlg.spacing = 8f;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        TextMeshProUGUI title = EnsureMaskTmp(mask, "Title", 16f, Hot, FontStyles.Bold, 24f, false);
        LocalizationManager.ApplyFont(title, LocalizationManager.GetCurrentFont());
        title.text = Loc("Select_DemoLockedTitle", "试玩版未开放");

        TextMeshProUGUI body = EnsureMaskTmp(mask, "Body", 13f, Color.white, FontStyles.Normal, 52f, true);
        LocalizationManager.ApplyFont(body, LocalizationManager.GetCurrentFont());
        body.color = new Color(0.91f, 0.97f, 1f, 0.92f);
        body.text = Loc(
            "Achievement_DemoLockedBody",
            "完整成就将在正式版解锁，点击按钮即可加入 Steam 心愿单。");

        EnsureWishlistButton(mask);
    }

    static TextMeshProUGUI EnsureMaskTmp(
        RectTransform parent,
        string name,
        float size,
        Color color,
        FontStyles style,
        float height,
        bool wrap)
    {
        Transform exist = parent.Find(name);
        TextMeshProUGUI tmp;
        if (exist == null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            tmp = go.GetComponent<TextMeshProUGUI>();
        }
        else
        {
            tmp = exist.GetComponent<TextMeshProUGUI>();
        }

        var le = tmp.GetComponent<LayoutElement>();
        le.minHeight = height;
        le.preferredHeight = height;
        le.flexibleWidth = 1f;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableAutoSizing = wrap;
        if (wrap)
        {
            tmp.fontSizeMin = 11f;
            tmp.fontSizeMax = size;
        }
        tmp.enableWordWrapping = wrap;
        tmp.overflowMode = wrap ? TextOverflowModes.Ellipsis : TextOverflowModes.Overflow;
        tmp.raycastTarget = false;
        return tmp;
    }

    static void EnsureWishlistButton(RectTransform parent)
    {
        Transform exist = parent.Find("SteamBtn");
        GameObject go;
        if (exist == null)
        {
            go = new GameObject(
                "SteamBtn",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button),
                typeof(LayoutElement),
                typeof(Outline));
            go.transform.SetParent(parent, false);
            var labGo = new GameObject("L", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            labGo.transform.SetParent(go.transform, false);
        }
        else
        {
            go = exist.gameObject;
        }

        var le = go.GetComponent<LayoutElement>();
        le.minHeight = 40f;
        le.preferredHeight = 40f;
        le.flexibleWidth = 1f;

        var img = go.GetComponent<Image>();
        PaintSliced(img, Round12(), new Color(0f, 0.941f, 1f, 0.22f));
        img.raycastTarget = true;
        var ol = go.GetComponent<Outline>();
        ol.effectColor = Boom;
        ol.effectDistance = new Vector2(1.5f, -1.5f);

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() =>
        {
            UiButtonClickSfx.PlayClick();
            DemoGate.OpenWishlistPage();
        });

        var tmp = go.transform.Find("L").GetComponent<TextMeshProUGUI>();
        StretchFull(tmp.rectTransform);
        LocalizationManager.ApplyFont(tmp, LocalizationManager.GetCurrentFont());
        tmp.text = Loc("Achievement_DemoAddWishlist", "加入心愿单");
        tmp.fontSize = 16f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Boom;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = false;
    }

    static void FillFakeAchievements(RectTransform ach, bool playStamp = true)
    {
        Transform rowT = ach.Find("FakeAchs");
        RectTransform row;
        if (rowT == null)
        {
            var go = new GameObject("FakeAchs", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            go.transform.SetParent(ach, false);
            row = go.GetComponent<RectTransform>();
        }
        else
        {
            row = rowT as RectTransform;
        }

        row.gameObject.SetActive(true);
        row.anchorMin = new Vector2(0f, 0f);
        row.anchorMax = new Vector2(1f, 1f);
        row.offsetMin = new Vector2(10f, 10f);
        row.offsetMax = new Vector2(-10f, -32f);
        var hlg = row.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 10f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;
        hlg.padding = new RectOffset(0, 0, 0, 0);

        string[] names = { "连消达人", "三排齐消", "干净收官" };
        string[] marks = { "★", "3", "√" };
        Color[] colors = { Hot, Boom, Cube };

        for (int i = 0; i < 3; i++)
        {
            string childName = "FakeAch_" + i;
            Transform exist = row.Find(childName);
            RectTransform card;
            if (exist == null)
            {
                var go = new GameObject(childName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(VerticalLayoutGroup), typeof(LayoutElement));
                go.transform.SetParent(row, false);
                card = go.GetComponent<RectTransform>();
            }
            else
            {
                card = exist as RectTransform;
            }

            card.gameObject.SetActive(true);
            var cardImg = card.GetComponent<Image>();
            PaintSliced(cardImg, Round14(), new Color(1f, 1f, 1f, 0.04f));
            var ol = card.GetComponent<Outline>();
            if (ol == null)
                ol = card.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(Boom.r, Boom.g, Boom.b, 0.22f);
            ol.effectDistance = new Vector2(1f, -1f);

            var vlg = card.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.padding = new RectOffset(6, 6, 12, 10);
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            Transform badgeT = card.Find("Badge");
            Image badge;
            if (badgeT == null)
            {
                var bgo = new GameObject("Badge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
                bgo.transform.SetParent(card, false);
                badge = bgo.GetComponent<Image>();
                var ble = bgo.GetComponent<LayoutElement>();
                ble.preferredWidth = 38f;
                ble.preferredHeight = 38f;
                ble.minWidth = 38f;
                ble.minHeight = 38f;
                ble.flexibleWidth = 0f;
            }
            else
            {
                badge = badgeT.GetComponent<Image>();
            }
            PaintSliced(badge, Round12(), new Color(0f, 0.94f, 1f, 0.18f));
            badge.color = new Color(0.05f, 0.16f, 0.22f, 0.95f);

            TextMeshProUGUI mark = badge.transform.Find("Mark")?.GetComponent<TextMeshProUGUI>();
            if (mark == null)
            {
                var mgo = new GameObject("Mark", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                mgo.transform.SetParent(badge.transform, false);
                mark = mgo.GetComponent<TextMeshProUGUI>();
                var mrt = mark.rectTransform;
                mrt.anchorMin = Vector2.zero;
                mrt.anchorMax = Vector2.one;
                mrt.offsetMin = Vector2.zero;
                mrt.offsetMax = Vector2.zero;
            }
            LocalizationManager.ApplyFont(mark, LocalizationManager.GetCurrentFont());
            mark.text = marks[i];
            mark.fontSize = 18f;
            mark.color = colors[i];
            mark.alignment = TextAlignmentOptions.Center;
            mark.enableAutoSizing = false;
            mark.raycastTarget = false;
            var markRt = mark.rectTransform;
            markRt.offsetMin = new Vector2(0f, -2f);
            markRt.offsetMax = new Vector2(0f, -2f);

            TextMeshProUGUI lab = card.Find("Label")?.GetComponent<TextMeshProUGUI>();
            if (lab == null)
            {
                var lgo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
                lgo.transform.SetParent(card, false);
                lab = lgo.GetComponent<TextMeshProUGUI>();
                var lle = lgo.GetComponent<LayoutElement>();
                lle.preferredHeight = 32f;
                lle.minHeight = 28f;
            }
            LocalizationManager.ApplyFont(lab, LocalizationManager.GetCurrentFont());
            lab.text = names[i];
            lab.fontSize = 12f;
            lab.fontStyle = FontStyles.Bold;
            lab.color = Color.white;
            lab.alignment = TextAlignmentOptions.Center;
            lab.enableAutoSizing = false;
            lab.enableWordWrapping = true;
            lab.overflowMode = TextOverflowModes.Ellipsis;
            lab.raycastTarget = false;

            badge.transform.SetSiblingIndex(0);
            lab.transform.SetSiblingIndex(1);
            if (playStamp)
                PrepareStampPose(card);
        }

        Transform empty = ach.Find("EmptyAchs");
        if (empty != null)
            empty.gameObject.SetActive(false);

        DOTween.Kill(StampTweenId, true);
        if (playStamp)
        {
            DOVirtual.DelayedCall(1.05f, () => PlayAchievementStampsFrom(row))
                .SetUpdate(true)
                .SetId(StampTweenId);
        }
        else
        {
            ShowAchievementCardsImmediate(row);
        }
    }

    static void ShowAchievementCardsImmediate(RectTransform row)
    {
        if (row == null) return;
        for (int i = 0; i < row.childCount; i++)
        {
            RectTransform card = row.GetChild(i) as RectTransform;
            if (card == null) continue;
            card.DOKill();
            card.localScale = Vector3.one;
            card.localRotation = Quaternion.identity;
            var cg = card.GetComponent<CanvasGroup>();
            if (cg != null)
                cg.alpha = 1f;
        }
    }

    static void ShowEmptyAchievements(RectTransform ach)
    {
        if (ach == null) return;
        DOTween.Kill(StampTweenId, true);

        Transform fake = ach.Find("FakeAchs");
        if (fake != null)
            fake.gameObject.SetActive(false);

        Transform emptyT = ach.Find("EmptyAchs");
        RectTransform empty;
        if (emptyT == null)
        {
            var go = new GameObject("EmptyAchs", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
            go.transform.SetParent(ach, false);
            empty = go.GetComponent<RectTransform>();
            var labGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            labGo.transform.SetParent(empty, false);
        }
        else
        {
            empty = emptyT as RectTransform;
        }

        empty.gameObject.SetActive(true);
        empty.anchorMin = Vector2.zero;
        empty.anchorMax = Vector2.one;
        empty.offsetMin = new Vector2(10f, 10f);
        empty.offsetMax = new Vector2(-10f, -32f);
        empty.localScale = Vector3.one;

        var img = empty.GetComponent<Image>();
        PaintSliced(img, Round14(), new Color(1f, 1f, 1f, 0.03f));
        img.raycastTarget = false;
        var ol = empty.GetComponent<Outline>();
        if (ol == null)
            ol = empty.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(1f, 1f, 1f, 0.16f);
        ol.effectDistance = new Vector2(1f, -1f);

        Transform labT = empty.Find("Label");
        if (labT == null)
        {
            var labGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            labGo.transform.SetParent(empty, false);
            labT = labGo.transform;
        }
        var tmp = labT.GetComponent<TextMeshProUGUI>();
        StretchFull(tmp.rectTransform);
        LocalizationManager.ApplyFont(tmp, LocalizationManager.GetCurrentFont());
        tmp.text = Loc("Info_achievement_text_no", "本局游戏未取得任何成就....");
        tmp.fontSize = 13f;
        tmp.color = Muted;
        tmp.fontStyle = FontStyles.Normal;
        tmp.enableAutoSizing = false;
        tmp.enableWordWrapping = true;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
    }

    const string StampTweenId = "VictoryAchStamp";

    static void PrepareStampPose(RectTransform card)
    {
        if (card == null) return;
        card.DOKill(true);
        card.pivot = new Vector2(0.5f, 0.5f);
        card.localScale = Vector3.one * 2.25f;
        card.localRotation = Quaternion.Euler(0f, 0f, 12f);
        var cg = card.GetComponent<CanvasGroup>();
        if (cg == null)
            cg = card.gameObject.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        cg.interactable = false;
        cg.blocksRaycasts = false;
    }

    public static void PlayAchievementStamps(Transform victoryRoot)
    {
        if (victoryRoot == null) return;
        if (DemoGate.IsDemo) return;
        Transform row = null;
        Transform[] all = victoryRoot.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].name == "FakeAchs")
            {
                row = all[i];
                break;
            }
        }
        PlayAchievementStampsFrom(row as RectTransform);
    }

    static void PlayAchievementStampsFrom(RectTransform row)
    {
        if (row == null || !row.gameObject.activeSelf) return;
        DOTween.Kill(StampTweenId, true);

        var cards = new RectTransform[3];
        int n = 0;
        for (int i = 0; i < row.childCount && n < 3; i++)
        {
            Transform child = row.GetChild(i);
            if (child == null || !child.gameObject.activeSelf) continue;
            if (!child.name.StartsWith("FakeAch_")) continue;
            cards[n++] = child as RectTransform;
        }
        if (n == 0) return;

        Sequence seq = DOTween.Sequence().SetUpdate(true).SetId(StampTweenId);
        for (int i = 0; i < n; i++)
        {
            RectTransform card = cards[i];
            if (card == null) continue;
            PrepareStampPose(card);
            int index = i;
            seq.AppendCallback(() => SlamStamp(card, index));
            seq.AppendInterval(0.18f);
        }
    }

    static void SlamStamp(RectTransform card, int index)
    {
        if (card == null) return;
        card.DOKill(true);
        var cg = card.GetComponent<CanvasGroup>();
        if (cg == null)
            cg = card.gameObject.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        card.localScale = new Vector3(2.35f, 2.35f, 1f);
        card.localRotation = Quaternion.Euler(0f, 0f, 14f - index * 5f);

        Sequence slam = DOTween.Sequence().SetUpdate(true).SetTarget(card);
        slam.Append(cg.DOFade(1f, 0.05f));
        slam.Join(card.DOScale(new Vector3(1.08f, 0.82f, 1f), 0.12f).SetEase(Ease.InCubic));
        slam.Join(card.DOLocalRotate(Vector3.zero, 0.12f).SetEase(Ease.InCubic));
        slam.AppendCallback(() =>
        {
            if (MusicManager.Instance != null)
                MusicManager.Instance.AchievementStamp(index);
            else
                MusicMain.PlayAchievementStamp(index);
        });
        slam.Append(card.DOScale(Vector3.one, 0.14f).SetEase(Ease.OutBack));
    }

    static void StyleScoreDock(RectTransform stats, victoryRemark remark)
    {
        if (stats == null) return;
        StretchLayout(stats, 178f);
        var vlg = ReplaceLayoutGroup<VerticalLayoutGroup>(stats.gameObject);
        if (vlg == null) return;
        vlg.padding = new RectOffset(0, 0, 4, 6);
        vlg.spacing = 0f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var img = stats.GetComponent<Image>();
        if (img != null)
            PaintSliced(img, Round14(), DockFill);

        var outline = stats.GetComponent<Outline>();
        if (outline == null)
            outline = stats.gameObject.AddComponent<Outline>();
        outline.effectColor = DockLine;
        outline.effectDistance = new Vector2(1.4f, -1.4f);

        for (int i = 0; i < stats.childCount; i++)
        {
            Transform child = stats.GetChild(i);
            if (child == null) continue;
            if (child.name == "DockRow" || child.name == "TimeRow" || child.name == "BalanceRow")
                continue;
            child.gameObject.SetActive(false);
        }

        s_balanceValue = EnsureGoldStatRow(
            stats,
            "BalanceRow",
            Loc("Victory_GoldBalance", "金币余额"),
            GameUtils.FormatHudK(GoldWallet.Get()),
            null);

        Transform rowT = stats.Find("DockRow");
        RectTransform row;
        if (rowT == null)
        {
            var go = new GameObject("DockRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            go.transform.SetParent(stats, false);
            row = go.GetComponent<RectTransform>();
        }
        else
        {
            row = rowT as RectTransform;
        }
        if (row == null) return;

        var rowLe = row.GetComponent<LayoutElement>();
        if (rowLe == null)
            rowLe = row.gameObject.AddComponent<LayoutElement>();
        rowLe.minHeight = 52f;
        rowLe.preferredHeight = 52f;
        rowLe.flexibleWidth = 1f;
        row.gameObject.SetActive(true);
        var hlg = row.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(18, 16, 8, 8);
        hlg.spacing = 10f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = true;

        TextMeshProUGUI label = row.Find("DockLabel")?.GetComponent<TextMeshProUGUI>();
        if (label == null)
        {
            var labGo = new GameObject("DockLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
            labGo.transform.SetParent(row, false);
            label = labGo.GetComponent<TextMeshProUGUI>();
            var le = labGo.GetComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.preferredHeight = 44f;
        }
        LocalizationManager.ApplyFont(label, LocalizationManager.GetCurrentFont());
        label.text = Loc("Victory_GoldEarned", "获得金币");
        label.fontSize = 15f;
        label.color = Muted;
        label.enableAutoSizing = false;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;

        Transform rightT = row.Find("ScoreRight");
        RectTransform right;
        if (rightT == null)
        {
            var go = new GameObject("ScoreRight", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            go.transform.SetParent(row, false);
            right = go.GetComponent<RectTransform>();
            var rle = go.GetComponent<LayoutElement>();
            rle.flexibleWidth = 0f;
            rle.minHeight = 44f;
            rle.preferredHeight = 44f;
            var rhlg = go.GetComponent<HorizontalLayoutGroup>();
            rhlg.spacing = 8f;
            rhlg.childAlignment = TextAnchor.MiddleRight;
            rhlg.childControlWidth = true;
            rhlg.childControlHeight = true;
            rhlg.childForceExpandWidth = false;
            rhlg.childForceExpandHeight = true;
        }
        else
        {
            right = rightT as RectTransform;
        }
        right.gameObject.SetActive(true);
        var rightLe = right.GetComponent<LayoutElement>();
        if (rightLe != null)
        {
            rightLe.minHeight = 44f;
            rightLe.preferredHeight = 44f;
        }
        var rightHlg = right.GetComponent<HorizontalLayoutGroup>();
        if (rightHlg != null)
        {
            rightHlg.spacing = 8f;
            rightHlg.childAlignment = TextAnchor.MiddleRight;
            rightHlg.childControlWidth = true;
            rightHlg.childControlHeight = true;
            rightHlg.childForceExpandWidth = false;
            rightHlg.childForceExpandHeight = true;
        }

        Transform[] coins = stats.GetComponentsInChildren<Transform>(true);
        Transform coin = null;
        for (int i = coins.Length - 1; i >= 0; i--)
        {
            if (coins[i] == null || coins[i].name != "ScoreCoin")
                continue;
            if (coin == null)
                coin = coins[i];
            else
                Object.Destroy(coins[i].gameObject);
        }

        Sprite coinSp = GoldCoinSprite();
        if (coin == null)
        {
            var go = new GameObject("ScoreCoin", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            coin = go.transform;
        }
        Transform holdT = row.Find("ScoreCoinHold");
        RectTransform hold;
        if (holdT == null)
        {
            var holdGo = new GameObject("ScoreCoinHold", typeof(RectTransform), typeof(LayoutElement));
            holdGo.transform.SetParent(row, false);
            hold = holdGo.GetComponent<RectTransform>();
        }
        else
        {
            hold = holdT as RectTransform;
        }
        var holdLe = hold.GetComponent<LayoutElement>();
        holdLe.preferredWidth = 26f;
        holdLe.preferredHeight = 26f;
        holdLe.minWidth = 26f;
        holdLe.minHeight = 26f;
        holdLe.flexibleWidth = 0f;
        holdLe.flexibleHeight = 0f;

        coin.SetParent(hold, false);
        coin.gameObject.SetActive(true);
        hold.gameObject.SetActive(true);
        var coinRt = coin as RectTransform;
        if (coinRt != null)
        {
            coinRt.localScale = Vector3.one;
            coinRt.anchorMin = coinRt.anchorMax = coinRt.pivot = new Vector2(0.5f, 0.5f);
            coinRt.sizeDelta = new Vector2(26f, 26f);
            coinRt.anchoredPosition = new Vector2(0f, -2f);
        }
        var coinLe = coin.GetComponent<LayoutElement>();
        if (coinLe == null)
            coinLe = coin.gameObject.AddComponent<LayoutElement>();
        coinLe.ignoreLayout = true;
        coinLe.preferredWidth = 26f;
        coinLe.preferredHeight = 26f;
        coinLe.minWidth = 26f;
        coinLe.minHeight = 26f;
        coinLe.flexibleWidth = 0f;
        coinLe.flexibleHeight = 0f;
        var coinImg = coin.GetComponent<Image>();
        if (coinImg != null)
        {
            coinImg.enabled = true;
            coinImg.sprite = coinSp;
            coinImg.color = Color.white;
            coinImg.preserveAspect = true;
            coinImg.raycastTarget = false;
            coinImg.canvasRenderer.SetColor(Color.white);
        }

        if (remark != null && remark.SocreText != null)
        {
            TextMeshProUGUI value = remark.SocreText;
            value.transform.SetParent(right, false);
            value.gameObject.SetActive(true);
            FitScoreValue(value);
        }

        label.transform.SetSiblingIndex(0);
        right.SetSiblingIndex(1);
        hold.SetSiblingIndex(2);
        Transform balanceRow = stats.Find("BalanceRow");
        if (balanceRow != null)
            balanceRow.SetSiblingIndex(0);
        Transform dock = stats.Find("DockRow");
        if (dock != null)
            dock.SetSiblingIndex(1);
        StyleClearTimeRow(stats);
        ApplyTrialEarnedMask(stats);
        LayoutRebuilder.ForceRebuildLayoutImmediate(stats);
    }

    const string TrialEarnedMaskName = "TrialEarnedMask";

    static void ApplyTrialEarnedMask(RectTransform stats)
    {
        Transform dock = stats != null ? stats.Find("DockRow") : null;
        if (dock == null)
            return;
        Transform maskT = dock.Find(TrialEarnedMaskName);
        bool trial = ChapterUtil.IsChapter1Level8;
        if (!trial)
        {
            if (maskT != null)
                maskT.gameObject.SetActive(false);
            return;
        }

        Image img;
        TextMeshProUGUI label;
        if (maskT == null)
        {
            var go = new GameObject(TrialEarnedMaskName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(dock, false);
            var le = go.GetComponent<LayoutElement>();
            le.ignoreLayout = true;
            StretchFull(go.GetComponent<RectTransform>());
            img = go.GetComponent<Image>();
            PaintSliced(img, Round14(), new Color(0.02f, 0.03f, 0.05f, 0.86f));
            img.raycastTarget = false;
            maskT = go.transform;

            var textGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(go.transform, false);
            StretchFull(textGo.GetComponent<RectTransform>());
            label = textGo.GetComponent<TextMeshProUGUI>();
            label.alignment = TextAlignmentOptions.Center;
            label.fontStyle = FontStyles.Bold;
            label.enableAutoSizing = true;
            label.fontSizeMin = 13f;
            label.fontSizeMax = 18f;
            label.color = Hot;
            label.raycastTarget = false;
        }
        else
        {
            maskT.gameObject.SetActive(true);
            label = maskT.GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (label != null)
        {
            LocalizationManager.ApplyFont(label, LocalizationManager.GetCurrentFont());
            label.text = Loc("Victory_TrialNoGold", "体验局无金币");
        }
        maskT.SetAsLastSibling();
    }

    static TextMeshProUGUI EnsureGoldStatRow(
        RectTransform stats,
        string rowName,
        string labelText,
        string valueText,
        TextMeshProUGUI existingValue)
    {
        Transform rowT = stats.Find(rowName);
        RectTransform row;
        if (rowT == null)
        {
            var go = new GameObject(rowName, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            go.transform.SetParent(stats, false);
            row = go.GetComponent<RectTransform>();
        }
        else
        {
            row = rowT as RectTransform;
        }
        if (row == null)
            return existingValue;

        var rowLe = row.GetComponent<LayoutElement>();
        if (rowLe == null)
            rowLe = row.gameObject.AddComponent<LayoutElement>();
        rowLe.minHeight = 52f;
        rowLe.preferredHeight = 52f;
        rowLe.flexibleWidth = 1f;
        row.gameObject.SetActive(true);
        var hlg = row.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(18, 16, 8, 8);
        hlg.spacing = 10f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = true;

        TextMeshProUGUI label = row.Find("DockLabel")?.GetComponent<TextMeshProUGUI>();
        if (label == null)
        {
            var labGo = new GameObject("DockLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
            labGo.transform.SetParent(row, false);
            label = labGo.GetComponent<TextMeshProUGUI>();
            var le = labGo.GetComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.preferredHeight = 44f;
        }
        LocalizationManager.ApplyFont(label, LocalizationManager.GetCurrentFont());
        label.text = labelText;
        label.fontSize = 15f;
        label.color = Muted;
        label.enableAutoSizing = false;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;

        Transform rightT = row.Find("ScoreRight");
        RectTransform right;
        if (rightT == null)
        {
            var go = new GameObject("ScoreRight", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            go.transform.SetParent(row, false);
            right = go.GetComponent<RectTransform>();
            var rle = go.GetComponent<LayoutElement>();
            rle.flexibleWidth = 0f;
            rle.minHeight = 44f;
            rle.preferredHeight = 44f;
            var rhlg = go.GetComponent<HorizontalLayoutGroup>();
            rhlg.spacing = 8f;
            rhlg.childAlignment = TextAnchor.MiddleRight;
            rhlg.childControlWidth = true;
            rhlg.childControlHeight = true;
            rhlg.childForceExpandWidth = false;
            rhlg.childForceExpandHeight = true;
        }
        else
        {
            right = rightT as RectTransform;
        }

        TextMeshProUGUI value = existingValue;
        if (value == null)
            value = right.Find("BalanceValue")?.GetComponent<TextMeshProUGUI>();
        if (value == null)
        {
            var valGo = new GameObject("BalanceValue", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
            valGo.transform.SetParent(right, false);
            value = valGo.GetComponent<TextMeshProUGUI>();
        }
        else
        {
            value.transform.SetParent(right, false);
        }
        value.gameObject.SetActive(true);
        FitScoreValue(value);
        value.text = valueText ?? "0";

        Transform holdT = row.Find("ScoreCoinHold");
        RectTransform hold;
        if (holdT == null)
        {
            var holdGo = new GameObject("ScoreCoinHold", typeof(RectTransform), typeof(LayoutElement));
            holdGo.transform.SetParent(row, false);
            hold = holdGo.GetComponent<RectTransform>();
        }
        else
        {
            hold = holdT as RectTransform;
        }
        var holdLe = hold.GetComponent<LayoutElement>();
        holdLe.preferredWidth = 26f;
        holdLe.preferredHeight = 26f;
        holdLe.minWidth = 26f;
        holdLe.minHeight = 26f;
        holdLe.flexibleWidth = 0f;

        Transform coinT = hold.Find("ScoreCoin");
        if (coinT == null)
        {
            var coinGo = new GameObject("ScoreCoin", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            coinGo.transform.SetParent(hold, false);
            coinT = coinGo.transform;
        }
        var coinRt = coinT as RectTransform;
        coinRt.anchorMin = coinRt.anchorMax = coinRt.pivot = new Vector2(0.5f, 0.5f);
        coinRt.sizeDelta = new Vector2(26f, 26f);
        coinRt.anchoredPosition = new Vector2(0f, -2f);
        var coinImg = coinT.GetComponent<Image>();
        coinImg.sprite = GoldCoinSprite();
        coinImg.color = Color.white;
        coinImg.preserveAspect = true;
        coinImg.raycastTarget = false;
        var coinLe = coinT.GetComponent<LayoutElement>();
        if (coinLe == null)
            coinLe = coinT.gameObject.AddComponent<LayoutElement>();
        coinLe.ignoreLayout = true;

        label.transform.SetSiblingIndex(0);
        right.SetSiblingIndex(1);
        hold.SetSiblingIndex(2);
        return value;
    }

    public static void RefreshGoldBalance(int amount)
    {
        if (s_balanceValue == null)
            return;
        s_balanceValue.text = GameUtils.FormatHudK(Mathf.Max(0, amount));
        s_balanceValue.transform.DOKill();
        s_balanceValue.transform.localScale = Vector3.one;
        s_balanceValue.transform.DOPunchScale(Vector3.one * 0.12f, 0.35f, 6, 0.6f).SetUpdate(true);
    }

    public static void GrayEarnedGold(TextMeshProUGUI value)
    {
        if (value == null)
            return;
        Color gray = new Color(0.58f, 0.6f, 0.64f, 1f);
        value.DOKill();
        value.DOColor(gray, 0.28f).SetUpdate(true);
    }

    static void StyleClearTimeRow(RectTransform stats)
    {
        Transform rowT = stats.Find("TimeRow");
        RectTransform row;
        if (rowT == null)
        {
            var go = new GameObject("TimeRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            go.transform.SetParent(stats, false);
            row = go.GetComponent<RectTransform>();
        }
        else
        {
            row = rowT as RectTransform;
        }
        row.gameObject.SetActive(true);
        var le = row.GetComponent<LayoutElement>();
        if (le == null)
            le = row.gameObject.AddComponent<LayoutElement>();
        le.minHeight = 36f;
        le.preferredHeight = 36f;
        le.flexibleWidth = 1f;
        var hlg = row.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(18, 16, 0, 8);
        hlg.spacing = 10f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = true;

        TextMeshProUGUI label = row.Find("TimeLabel")?.GetComponent<TextMeshProUGUI>();
        if (label == null)
        {
            var labGo = new GameObject("TimeLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
            labGo.transform.SetParent(row, false);
            label = labGo.GetComponent<TextMeshProUGUI>();
            labGo.GetComponent<LayoutElement>().flexibleWidth = 1f;
        }
        LocalizationManager.ApplyFont(label, LocalizationManager.GetCurrentFont());
        label.text = Loc("Victory_ClearTime", "通关时长");
        label.fontSize = 15f;
        label.color = Muted;
        label.enableAutoSizing = false;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;

        TextMeshProUGUI value = row.Find("TimeValue")?.GetComponent<TextMeshProUGUI>();
        if (value == null)
        {
            var valGo = new GameObject("TimeValue", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
            valGo.transform.SetParent(row, false);
            value = valGo.GetComponent<TextMeshProUGUI>();
            var vle = valGo.GetComponent<LayoutElement>();
            vle.flexibleWidth = 0f;
            vle.minWidth = 72f;
        }
        UiNumberFont.Apply(value);
        value.text = LevelPlayTimer.Format(LevelPlayTimer.LastDuration);
        value.fontSize = 22f;
        value.color = Hot;
        value.fontStyle = FontStyles.Bold;
        value.enableAutoSizing = false;
        value.enableWordWrapping = false;
        value.alignment = TextAlignmentOptions.MidlineRight;
        value.raycastTarget = false;
        row.SetAsLastSibling();
    }

    public static void FitLandedScore(TextMeshProUGUI value, int amount)
    {
        FitScoreValue(value);
        if (value != null)
            value.text = amount.ToString();
    }

    static void FitScoreValue(TextMeshProUGUI value)
    {
        if (value == null) return;
        UiNumberFont.Apply(value);
        value.fontSize = 34f;
        value.color = Hot;
        value.enableAutoSizing = false;
        value.enableWordWrapping = false;
        value.overflowMode = TextOverflowModes.Overflow;
        value.alignment = TextAlignmentOptions.MidlineRight;
        value.fontStyle = FontStyles.Bold;
        value.extraPadding = false;
        value.margin = new Vector4(0f, 10f, 0f, 2f);
        value.characterSpacing = 0f;
        value.lineSpacing = 0f;
        value.raycastTarget = false;
        value.canvasRenderer.SetColor(Color.white);

        var rt = value.rectTransform;
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(120f, 44f);
        rt.anchoredPosition = Vector2.zero;

        var le = value.GetComponent<LayoutElement>();
        if (le == null)
            le = value.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = 120f;
        le.minWidth = 72f;
        le.preferredHeight = 44f;
        le.minHeight = 44f;
        le.flexibleWidth = 0f;
        le.flexibleHeight = 1f;
        value.ForceMeshUpdate();
    }

    static void StyleButtons(RectTransform bu)
    {
        if (bu == null) return;
        StretchLayout(bu, 58f);
        var hlg = ReplaceLayoutGroup<HorizontalLayoutGroup>(bu.gameObject);
        if (hlg == null) return;
        hlg.spacing = 28f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;
        hlg.padding = new RectOffset(0, 0, 0, 0);

        Button[] buttons = bu.GetComponentsInChildren<Button>(true);
        Button home = null, retry = null, next = null;
        for (int i = 0; i < buttons.Length; i++)
        {
            Button btn = buttons[i];
            if (IsLoc(btn, "Button_NextLevel") || btn.name.Contains("Button (1)"))
                next = btn;
            else if (IsLoc(btn, "Button_Retry") || btn.name.Contains("Button (2)"))
                retry = btn;
            else
                home = btn;
        }

        if (home != null) home.transform.SetSiblingIndex(0);
        if (next != null) next.transform.SetSiblingIndex(1);
        if (retry != null)
            retry.gameObject.SetActive(false);

        if (home != null)
        {
            PaintButton(home, false);
            SetButtonLoc(home, "Button_Back", "返回");
        }
        if (next != null)
            PaintButton(next, true);
    }

    /// <summary>通关卡按钮：下一关优先，Enter 直接继续；←→/Tab 切换。</summary>
    public static void BindKeyboardNav(Transform victoryRoot)
    {
        var list = new List<Button>();
        if (victoryRoot == null)
        {
            ButtonTabNavigator.Bind(list);
            return;
        }

        Transform start = victoryRoot.Find("start");
        if (start == null) start = victoryRoot;
        Transform card = start.Find(CardName);
        Transform bu = card != null ? card.Find("bu") : null;
        if (bu == null) bu = start.Find("bu");

        Button home = null, retry = null, next = null;
        if (bu != null)
        {
            Button[] buttons = bu.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button btn = buttons[i];
                if (IsLoc(btn, "Button_NextLevel") || btn.name.Contains("Button (1)"))
                    next = btn;
                else if (IsLoc(btn, "Button_Retry") || btn.name.Contains("Button (2)"))
                    retry = btn;
                else
                    home = btn;
            }
        }

        void Add(Button btn)
        {
            if (btn != null && btn.interactable && btn.gameObject.activeInHierarchy && !list.Contains(btn))
                list.Add(btn);
        }

        Add(next);
        Add(home);
        Add(retry);

        Button[] all = victoryRoot.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < all.Length; i++)
        {
            Button btn = all[i];
            if (btn != null && btn.name == "SteamBtn")
                Add(btn);
        }

        ButtonTabNavigator.Bind(list);
    }

    static void SetButtonLoc(Button btn, string key, string fallback)
    {
        if (btn == null) return;
        LocalizedButtonText locBtn = btn.GetComponent<LocalizedButtonText>();
        if (locBtn == null)
            locBtn = btn.GetComponentInChildren<LocalizedButtonText>(true);
        if (locBtn != null)
            locBtn.localizationKey = key;
        LocalizedText loc = btn.GetComponent<LocalizedText>();
        if (loc == null)
            loc = btn.GetComponentInChildren<LocalizedText>(true);
        if (loc != null)
            loc.localizationKey = key;
        TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
            tmp.text = Loc(key, fallback);
    }

    static void PaintButton(Button btn, bool primary)
    {
        if (btn == null) return;
        var startBu = btn.GetComponent<StartBu>();
        if (startBu != null)
            Object.DestroyImmediate(startBu);

        // ColorTint 写 CanvasRenderer，黄 * 场景蓝 = 绿。可见底放到不受 Tint 的子节点。
        btn.transition = Selectable.Transition.None;
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.pressedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.disabledColor = Color.white;
        colors.colorMultiplier = 1f;
        btn.colors = colors;

        var rt = btn.transform as RectTransform;
        if (rt != null)
            rt.localScale = Vector3.one;

        var le = btn.GetComponent<LayoutElement>();
        if (le == null)
            le = btn.gameObject.AddComponent<LayoutElement>();
        le.minHeight = 52f;
        le.preferredHeight = 52f;
        le.minWidth = primary ? 228f : 148f;
        le.preferredWidth = primary ? 268f : 168f;
        le.flexibleWidth = primary ? 1.5f : 1f;

        Image[] images = btn.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            if (images[i] == null) continue;
            if (images[i].gameObject == btn.gameObject) continue;
            string childName = images[i].transform.name;
            if (childName == "VictoryFill" || childName == "VictoryRing") continue;
            if (images[i].GetComponent<TextMeshProUGUI>() != null) continue;
            images[i].enabled = false;
            images[i].gameObject.SetActive(false);
        }

        var img = btn.GetComponent<Image>();
        if (img == null)
            img = btn.gameObject.AddComponent<Image>();
        img.material = null;
        img.sprite = Round12();
        img.type = Image.Type.Sliced;
        img.color = Color.clear;
        img.raycastTarget = true;
        btn.targetGraphic = img;
        img.CrossFadeColor(Color.clear, 0f, true, true);
        img.canvasRenderer.SetColor(Color.clear);

        var ol = btn.GetComponent<Outline>();
        if (ol != null)
            ol.enabled = false;

        Image fill = EnsureButtonFill(btn.transform, primary);
        Image ring = EnsureButtonRing(btn.transform);
        TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
        {
            LocalizationManager.ApplyFont(tmp, LocalizationManager.GetCurrentFont());
            tmp.enableAutoSizing = false;
            tmp.fontSize = 18f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.characterSpacing = LocalizationManager.IsChineseLanguage() ? 2f : 5f;
            tmp.color = primary ? NextInk : GhostInk;
            tmp.faceColor = Color.white;
            tmp.raycastTarget = false;
            tmp.enableVertexGradient = false;
            tmp.gameObject.SetActive(true);
            tmp.transform.SetAsLastSibling();
            tmp.canvasRenderer.SetColor(Color.white);
        }

        var lockPaint = btn.GetComponent<VictoryButtonPaintLock>();
        if (lockPaint == null)
            lockPaint = btn.gameObject.AddComponent<VictoryButtonPaintLock>();
        lockPaint.primary = primary;
        lockPaint.fill = primary ? NextFill : GhostFill;
        lockPaint.ink = primary ? NextInk : GhostInk;
        lockPaint.Bind(img, ring, fill, tmp);
    }

    static Image EnsureButtonFill(Transform btn, bool primary)
    {
        Transform exist = btn.Find("VictoryFill");
        Image fill;
        if (exist == null)
        {
            var go = new GameObject("VictoryFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(btn, false);
            fill = go.GetComponent<Image>();
        }
        else
        {
            fill = exist.GetComponent<Image>();
        }

        fill.transform.SetSiblingIndex(1);
        StretchInset(fill.rectTransform, 3.2f);
        fill.material = null;
        fill.raycastTarget = false;
        fill.sprite = Round12();
        fill.type = Image.Type.Sliced;
        fill.pixelsPerUnitMultiplier = 1.1f;
        fill.color = primary ? NextFill : GhostFill;
        fill.canvasRenderer.SetColor(fill.color);
        fill.enabled = true;
        fill.gameObject.SetActive(true);

        var fol = fill.GetComponent<Outline>();
        if (fol != null)
            fol.enabled = false;
        return fill;
    }

    static Image EnsureButtonRing(Transform btn)
    {
        Transform exist = btn.Find("VictoryRing");
        Image ring;
        if (exist == null)
        {
            var go = new GameObject("VictoryRing", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(btn, false);
            ring = go.GetComponent<Image>();
        }
        else
        {
            ring = exist.GetComponent<Image>();
        }

        ring.transform.SetSiblingIndex(0);
        StretchFull(ring.rectTransform);
        ring.material = null;
        ring.raycastTarget = false;
        ring.sprite = Round12();
        ring.type = Image.Type.Sliced;
        ring.pixelsPerUnitMultiplier = 1.05f;
        ring.enabled = true;
        ring.gameObject.SetActive(true);
        return ring;
    }

    static void StretchInset(RectTransform rt, float inset)
    {
        if (rt == null) return;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
        rt.localScale = Vector3.one;
    }

    static Sprite s_goldCoin;

    static Sprite GoldCoinSprite()
    {
        if (s_goldCoin != null)
            return s_goldCoin;

        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        float cx = (n - 1) * 0.5f;
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = x - cx;
                float dy = y - cx;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                Color c = Color.clear;
                if (r <= 30f)
                    c = new Color(0.62f, 0.42f, 0.05f, 1f);
                if (r <= 28f)
                    c = new Color(0.95f, 0.78f, 0.29f, 1f);
                if (r <= 18f)
                    c = new Color(1f, 0.86f, 0.38f, 1f);
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply(false, false);
        s_goldCoin = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 100f);
        s_goldCoin.name = "VictoryGoldCoin";
        return s_goldCoin;
    }

    static bool IsLoc(Button btn, string key)
    {
        LocalizedButtonText locBtn = btn.GetComponent<LocalizedButtonText>();
        if (locBtn == null)
            locBtn = btn.GetComponentInChildren<LocalizedButtonText>(true);
        if (locBtn != null && locBtn.localizationKey == key)
            return true;
        LocalizedText loc = btn.GetComponent<LocalizedText>();
        if (loc == null)
            loc = btn.GetComponentInChildren<LocalizedText>(true);
        return loc != null && loc.localizationKey == key;
    }

    static void ApplyNumberFonts(victoryRemark remark)
    {
        if (remark == null || remark.SocreText == null) return;
        UiNumberFont.Apply(remark.SocreText);
        remark.SocreText.fontSize = 38f;
        remark.SocreText.color = Hot;
        remark.SocreText.fontStyle = FontStyles.Bold;
    }

    static void MoveIntoCard(RectTransform card, Transform child)
    {
        if (card == null || child == null) return;
        if (child.parent == card) return;
        child.SetParent(card, false);
    }

    static T ReplaceLayoutGroup<T>(GameObject go) where T : LayoutGroup
    {
        if (go == null) return null;
        LayoutGroup[] groups = go.GetComponents<LayoutGroup>();
        T keep = null;
        for (int i = 0; i < groups.Length; i++)
        {
            LayoutGroup g = groups[i];
            if (g == null) continue;
            if (g is T typed)
            {
                keep = typed;
                continue;
            }
            Object.DestroyImmediate(g);
        }
        if (keep == null)
            keep = go.AddComponent<T>();
        return keep;
    }

    static void StretchLayout(RectTransform rt, float height)
    {
        var le = rt.GetComponent<LayoutElement>();
        if (le == null)
            le = rt.gameObject.AddComponent<LayoutElement>();
        le.minHeight = height;
        le.preferredHeight = height;
        le.flexibleWidth = 1f;
        rt.localScale = Vector3.one;
    }

    static void StretchFull(RectTransform rt)
    {
        if (rt == null) return;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
        rt.anchoredPosition = Vector2.zero;
    }

    static void PaintSliced(Image img, Sprite sprite, Color color)
    {
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        img.pixelsPerUnitMultiplier = 1f;
    }

    static TextMeshProUGUI MakeTmp(Transform parent, string name, float size, Color color, FontStyles style, float height)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var le = go.GetComponent<LayoutElement>();
        le.preferredHeight = height;
        le.minHeight = height;
        var tmp = go.GetComponent<TextMeshProUGUI>();
        LocalizationManager.ApplyFont(tmp, LocalizationManager.GetCurrentFont());
        tmp.fontSize = size;
        tmp.color = color;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableAutoSizing = false;
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = false;
        tmp.overflowMode = TextOverflowModes.Overflow;
        return tmp;
    }

    static Transform DirectChild(Transform parent, string name)
    {
        if (parent == null) return null;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform c = parent.GetChild(i);
            if (c != null && c.name == name)
                return c;
        }
        return null;
    }

    static void HideQuiet(Transform parent, string name)
    {
        Transform t = DirectChild(parent, name);
        if (t != null)
            t.gameObject.SetActive(false);
    }

    static Sprite Round22()
    {
        if (s_round22 == null) s_round22 = MakeRound(64, 18);
        return s_round22;
    }

    static Sprite Round14()
    {
        if (s_round14 == null) s_round14 = MakeRound(64, 14);
        return s_round14;
    }

    static Sprite Round12()
    {
        if (s_round12 == null) s_round12 = MakeRound(64, 12);
        return s_round12;
    }

    static Sprite YellowRound()
    {
        if (s_yellowRound == null) s_yellowRound = MakeRound(64, 12, NextFill);
        return s_yellowRound;
    }

    static Sprite GhostRound()
    {
        if (s_ghostRound == null) s_ghostRound = MakeRound(64, 12, GhostFill);
        return s_ghostRound;
    }

    static Sprite MakeRound(int size, int radius)
    {
        return MakeRound(size, radius, Color.white);
    }

    static Sprite MakeRound(int size, int radius, Color color)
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
                if (x < r && y < r)
                {
                    dx = r - x;
                    dy = r - y;
                }
                else if (x > max - r && y < r)
                {
                    dx = x - (max - r);
                    dy = r - y;
                }
                else if (x < r && y > max - r)
                {
                    dx = r - x;
                    dy = y - (max - r);
                }
                else if (x > max - r && y > max - r)
                {
                    dx = x - (max - r);
                    dy = y - (max - r);
                }
                byte a = 255;
                if (dx != 0f || dy != 0f)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    a = d <= r - 0.6f ? (byte)255 : d >= r + 0.6f ? (byte)0 : (byte)Mathf.Clamp(Mathf.RoundToInt((r + 0.6f - d) / 1.2f * 255f), 0, 255);
                }
                byte ar = (byte)Mathf.RoundToInt(color.r * 255f);
                byte ag = (byte)Mathf.RoundToInt(color.g * 255f);
                byte ab = (byte)Mathf.RoundToInt(color.b * 255f);
                byte aa = (byte)Mathf.Clamp(Mathf.RoundToInt(a * color.a), 0, 255);
                px[y * size + x] = new Color32(ar, ag, ab, aa);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
    }

    static Sprite Accent()
    {
        if (s_accent != null) return s_accent;
        var tex = new Texture2D(64, 4, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        for (int x = 0; x < 64; x++)
        {
            float t = x / 63f;
            Color c;
            if (t < 0.2f)
                c = Color.Lerp(new Color(Hot.r, Hot.g, Hot.b, 0f), Hot, t / 0.2f);
            else if (t < 0.5f)
                c = Color.Lerp(Hot, Boom, (t - 0.2f) / 0.3f);
            else if (t < 0.8f)
                c = Color.Lerp(Boom, Cube, (t - 0.5f) / 0.3f);
            else
                c = Color.Lerp(Cube, new Color(Cube.r, Cube.g, Cube.b, 0f), (t - 0.8f) / 0.2f);
            for (int y = 0; y < 4; y++)
                tex.SetPixel(x, y, c);
        }
        tex.Apply(false, true);
        s_accent = Sprite.Create(tex, new Rect(0, 0, 64, 4), new Vector2(0.5f, 0.5f), 100f);
        return s_accent;
    }

    static string Loc(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        return string.IsNullOrEmpty(t) || t == key ? fallback : t;
    }
}

/// <summary>通关按钮钉死配色，避免场景 ColorTint 把黄底乘脏。选中/划过亮边并轻微放大。</summary>
public class VictoryButtonPaintLock : MonoBehaviour,
    ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler
{
    public bool primary;
    public Color fill = Color.white;
    public Color ink = Color.white;
    Image target;
    Image ringImg;
    Image fillImg;
    TextMeshProUGUI tmp;
    Button btn;
    Vector3 baseScale = Vector3.one;
    bool hovering;
    bool selected;
    bool pressed;

    static readonly Color GhostRingOff = new Color(0f, 0.941f, 1f, 0.7f);
    static readonly Color GhostRingOn = Color.white;
    static readonly Color GhostFillOn = new Color(0.12f, 0.22f, 0.32f, 0.98f);
    static readonly Color GhostInkOff = new Color(0.88f, 0.98f, 1f, 1f);
    static readonly Color GhostInkOn = new Color(1f, 0.922f, 0.016f, 1f);
    static readonly Color NextFillOn = new Color(1f, 0.97f, 0.42f, 1f);
    static readonly Color NextRingOff = new Color(1f, 0.96f, 0.55f, 0.95f);
    static readonly Color NextInk = new Color(0.102f, 0.078f, 0f, 1f);

    public void Bind(Image tintTarget, Image ring, Image visibleFill, TextMeshProUGUI label)
    {
        target = tintTarget;
        ringImg = ring;
        fillImg = visibleFill;
        tmp = label;
        btn = GetComponent<Button>();
        baseScale = Vector3.one;
        transform.localScale = Vector3.one;
        ApplyChrome(true);
    }

    public void Bind(Image tintTarget, Image visibleFill, TextMeshProUGUI label)
    {
        Bind(tintTarget, null, visibleFill, label);
    }

    public void OnSelect(BaseEventData eventData)
    {
        selected = true;
        ApplyChrome(false);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        selected = false;
        ApplyChrome(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!hovering)
            UiButtonClickSfx.PlayHover();
        hovering = true;
        ApplyChrome(false);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovering = false;
        ApplyChrome(false);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        pressed = true;
        ApplyChrome(false);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        pressed = false;
        ApplyChrome(false);
    }

    void LateUpdate()
    {
        ApplyColors();
    }

    void ApplyChrome(bool instant)
    {
        ApplyColors();
        transform.DOKill();
        float s = pressed ? 0.97f : ((hovering || selected) ? 1.045f : 1f);
        if (instant)
            transform.localScale = baseScale * s;
        else
            transform.DOScale(baseScale * s, 0.1f).SetEase(Ease.OutQuad).SetUpdate(true);
    }

    void ApplyColors()
    {
        if (btn != null)
            btn.transition = Selectable.Transition.None;
        if (target != null)
        {
            target.color = Color.clear;
            target.canvasRenderer.SetColor(Color.clear);
        }

        bool on = hovering || selected;
        Color fillC;
        Color ringC;
        Color inkC;
        if (primary)
        {
            fillC = on ? NextFillOn : fill;
            ringC = on ? new Color(0.25f, 0.95f, 1f, 1f) : NextRingOff;
            inkC = NextInk;
            if (pressed)
                fillC = Color.Lerp(fillC, new Color(0.72f, 0.58f, 0f), 0.22f);
        }
        else
        {
            fillC = on ? GhostFillOn : fill;
            ringC = on ? GhostRingOn : GhostRingOff;
            inkC = on ? GhostInkOn : GhostInkOff;
            if (pressed)
                fillC = Color.Lerp(fillC, new Color(0.04f, 0.08f, 0.12f), 0.28f);
        }

        if (fillImg != null)
        {
            fillImg.color = fillC;
            fillImg.canvasRenderer.SetColor(fillC);
            var ol = fillImg.GetComponent<Outline>();
            if (ol != null)
                ol.enabled = false;
        }
        if (ringImg != null)
        {
            ringImg.color = ringC;
            ringImg.canvasRenderer.SetColor(ringC);
        }
        if (tmp != null)
        {
            tmp.color = inkC;
            tmp.faceColor = Color.white;
            tmp.canvasRenderer.SetColor(Color.white);
        }
    }
}
