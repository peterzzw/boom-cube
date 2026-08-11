// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 第 3 关：方块 loading 前介绍「不可消除」障碍块，点确定后再进入 loading。
/// </summary>
public class IndestructibleIntroUi : MonoBehaviour
{
    public static IndestructibleIntroUi Instance { get; private set; }

    const string FontResourcePath = "Fonts/AlibabaPuHuiTi-3-55-Regular SDF";
    const int CanvasSort = 5200;

    Canvas canvas;
    TextMeshProUGUI titleTmp;
    TextMeshProUGUI bodyTmp;
    TextMeshProUGUI confirmLabel;
    Button confirmBtn;
    Action pending;
    bool built;
    bool visible;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        Ensure();
    }

    public static IndestructibleIntroUi Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject("IndestructibleIntroUi");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<IndestructibleIntroUi>();
        return Instance;
    }

    /// <summary>需要展示介绍页的关卡（第一章第 3 关）。</summary>
    public static bool ShouldShowForCurrentLevel()
    {
        return !EndlessMode.Active && StatusContant.levelIndex == 3;
    }

    public static void ShowThen(Action onConfirm)
    {
        Ensure().ShowInternal(onConfirm);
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

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void ShowInternal(Action onConfirm)
    {
        pending = onConfirm;
        BuildIfNeeded();
        ApplyTexts();
        SetVisible(true);
    }

    void BuildIfNeeded()
    {
        if (built && canvas != null) return;

        var root = new GameObject("IndestructibleIntroCanvas", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = CanvasSort;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();

        var dim = CreateImage(root.transform, "Dim", new Color(0.02f, 0.03f, 0.05f, 0.92f));
        Stretch(dim.rectTransform);

        var panel = CreateImage(root.transform, "Panel", new Color(0.06f, 0.09f, 0.14f, 0.98f));
        var panelRt = panel.rectTransform;
        panelRt.anchorMin = panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.pivot = new Vector2(0.5f, 0.5f);
        panelRt.sizeDelta = new Vector2(720f, 460f);
        var ol = panel.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(0f, 0.94f, 1f, 0.45f);
        ol.effectDistance = new Vector2(1.5f, -1.5f);

        titleTmp = CreateTmp(panel.transform, "Title", 36f, new Color(1f, 0.92f, 0.02f), FontStyles.Bold);
        var titleRt = titleTmp.rectTransform;
        titleRt.anchorMin = new Vector2(0.08f, 0.72f);
        titleRt.anchorMax = new Vector2(0.92f, 0.92f);
        titleRt.offsetMin = titleRt.offsetMax = Vector2.zero;
        titleTmp.alignment = TextAlignmentOptions.Center;

        bodyTmp = CreateTmp(panel.transform, "Body", 22f, new Color(0.9f, 0.95f, 1f), FontStyles.Normal);
        var bodyRt = bodyTmp.rectTransform;
        bodyRt.anchorMin = new Vector2(0.1f, 0.32f);
        bodyRt.anchorMax = new Vector2(0.9f, 0.7f);
        bodyRt.offsetMin = bodyRt.offsetMax = Vector2.zero;
        bodyTmp.alignment = TextAlignmentOptions.Top;
        bodyTmp.enableWordWrapping = true;
        bodyTmp.lineSpacing = 8f;

        // 预览：用 Cube/an 材质色块示意
        var preview = CreateImage(panel.transform, "Preview", new Color(0.35f, 0.38f, 0.42f, 1f));
        var pRt = preview.rectTransform;
        pRt.anchorMin = pRt.anchorMax = new Vector2(0.5f, 0.28f);
        pRt.pivot = new Vector2(0.5f, 0.5f);
        pRt.sizeDelta = new Vector2(72f, 72f);
        TryTintPreviewFromAn(preview);

        confirmBtn = CreateButton(panel.transform, "Confirm");
        var cRt = confirmBtn.GetComponent<RectTransform>();
        cRt.anchorMin = cRt.anchorMax = new Vector2(0.5f, 0.1f);
        cRt.pivot = new Vector2(0.5f, 0.5f);
        cRt.sizeDelta = new Vector2(240f, 56f);
        confirmBtn.onClick.AddListener(OnConfirmClicked);

        confirmLabel = CreateTmp(confirmBtn.transform, "Label", 24f, new Color(0.04f, 0.05f, 0.06f), FontStyles.Bold);
        Stretch(confirmLabel.rectTransform);
        confirmLabel.alignment = TextAlignmentOptions.Center;
        confirmLabel.raycastTarget = false;

        built = true;
        SetVisible(false);
    }

    static void TryTintPreviewFromAn(Image preview)
    {
        if (preview == null) return;
        GameObject sample = GameObject.FindWithTag("MyCube");
        if (sample == null) return;
        Transform an = sample.transform.Find(GameUtils.IndestructibleVisualNodeName);
        if (an == null) return;
        var r = an.GetComponentInChildren<Renderer>(true);
        if (r == null || r.sharedMaterial == null) return;
        Material mat = r.sharedMaterial;
        if (mat.HasProperty("_BaseColor"))
            preview.color = mat.GetColor("_BaseColor");
        else if (mat.HasProperty("_Color"))
            preview.color = mat.color;
    }

    void ApplyTexts()
    {
        var font = ResolveFont();
        LocalizationManager.SafeSetText(titleTmp, L("Intro_Indestructible_Title"), font);
        LocalizationManager.SafeSetText(bodyTmp, L("Intro_Indestructible_Body"), font);
        LocalizationManager.SafeSetText(confirmLabel, L("Intro_Indestructible_Confirm"), font);
    }

    void OnConfirmClicked()
    {
        SetVisible(false);
        var cb = pending;
        pending = null;
        cb?.Invoke();
    }

    void SetVisible(bool on)
    {
        visible = on;
        if (canvas != null)
            canvas.gameObject.SetActive(on);
    }

    static string L(string key, params object[] args) => LocalizationManager.GetText(key, args);

    static TMP_FontAsset ResolveFont()
    {
        var font = Resources.Load<TMP_FontAsset>(FontResourcePath);
        if (font == null)
            font = LocalizationManager.GetChineseUiFont();
        if (font == null)
            font = TMP_Settings.defaultFontAsset;
        return font;
    }

    static Image CreateImage(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = true;
        return img;
    }

    static Button CreateButton(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = new Color(1f, 0.92f, 0.02f, 1f);
        var btn = go.GetComponent<Button>();
        var nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;
        return btn;
    }

    static TextMeshProUGUI CreateTmp(Transform parent, string name, float size, Color color, FontStyles style)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = size;
        tmp.color = color;
        tmp.fontStyle = style;
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = false;
        tmp.overflowMode = TextOverflowModes.Overflow;
        return tmp;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
