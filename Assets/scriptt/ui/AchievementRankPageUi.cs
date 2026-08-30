// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>首页「成就」列表页。排行走原来的全球排行榜。</summary>
public class AchievementRankPageUi : MonoBehaviour
{
    public static AchievementRankPageUi Instance { get; private set; }

    const int CanvasSort = 5700;
    const int GridCols = 5;
    const int GridCount = 20;
    const int RankRowH = 48;
    const float CellW = 193f;
    const float CellH = 165f;

    static readonly Color Ink = new Color(0.910f, 0.969f, 1f, 1f);
    static readonly Color Muted = new Color(0.420f, 0.518f, 0.600f, 1f);
    static readonly Color Cyan = new Color(0f, 0.941f, 1f, 1f);
    static readonly Color Yellow = new Color(1f, 0.922f, 0.016f, 1f);
    static readonly Color Pink = new Color(1f, 0.239f, 0.498f, 1f);
    static readonly Color OwnedBg = new Color(0f, 0.941f, 1f, 0.18f);
    static readonly Color LockedBg = new Color(0.04f, 0.05f, 0.08f, 0.92f);
    static Sprite s_ringSprite;

    Canvas canvas;
    CanvasGroup group;
    Text titleText;
    Text achTabLabel;
    Text rankTabLabel;
    Image achTabBg;
    Image rankTabBg;
    Text backLabel;
    GameObject achRoot;
    GameObject rankRoot;
    RectTransform achContent;
    RectTransform rankContent;
    Text emptyLabel;
    GameObject demoMaskGo;
    Text demoTitle;
    Text demoBody;
    Text demoSteamLabel;
    bool showRank;
    float ignoreInputUntil;

    public static bool IsVisible =>
        Instance != null && Instance.canvas != null && Instance.canvas.gameObject.activeInHierarchy;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => Ensure();

    public static AchievementRankPageUi Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject(nameof(AchievementRankPageUi));
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<AchievementRankPageUi>();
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
        if (titleText != null)
            titleText.text = Loc("Button_Achievements", "成就");
        if (backLabel != null)
            backLabel.text = Loc("Button_Back", "返回");
        if (demoTitle != null)
            demoTitle.text = Loc("Select_DemoLockedTitle", "试玩版未开放");
        if (demoBody != null)
            demoBody.text = Loc("Achievement_DemoLockedBody", "完整成就将在正式版解锁，点击按钮即可加入 Steam 心愿单。");
        if (demoSteamLabel != null)
            demoSteamLabel.text = Loc("Achievement_DemoAddWishlist", "加入心愿单");
        FillAchievements();
    }

    void SetTab(bool rank)
    {
        showRank = rank;
        if (achRoot != null) achRoot.SetActive(!rank);
        if (rankRoot != null) rankRoot.SetActive(rank);
        if (achTabBg != null)
            achTabBg.color = rank ? LockedBg : OwnedBg;
        if (rankTabBg != null)
            rankTabBg.color = rank ? OwnedBg : LockedBg;
        if (achTabLabel != null)
            achTabLabel.color = rank ? Muted : Cyan;
        if (rankTabLabel != null)
            rankTabLabel.color = rank ? Cyan : Muted;
    }

    void FillAchievements()
    {
        if (achContent == null) return;
        for (int i = achContent.childCount - 1; i >= 0; i--)
            Destroy(achContent.GetChild(i).gameObject);

        var list = AchievementManager.Instance != null
            ? AchievementManager.Instance.GetAllAchievements()
            : null;
        if (list == null)
            list = new List<Achievement>();

        EnsureGrid(achContent);
        int rows = Mathf.CeilToInt(GridCount / (float)GridCols);
        achContent.sizeDelta = new Vector2(0f, rows * CellH + (rows - 1) * 12f + 24f);

        Sprite ring = GetRingSprite();
        for (int i = 0; i < GridCount; i++)
        {
            Achievement a = i < list.Count ? list[i] : null;
            MakeAchCell(achContent, i, a, ring);
        }
    }

    static void EnsureGrid(RectTransform content)
    {
        var grid = content.GetComponent<GridLayoutGroup>();
        if (grid == null) grid = content.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(CellW, CellH);
        grid.spacing = new Vector2(12f, 12f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = GridCols;
        grid.childAlignment = TextAnchor.UpperCenter;
        grid.padding = new RectOffset(14, 14, 12, 12);
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
    }

    void MakeAchCell(RectTransform parent, int index, Achievement a, Sprite ring)
    {
        bool done = a != null && a.completed;
        int cur = a != null ? Mathf.Max(0, a.current) : 0;
        int goal = a != null ? Mathf.Max(1, a.target) : 1;
        if (done) cur = goal;
        float ratio = Mathf.Clamp01((float)cur / goal);

        string title = "";
        if (a != null)
        {
            title = LocalizationManager.GetText(a.name, a.num);
            if (string.IsNullOrEmpty(title) || title == a.name)
                title = a.name;
        }
        else
            title = "—";

        var cell = new GameObject("Ach" + index, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        cell.transform.SetParent(parent, false);
        var bg = cell.GetComponent<Image>();
        bg.color = done ? OwnedBg : LockedBg;
        bg.raycastTarget = false;

        var ringBg = Img(cell.transform, "RingBg", new Color(Muted.r, Muted.g, Muted.b, 0.35f));
        ringBg.sprite = ring;
        ringBg.type = Image.Type.Simple;
        ringBg.preserveAspect = true;
        Place(ringBg.rectTransform, 0f, 0.5f, 0f, 0.5f, 12f, 0f, 78f, 78f);

        var ringFill = Img(cell.transform, "RingFill", done ? Yellow : Cyan);
        ringFill.sprite = ring;
        ringFill.type = Image.Type.Filled;
        ringFill.fillMethod = Image.FillMethod.Radial360;
        ringFill.fillOrigin = (int)Image.Origin360.Top;
        ringFill.fillClockwise = true;
        ringFill.fillAmount = ratio;
        ringFill.preserveAspect = true;
        Place(ringFill.rectTransform, 0f, 0.5f, 0f, 0.5f, 12f, 0f, 78f, 78f);

        var pct = UiText(cell.transform, "Pct", 18, done ? Yellow : Ink, TextAnchor.MiddleCenter);
        Place(pct.rectTransform, 0f, 0.5f, 0f, 0.5f, 12f, 0f, 78f, 28f);
        pct.text = done ? "✓" : Mathf.RoundToInt(ratio * 100f) + "%";

        var name = UiText(cell.transform, "Name", 17, done ? Ink : Muted, TextAnchor.MiddleLeft);
        Place(name.rectTransform, 0f, 1f, 0f, 1f, 100f, -16f, 82f, 72f);
        name.horizontalOverflow = HorizontalWrapMode.Wrap;
        name.verticalOverflow = VerticalWrapMode.Truncate;
        name.resizeTextForBestFit = true;
        name.resizeTextMinSize = 12;
        name.resizeTextMaxSize = 17;
        name.text = title;

        var prog = UiText(cell.transform, "Prog", 15, done ? Cyan : Muted, TextAnchor.MiddleLeft);
        Place(prog.rectTransform, 0f, 0f, 0f, 0f, 100f, 16f, 82f, 26f);
        prog.text = done
            ? Loc("SkillList_Owned", "已获得")
            : (cur + "/" + goal);
    }

    static Sprite GetRingSprite()
    {
        if (s_ringSprite != null) return s_ringSprite;
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.ARGB32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        float cx = (size - 1) * 0.5f;
        float outer = size * 0.48f;
        float inner = size * 0.32f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - cx;
                float dy = y - cx;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(outer - d) - Mathf.Clamp01(inner - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply(false, false);
        s_ringSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        s_ringSprite.name = "AchRing";
        return s_ringSprite;
    }

    void FillRanks(IReadOnlyList<EndlessScoreEntry> src)
    {
        if (rankContent == null) return;
        for (int i = rankContent.childCount - 1; i >= 0; i--)
            Destroy(rankContent.GetChild(i).gameObject);

        var list = src != null ? new List<EndlessScoreEntry>(src) : new List<EndlessScoreEntry>();
        list.Sort((a, b) => b.score.CompareTo(a.score));
        if (list.Count > 20) list.RemoveRange(20, list.Count - 20);

        if (emptyLabel != null)
        {
            emptyLabel.gameObject.SetActive(list.Count == 0);
            emptyLabel.text = Loc("Leaderboard_Empty", "暂无记录，去无限模式冲一局吧");
        }

        rankContent.sizeDelta = new Vector2(0f, Mathf.Max(list.Count, 1) * RankRowH);
        for (int i = 0; i < list.Count; i++)
        {
            var e = list[i];
            int rank = i + 1;
            var row = new GameObject("Rank" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            row.transform.SetParent(rankContent, false);
            var rt = row.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(0f, RankRowH - 4f);
            rt.anchoredPosition = new Vector2(0f, -i * RankRowH);
            var bg = row.GetComponent<Image>();
            bg.raycastTarget = false;
            if (rank == 1) bg.color = new Color(1f, 0.922f, 0.016f, 0.10f);
            else if (rank == 2) bg.color = new Color(0f, 0.941f, 1f, 0.08f);
            else if (rank == 3) bg.color = new Color(1f, 0.239f, 0.498f, 0.07f);
            else bg.color = Color.clear;

            var rankT = UiText(row.transform, "R", 20, rank == 1 ? Yellow : rank == 2 ? Cyan : rank == 3 ? Pink : Muted, TextAnchor.MiddleLeft);
            Place(rankT.rectTransform, 0f, 0.5f, 0f, 0.5f, 12f, 0f, 80f, 40f);
            rankT.text = "#" + rank.ToString("00");

            var name = UiText(row.transform, "N", 20, Ink, TextAnchor.MiddleLeft);
            Place(name.rectTransform, 0f, 0.5f, 0f, 0.5f, 100f, 0f, 360f, 40f);
            name.text = string.IsNullOrEmpty(e.playerName)
                ? Loc("Leaderboard_DefaultName", "玩家")
                : e.playerName;

            var score = UiText(row.transform, "S", 20, rank == 1 ? Yellow : Cyan, TextAnchor.MiddleRight);
            Place(score.rectTransform, 1f, 0.5f, 1f, 0.5f, -16f, 0f, 180f, 40f);
            score.text = e.score.ToString("N0");
        }
    }

    void LoadSteamRanks()
    {
        if (!SteamEndlessLeaderboard.Available) return;
        var steam = SteamEndlessLeaderboard.Ensure();
        steam.DownloadTop(20, (ok, list) =>
        {
            if (!IsVisible || rankContent == null) return;
            if (ok && list != null && list.Count > 0)
                FillRanks(list);
        });
    }

    void Build()
    {
        var root = new GameObject("AchievementRankCanvas", typeof(RectTransform));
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

        var board = new GameObject("Board", typeof(RectTransform));
        board.transform.SetParent(page.transform, false);
        Place(board.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, -150f, 1040f, 720f);
        Stretch(Img(board.transform, "BoardBg", new Color(0.02f, 0.03f, 0.05f, 0.82f)).rectTransform);

        achRoot = MakeScroll(board.transform, "AchScroll", out achContent);

        backLabel = MakeBack(page.transform);
        BuildDemoMask(page.transform);
    }

    Image MakeTab(Transform parent, float x, bool rank)
    {
        var go = new GameObject(rank ? "RankTab" : "AchTab", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, x, -72f, 200f, 42f);
        var img = go.GetComponent<Image>();
        img.raycastTarget = true;
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;
        bool isRank = rank;
        btn.onClick.AddListener(() =>
        {
            UiButtonClickSfx.PlayClick();
            SetTab(isRank);
        });
        var t = UiText(go.transform, "L", 22, Cyan, TextAnchor.MiddleCenter);
        Stretch(t.rectTransform);
        t.raycastTarget = false;
        return img;
    }

    void BuildDemoMask(Transform page)
    {
        var go = new GameObject("DemoMask", typeof(RectTransform));
        go.transform.SetParent(page, false);
        demoMaskGo = go;
        Place(go.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, -150f, 1040f, 720f);

        var overlayCanvas = go.AddComponent<Canvas>();
        overlayCanvas.overrideSorting = true;
        overlayCanvas.sortingOrder = CanvasSort + 20;
        go.AddComponent<GraphicRaycaster>();

        var dim = Img(go.transform, "Dim", new Color(0.01f, 0.03f, 0.06f, 0.82f));
        Stretch(dim.rectTransform);
        dim.raycastTarget = true;

        demoTitle = UiText(go.transform, "Title", 40, Yellow, TextAnchor.MiddleCenter);
        Place(demoTitle.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0f, 70f, 800f, 56f);
        demoTitle.horizontalOverflow = HorizontalWrapMode.Wrap;
        demoTitle.text = Loc("Select_DemoLockedTitle", "试玩版未开放");

        demoBody = UiText(go.transform, "Body", 22, Ink, TextAnchor.MiddleCenter);
        Place(demoBody.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0f, -6f, 820f, 80f);
        demoBody.horizontalOverflow = HorizontalWrapMode.Wrap;
        demoBody.text = Loc("Achievement_DemoLockedBody", "完整成就将在正式版解锁，点击按钮即可加入 Steam 心愿单。");

        var steam = new GameObject("SteamBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        steam.transform.SetParent(go.transform, false);
        Place(steam.GetComponent<RectTransform>(), 0.5f, 0.5f, 0.5f, 0.5f, 0f, -92f, 400f, 56f);
        var sImg = steam.GetComponent<Image>();
        sImg.color = new Color(0f, 0.941f, 1f, 0.22f);
        var ol = steam.AddComponent<Outline>();
        ol.effectColor = Cyan;
        ol.effectDistance = new Vector2(2f, -2f);
        var btn = steam.GetComponent<Button>();
        btn.targetGraphic = sImg;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(OnWishlistClicked);
        demoSteamLabel = UiText(steam.transform, "L", 24, Cyan, TextAnchor.MiddleCenter);
        Stretch(demoSteamLabel.rectTransform);
        demoSteamLabel.raycastTarget = false;
        demoSteamLabel.text = Loc("Achievement_DemoAddWishlist", "加入心愿单");

        go.transform.SetAsLastSibling();
        go.SetActive(true);
    }

    void OnWishlistClicked()
    {
        UiButtonClickSfx.PlayClick();
        DemoGate.OpenWishlistPage();
    }

    GameObject MakeScroll(Transform parent, string name, out RectTransform content)
    {
        var scroll = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        scroll.transform.SetParent(parent, false);
        Stretch(scroll.GetComponent<RectTransform>());
        var img = scroll.GetComponent<Image>();
        img.color = Color.clear;
        img.raycastTarget = true;
        var maskGo = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        maskGo.transform.SetParent(scroll.transform, false);
        Stretch(maskGo.GetComponent<RectTransform>());
        maskGo.GetComponent<Image>().color = Color.white;
        maskGo.GetComponent<Mask>().showMaskGraphic = false;
        var contentGo = new GameObject("Content", typeof(RectTransform));
        contentGo.transform.SetParent(maskGo.transform, false);
        content = contentGo.GetComponent<RectTransform>();
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(0f, 100f);
        var sr = scroll.GetComponent<ScrollRect>();
        sr.viewport = maskGo.GetComponent<RectTransform>();
        sr.content = content;
        sr.horizontal = false;
        sr.movementType = ScrollRect.MovementType.Clamped;
        return scroll;
    }

    Text MakeBack(Transform parent)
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
            CloseToMain();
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
