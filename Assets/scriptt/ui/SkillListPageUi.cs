// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>首页技能列表：20 格，已获得亮底、未获得暗底。</summary>
public class SkillListPageUi : MonoBehaviour
{
    public static SkillListPageUi Instance { get; private set; }

    const int CanvasSort = 5700;
    const int Cols = 5;

    static readonly Color Ink = new Color(0.910f, 0.969f, 1f, 1f);
    static readonly Color Muted = new Color(0.420f, 0.518f, 0.600f, 1f);
    static readonly Color Cyan = new Color(0f, 0.941f, 1f, 1f);
    static readonly Color SelectedYellow = new Color(1f, 0.922f, 0.016f, 1f);
    static readonly Color OwnedBg = new Color(0f, 0.941f, 1f, 0.22f);
    static readonly Color LockedBg = new Color(0.04f, 0.05f, 0.08f, 0.92f);
    static readonly Color NewBg = new Color(0.08f, 0.72f, 1f, 0.58f);
    static Sprite s_ownedSprite;
    static Sprite s_lockedSprite;

    Canvas canvas;
    CanvasGroup group;
    Text titleText;
    Text backLabel;
    readonly CellUi[] cells = new CellUi[SkillCatalog.Count];
    float ignoreInputUntil;

    struct CellUi
    {
        public Image bg;
        public Outline line;
        public Image badge;
        public Image icon;
        public Image frame;
        public Text name;
        public Text desc;
    }

    public static bool IsVisible =>
        Instance != null && Instance.canvas != null && Instance.canvas.gameObject.activeInHierarchy;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => Ensure();

    public static SkillListPageUi Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject(nameof(SkillListPageUi));
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<SkillListPageUi>();
        return Instance;
    }

    public static void Show() => Ensure().ShowInternal();

    public static void Hide()
    {
        if (Instance != null) Instance.SetVisible(false);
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
        LocalizationManager.OnLanguageChanged -= RefreshTexts;
    }

    void Update()
    {
        if (!IsVisible) return;
        if (Time.unscaledTime < ignoreInputUntil) return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            UiButtonClickSfx.PlayClick();
            CloseToMain();
        }
    }

    void ShowInternal()
    {
        ignoreInputUntil = Time.unscaledTime + 0.25f;
        if (canvas != null)
        {
            Destroy(canvas.gameObject);
            canvas = null;
            group = null;
        }
        s_lockedSprite = null;
        Build();
        RefreshTexts();
        SetVisible(true);
        LocalizationManager.OnLanguageChanged -= RefreshTexts;
        LocalizationManager.OnLanguageChanged += RefreshTexts;
        if (group != null)
        {
            DOTween.Kill(group);
            group.alpha = 0f;
            group.DOFade(1f, 0.28f).SetUpdate(true);
        }
    }

    void RefreshTexts()
    {
        Font osFont = LocalizationManager.GetCurrentOsFont(28);
        if (titleText != null)
        {
            if (osFont != null) titleText.font = osFont;
            titleText.text = Loc("Button_SkillList", "技能列表");
        }
        if (backLabel != null)
        {
            if (osFont != null) backLabel.font = osFont;
            backLabel.text = Loc("Button_Back", "返回");
        }
        RefreshCells();
    }

    void RefreshCells()
    {
        Font osFont = LocalizationManager.GetCurrentOsFont(16);
        Font descFont = LocalizationManager.GetCurrentOsFont(12);
        for (int i = 0; i < SkillCatalog.Count; i++)
        {
            bool owned = SkillCatalog.IsOwned(i);
            bool isNew = SkillCatalog.IsNewUnlock(i);
            var c = cells[i];
            if (c.bg == null) continue;
            if (SkillCatalog.IsRetired(i))
            {
                c.bg.gameObject.SetActive(false);
                continue;
            }
            c.bg.gameObject.SetActive(true);
            c.bg.color = isNew ? NewBg : owned ? OwnedBg : LockedBg;
            if (c.line != null)
            {
                c.line.enabled = owned;
                c.line.effectColor = Cyan;
                c.line.effectDistance = new Vector2(1.4f, -1.4f);
            }
            if (c.badge != null)
            {
                if (isNew)
                {
                    c.badge.sprite = SkillCatalog.GetNewBadgeSprite();
                    c.badge.rectTransform.sizeDelta = new Vector2(56f, 22f);
                }
                else
                {
                    c.badge.sprite = owned ? GetOwnedSprite() : GetLockedSprite();
                    c.badge.rectTransform.sizeDelta = new Vector2(28f, 28f);
                }
                c.badge.color = Color.white;
                c.badge.gameObject.SetActive(c.badge.sprite != null);
            }
            if (c.name != null)
            {
                if (osFont != null) c.name.font = osFont;
                c.name.text = SkillCatalog.GetName(i);
                c.name.color = owned ? SelectedYellow : Muted;
            }
            SkillMarkArt.Bind(c.icon, c.frame, i, owned ? 1f : 0.42f);
            if (c.desc != null)
            {
                if (descFont != null) c.desc.font = descFont;
                c.desc.text = SkillCatalog.GetDesc(i);
                c.desc.color = owned ? new Color(SelectedYellow.r, SelectedYellow.g, SelectedYellow.b, 0.85f) : Muted;
            }
        }
    }

    void Build()
    {
        var root = new GameObject("SkillListCanvas", typeof(RectTransform));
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

        Stretch(Img(root.transform, "HtmlSolidBackdrop", Color.black).rectTransform);

        var worldGo = new GameObject("HtmlWorldLayer", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        worldGo.transform.SetParent(root.transform, false);
        Stretch(worldGo.GetComponent<RectTransform>());
        var worldRaw = worldGo.GetComponent<RawImage>();
        worldRaw.raycastTarget = false;
        worldRaw.color = Color.white;
        worldRaw.texture = HtmlStyleHomeMenu.BuildHtmlWorldTexture(640, 360);

        var page = new GameObject("Page", typeof(RectTransform));
        page.transform.SetParent(root.transform, false);
        var pageRt = page.GetComponent<RectTransform>();
        pageRt.anchorMin = pageRt.anchorMax = new Vector2(0.5f, 1f);
        pageRt.pivot = new Vector2(0.5f, 1f);
        pageRt.sizeDelta = new Vector2(1100f, 980f);
        pageRt.anchoredPosition = new Vector2(0f, -24f);

        titleText = UiText(page.transform, "Title", 36, Cyan, TextAnchor.MiddleCenter);
        Place(titleText.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -16f, 700f, 48f);

        var grid = new GameObject("Grid", typeof(RectTransform), typeof(GridLayoutGroup));
        grid.transform.SetParent(page.transform, false);
        Place(grid.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, -180f, 1040f, 680f);
        var glg = grid.GetComponent<GridLayoutGroup>();
        glg.cellSize = new Vector2(196f, 128f);
        glg.spacing = new Vector2(12f, 16f);
        glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        glg.constraintCount = Cols;
        glg.childAlignment = TextAnchor.UpperCenter;
        glg.padding = new RectOffset(8, 8, 8, 8);

        for (int i = 0; i < SkillCatalog.Count; i++)
            cells[i] = MakeCell(grid.transform, i);

        backLabel = MakeBack(page.transform, CloseToMain);
    }

    CellUi MakeCell(Transform parent, int index)
    {
        var go = new GameObject("Skill" + index, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var bg = go.GetComponent<Image>();
        bg.raycastTarget = false;
        var line = go.AddComponent<Outline>();
        line.effectColor = Cyan;
        line.effectDistance = new Vector2(1.4f, -1.4f);
        line.enabled = false;

        var badge = Img(go.transform, "Badge", Color.white);
        badge.preserveAspect = true;
        Place(badge.rectTransform, 1f, 1f, 1f, 1f, -6f, -6f, 28f, 28f);

        SkillMarkArt.AttachUi(go.transform, out Image icon, out Image frame, 0f, 0.5f, 0f, 0.5f, 8f, 4f, 64f, 0f);

        var name = UiText(go.transform, "Name", 16, Ink, TextAnchor.MiddleLeft);
        Place(name.rectTransform, 0f, 1f, 0f, 1f, 80f, -8f, 108f, 32f);
        name.horizontalOverflow = HorizontalWrapMode.Wrap;
        name.verticalOverflow = VerticalWrapMode.Overflow;
        var desc = UiText(go.transform, "Desc", 12, Muted, TextAnchor.UpperLeft);
        Place(desc.rectTransform, 0f, 1f, 0f, 1f, 80f, -40f, 108f, 78f);
        desc.horizontalOverflow = HorizontalWrapMode.Wrap;
        desc.verticalOverflow = VerticalWrapMode.Overflow;
        return new CellUi { bg = bg, line = line, badge = badge, icon = icon, frame = frame, name = name, desc = desc };
    }

    Text MakeBack(Transform parent, UnityEngine.Events.UnityAction onClick)
    {
        var back = new GameObject("Back", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        back.transform.SetParent(parent, false);
        Place(back.GetComponent<RectTransform>(), 0.5f, 0f, 0.5f, 0f, 0f, 24f, 200f, 46f);
        var bImg = back.GetComponent<Image>();
        bImg.color = new Color(0f, 0.941f, 1f, 0.08f);
        var ol = back.AddComponent<Outline>();
        ol.effectColor = Cyan;
        ol.effectDistance = new Vector2(1.5f, -1.5f);
        var btn = back.GetComponent<Button>();
        btn.targetGraphic = bImg;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() =>
        {
            UiButtonClickSfx.PlayClick();
            onClick?.Invoke();
        });
        var t = UiText(back.transform, "L", 22, Cyan, TextAnchor.MiddleCenter);
        Stretch(t.rectTransform);
        return t;
    }

    void CloseToMain()
    {
        SetVisible(false);
        HtmlStyleHomeMenu.Instance?.ShowAchRankSelect();
    }

    void SetVisible(bool on)
    {
        if (canvas != null)
            canvas.gameObject.SetActive(on);
        if (!on && group != null)
            DOTween.Kill(group);
    }

    static Sprite GetOwnedSprite() => LoadIcon("UI/skill_owned", ref s_ownedSprite);

    static Sprite GetLockedSprite() => LoadIcon("UI/skill_locked", ref s_lockedSprite);

    static Sprite LoadIcon(string resource, ref Sprite cache)
    {
        if (cache != null) return cache;
        cache = Resources.Load<Sprite>(resource);
        if (cache != null) return cache;
        var tex = Resources.Load<Texture2D>(resource);
        if (tex == null) return null;
        cache = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        cache.name = resource;
        return cache;
    }

    static Image Img(Transform parent, string name, Color c)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
        return img;
    }

    static Text UiText(Transform parent, string name, int size, Color c, TextAnchor anchor)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = LocalizationManager.GetCurrentOsFont(size);
        t.fontSize = size;
        t.color = c;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.supportRichText = false;
        return t;
    }

    static void Place(RectTransform rt, float ax, float ay, float px, float py, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
        rt.pivot = new Vector2(px, py);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static string Loc(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        if (string.IsNullOrEmpty(t) || t == key) return fallback;
        return t;
    }
}
