// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 复刻 demos/boom-cube-leaderboard-demo.html（无背景网格、无色块光晕）。
/// </summary>
public class EndlessLeaderboardPageUi : MonoBehaviour
{
    public static EndlessLeaderboardPageUi Instance { get; private set; }

    const int CanvasSort = 5700;
    const string OrbitronResource = "Fonts/Orbitron SDF";
    const string BodyFontResource = "Fonts/AlibabaPuHuiTi-3-55-Regular SDF";
    const int RowH = 48;
    const int TopN = 20;

    static readonly Color Ink = new Color(0.910f, 0.969f, 1f, 1f);
    static readonly Color Muted = new Color(0.420f, 0.518f, 0.600f, 1f);
    static readonly Color Cyan = new Color(0f, 0.941f, 1f, 1f);
    static readonly Color Yellow = new Color(1f, 0.922f, 0.016f, 1f);
    static readonly Color Pink = new Color(1f, 0.239f, 0.498f, 1f);
    static readonly Color Line = new Color(0f, 0.941f, 1f, 0.22f);

    Canvas canvas;
    CanvasGroup group;
    RectTransform listContent;
    GameObject loadingRoot;
    RectTransform loadingSpinner;
    TextMeshProUGUI loadingLabelTmp;
    TextMeshProUGUI emptyLabelTmp;
    TextMeshProUGUI boardTitleTmp;
    TextMeshProUGUI subTmp;
    TextMeshProUGUI myRankLabelTmp;
    TextMeshProUGUI myRankValueTmp;
    TextMeshProUGUI myScoreLabelTmp;
    TextMeshProUGUI myScoreValueTmp;
    readonly List<RowUi> rows = new List<RowUi>();
    int loadToken;
    bool listReady;
    bool meReady;
    bool totalScoreMode;

    struct RowUi
    {
        public GameObject go;
        public Image bg;
        public TextMeshProUGUI rank;
        public TextMeshProUGUI name;
        public TextMeshProUGUI time;
        public TextMeshProUGUI score;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => Ensure();

    public static EndlessLeaderboardPageUi Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject(nameof(EndlessLeaderboardPageUi));
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<EndlessLeaderboardPageUi>();
        return Instance;
    }

    public static void Show() => ShowEndless();

    public static void ShowEndless()
    {
        var ui = Ensure();
        ui.totalScoreMode = false;
        ui.ShowInternal();
    }

    public static void ShowTotalScore()
    {
        var ui = Ensure();
        ui.totalScoreMode = true;
        ui.ShowInternal();
    }
    public static void Hide() { if (Instance != null) Instance.SetVisible(false); }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void ShowInternal()
    {
        if (canvas != null)
        {
            if (loadingSpinner != null) DOTween.Kill(loadingSpinner);
            Destroy(canvas.gameObject);
            canvas = null;
            rows.Clear();
            myRankLabelTmp = myRankValueTmp = myScoreLabelTmp = myScoreValueTmp = null;
            boardTitleTmp = null;
            subTmp = null;
            listContent = null;
            loadingRoot = null;
            loadingSpinner = null;
            loadingLabelTmp = null;
            emptyLabelTmp = null;
            group = null;
            listReady = meReady = false;
        }

        Build();
        SetVisible(true);
        SteamManager.TryInit();
        Refresh();

        if (group != null)
        {
            DOTween.Kill(group);
            group.alpha = 0f;
            group.DOFade(1f, 0.28f).SetUpdate(true);
        }
    }

    void Refresh()
    {
        int token = ++loadToken;
        listReady = false;
        meReady = false;
        ClearListVisual();
        BindMe(0, 0);
        SetLoading(true);

        SteamManager.TryInit();

        if (totalScoreMode)
        {
            listReady = true;
            meReady = true;
            BindList(new List<EndlessScoreEntry>());
            BindMe(0, 0);
            TryHideLoading();
            return;
        }

        if (!SteamEndlessLeaderboard.Available)
        {
            listReady = true;
            meReady = true;
            BindList(EndlessLeaderboardService.GetEntries());
            BindMeLocal();
            TryHideLoading();
            return;
        }

        var steam = SteamEndlessLeaderboard.Ensure();
        steam.DownloadTop(TopN, (ok, list) =>
        {
            if (token != loadToken || canvas == null) return;
            listReady = true;
            if (ok && list != null && list.Count > 0)
                BindList(list);
            else
                BindList(EndlessLeaderboardService.GetEntries());
            TryHideLoading();
        });
        steam.DownloadSelfStanding((ok, rank, score) =>
        {
            if (token != loadToken || canvas == null) return;
            meReady = true;
            if (ok && (rank > 0 || score > 0)) BindMe(rank, score);
            else BindMeLocal();
            TryHideLoading();
        });

        // 兜底：回调丢失时不要永久转圈
        StartCoroutine(FinishWithLocal(token, 12f));
    }

    System.Collections.IEnumerator FinishWithLocal(int token, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        if (token != loadToken || canvas == null) yield break;
        if (listReady && meReady) yield break;

        if (!listReady)
        {
            listReady = true;
            BindList(EndlessLeaderboardService.GetEntries());
        }
        if (!meReady)
        {
            meReady = true;
            BindMeLocal();
        }
        Debug.LogWarning("[EndlessLeaderboard] " +
            (SteamEndlessLeaderboard.LastError ?? "Steam 回调超时，已显示本地榜"));
        TryHideLoading();
    }

    void TryHideLoading()
    {
        if (listReady)
            SetLoading(false);
    }

    void SetLoading(bool on)
    {
        if (loadingRoot != null) loadingRoot.SetActive(on);
        if (loadingSpinner != null)
        {
            DOTween.Kill(loadingSpinner);
            if (on)
            {
                loadingSpinner.localEulerAngles = Vector3.zero;
                loadingSpinner.DORotate(new Vector3(0f, 0f, -360f), 0.9f, RotateMode.FastBeyond360)
                    .SetEase(Ease.Linear)
                    .SetLoops(-1, LoopType.Restart)
                    .SetUpdate(true);
            }
        }
        if (loadingLabelTmp != null)
            loadingLabelTmp.text = Loc("Leaderboard_LoadingSteam", "正在从 Steam 拉取…");
        if (emptyLabelTmp != null && on)
            emptyLabelTmp.gameObject.SetActive(false);
        if (listContent != null)
            listContent.gameObject.SetActive(true);
    }

    void ClearListVisual()
    {
        for (int i = 0; i < rows.Count; i++)
            if (rows[i].go != null) rows[i].go.SetActive(false);
        if (emptyLabelTmp != null) emptyLabelTmp.gameObject.SetActive(false);
        if (listContent != null)
        {
            listContent.sizeDelta = new Vector2(0f, RowH);
            listContent.anchoredPosition = Vector2.zero;
        }
    }

    void BindList(IReadOnlyList<EndlessScoreEntry> src)
    {
        ApplyKindCopy();
        var list = PrepareDisplayList(src);

        if (listContent != null)
        {
            listContent.gameObject.SetActive(true);
            listContent.sizeDelta = new Vector2(0f, Mathf.Max(list.Count, 1) * RowH);
            listContent.anchoredPosition = Vector2.zero;
        }

        for (int i = 0; i < rows.Count; i++)
            rows[i].go.SetActive(false);

        if (emptyLabelTmp != null)
        {
            bool empty = list.Count == 0;
            emptyLabelTmp.gameObject.SetActive(empty);
            if (empty)
            {
                string err = SteamManager.LastInitError;
                emptyLabelTmp.text = !totalScoreMode && !SteamManager.Initialized && !string.IsNullOrEmpty(err)
                    ? err
                    : (totalScoreMode
                        ? Loc("Leaderboard_TotalEmpty", "暂无记录")
                        : Loc("Leaderboard_Empty", "暂无记录，去无限模式冲一局吧"));
            }
        }

        for (int i = 0; i < list.Count; i++)
        {
            EnsureRow(i);
            var r = rows[i];
            r.go.SetActive(true);
            ((RectTransform)r.go.transform).anchoredPosition = new Vector2(0f, -i * RowH);

            var e = list[i];
            int rank = i + 1;
            r.rank.text = "#" + rank.ToString("00");
            r.rank.color = rank == 1 ? Yellow : rank == 2 ? Cyan : rank == 3 ? Pink : Muted;
            r.name.text = string.IsNullOrEmpty(e.playerName) ? Loc("Leaderboard_DefaultName", "玩家") : e.playerName;
            r.name.color = Ink;
            r.time.text = e.playSeconds > 0 ? EndlessLeaderboardService.FormatPlayTime(e.playSeconds) : "—";
            r.time.color = Muted;
            r.score.text = e.score.ToString("N0");
            r.score.color = rank == 1 ? Yellow : Cyan;

            if (rank == 1) r.bg.color = new Color(1f, 0.922f, 0.016f, 0.10f);
            else if (rank == 2) r.bg.color = new Color(0f, 0.941f, 1f, 0.08f);
            else if (rank == 3) r.bg.color = new Color(1f, 0.239f, 0.498f, 0.07f);
            else r.bg.color = Color.clear;
        }
    }

    static List<EndlessScoreEntry> PrepareDisplayList(IReadOnlyList<EndlessScoreEntry> src)
    {
        var result = new List<EndlessScoreEntry>();
        if (src == null) return result;
        for (int i = 0; i < src.Count && result.Count < TopN; i++)
            if (src[i] != null && src[i].score > 0)
                result.Add(src[i]);
        return result;
    }

    void BindMeLocal()
    {
        int best = SaveManager.GetEndlessBestScore();
        if (best <= 0)
        {
            BindMe(0, 0);
            return;
        }
        var list = EndlessLeaderboardService.GetEntries();
        int rank = 1;
        for (int i = 0; i < list.Count; i++)
            if (list[i] != null && list[i].score > best) rank++;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null && list[i].score == best) { rank = i + 1; break; }
        }
        BindMe(rank, best);
    }

    void BindMe(int rank, int score)
    {
        string rankVal = rank > 0 ? "#" + rank : "—";
        string scoreVal = score > 0 ? score.ToString("N0") : "—";

        if (myRankLabelTmp != null)
        {
            myRankLabelTmp.text = Loc("Leaderboard_MyRank", "我的排名：");
            myRankLabelTmp.gameObject.SetActive(true);
        }
        if (myRankValueTmp != null)
        {
            myRankValueTmp.text = rankVal;
            myRankValueTmp.color = Yellow;
            myRankValueTmp.gameObject.SetActive(true);
            myRankValueTmp.ForceMeshUpdate();
        }
        if (myScoreLabelTmp != null)
        {
            myScoreLabelTmp.text = Loc("Leaderboard_MyScore", "我的分数：");
            myScoreLabelTmp.gameObject.SetActive(true);
        }
        if (myScoreValueTmp != null)
        {
            myScoreValueTmp.text = scoreVal;
            myScoreValueTmp.color = Cyan;
            myScoreValueTmp.gameObject.SetActive(true);
            myScoreValueTmp.ForceMeshUpdate();
        }
    }

    void ApplyKindCopy()
    {
        if (totalScoreMode)
        {
            SetTitle(Loc("Leaderboard_TotalTitle", "总得分排行"));
            if (subTmp != null)
                subTmp.text = Loc("Leaderboard_TotalSub", "关卡模式 · 全球前 20");
            if (emptyLabelTmp != null)
                emptyLabelTmp.text = Loc("Leaderboard_TotalEmpty", "暂无记录");
        }
        else
        {
            SetTitle(Loc("Leaderboard_GlobalTitle", "全球排行榜"));
            if (subTmp != null)
                subTmp.text = Loc("Leaderboard_Sub", "无限模式 · 全球前 20");
            if (emptyLabelTmp != null)
                emptyLabelTmp.text = Loc("Leaderboard_Empty", "暂无记录，去无限模式冲一局吧");
        }
    }

    void SetTitle(string t)
    {
        if (boardTitleTmp != null) boardTitleTmp.text = t;
    }

    void EnsureRow(int index)
    {
        while (rows.Count <= index)
        {
            int i = rows.Count;
            var go = new GameObject("Row" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(listContent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(0f, RowH);

            var bg = go.GetComponent<Image>();
            bg.color = Color.clear;
            bg.raycastTarget = false;

            var sep = Img(go.transform, "Sep", new Color(1f, 1f, 1f, 0.04f));
            var srt = sep.rectTransform;
            srt.anchorMin = new Vector2(0f, 0f);
            srt.anchorMax = new Vector2(1f, 0f);
            srt.pivot = new Vector2(0.5f, 0f);
            srt.sizeDelta = new Vector2(0f, 1f);

            var rankT = Tmp(go.transform, "Rank", 28f, Muted, true);
            SetCell(rankT.rectTransform, 22f, 94f);
            rankT.alignment = TextAlignmentOptions.Left;

            // 22 pad | 72 rank | name flex | 8 | SCORE(~168, 够 8 位) | 100 gap | TIME(~88) | 22 pad
            var nameT = Tmp(go.transform, "Name", 24f, Ink, false);
            SetCellFlex(nameT.rectTransform, 102f, 386f);
            nameT.alignment = TextAlignmentOptions.Left;
            nameT.fontStyle = FontStyles.Bold;

            var scoreT = Tmp(go.transform, "Score", 26f, Cyan, true);
            SetCellFromRight(scoreT.rectTransform, 210f, 378f); // width 168，装下 99,999,999；相对 TIME 再左移 100
            scoreT.alignment = TextAlignmentOptions.Right;

            var timeT = Tmp(go.transform, "Time", 22f, Muted, true);
            SetCellFromRight(timeT.rectTransform, 22f, 110f); // width 88
            timeT.alignment = TextAlignmentOptions.Right;

            rows.Add(new RowUi { go = go, bg = bg, rank = rankT, name = nameT, time = timeT, score = scoreT });
        }
    }

    static void SetCell(RectTransform rt, float left, float rightEdgeFromLeft)
    {
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(left, 0f);
        rt.sizeDelta = new Vector2(rightEdgeFromLeft - left, 0f);
    }

    static void SetCellFlex(RectTransform rt, float left, float right)
    {
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.offsetMin = new Vector2(left, 4f);
        rt.offsetMax = new Vector2(-right, -4f);
    }

    static void SetCellFromRight(RectTransform rt, float rightPad, float widthPlusPad)
    {
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = new Vector2(-rightPad, 0f);
        rt.sizeDelta = new Vector2(widthPlusPad - rightPad, 0f);
    }

    void Build()
    {
        var root = new GameObject("EndlessLeaderboardCanvas", typeof(RectTransform));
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
        var rootRt = root.GetComponent<RectTransform>();
        Stretch(rootRt);

        // 与首页同一套网格背景（不要下落方块）
        Stretch(Img(root.transform, "HtmlSolidBackdrop", Color.black).rectTransform);

        var worldGo = new GameObject("HtmlWorldLayer", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        worldGo.transform.SetParent(root.transform, false);
        Stretch(worldGo.GetComponent<RectTransform>());
        var worldRaw = worldGo.GetComponent<RawImage>();
        worldRaw.raycastTarget = false;
        worldRaw.color = Color.white;
        worldRaw.texture = HtmlStyleHomeMenu.BuildHtmlWorldTexture(640, 360);

        // 整页贴顶，避免居中裁掉 BOOM CUBE
        var page = new GameObject("Page", typeof(RectTransform));
        page.transform.SetParent(root.transform, false);
        var pageRt = page.GetComponent<RectTransform>();
        pageRt.anchorMin = new Vector2(0.5f, 1f);
        pageRt.anchorMax = new Vector2(0.5f, 1f);
        pageRt.pivot = new Vector2(0.5f, 1f);
        pageRt.sizeDelta = new Vector2(720f, 980f);
        pageRt.anchoredPosition = new Vector2(0f, -24f);

        // —— Brand：BOOM(青) + 间隙 + CUBE(黄) ——
        var boomCyan = Tmp(page.transform, "BoomCyan", 64f, Cyan, true);
        boomCyan.text = "BOOM";
        boomCyan.alignment = TextAlignmentOptions.Center;
        boomCyan.characterSpacing = 8f;
        Place(boomCyan.rectTransform, 0.5f, 1f, 0.5f, 1f, -130f, -8f, 280f, 70f);

        var boomYellow = Tmp(page.transform, "BoomYellow", 64f, Yellow, true);
        boomYellow.text = "CUBE";
        boomYellow.alignment = TextAlignmentOptions.Center;
        boomYellow.characterSpacing = 8f;
        Place(boomYellow.rectTransform, 0.5f, 1f, 0.5f, 1f, 130f, -8f, 280f, 70f);

        subTmp = Tmp(page.transform, "Sub", 18f, Muted, false);
        subTmp.fontStyle = FontStyles.Normal;
        subTmp.alignment = TextAlignmentOptions.Center;
        Place(subTmp.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -88f, 700f, 24f);

        // —— Board ——
        var board = new GameObject("Board", typeof(RectTransform));
        board.transform.SetParent(page.transform, false);
        Place(board.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, -128f, 720f, 660f);

        var boardBg = Img(board.transform, "BoardBg", new Color(0.02f, 0.03f, 0.05f, 0.82f));
        Stretch(boardBg.rectTransform);

        var boardBgTop = Img(board.transform, "BoardBgTop", new Color(0f, 0.94f, 1f, 0.04f));
        boardBgTop.rectTransform.anchorMin = new Vector2(0f, 0.72f);
        boardBgTop.rectTransform.anchorMax = new Vector2(1f, 1f);
        boardBgTop.rectTransform.offsetMin = boardBgTop.rectTransform.offsetMax = Vector2.zero;

        Edge(board.transform, true);
        Edge(board.transform, false);
        Rail(board.transform, true);
        Rail(board.transform, false);

        boardTitleTmp = Tmp(board.transform, "BoardTitle", 15f, Cyan, false);
        LocalizationManager.SafeSetText(boardTitleTmp, Loc("Leaderboard_GlobalTitle", "全球排行榜"), ResolveBody());
        boardTitleTmp.fontStyle = FontStyles.Bold;
        boardTitleTmp.characterSpacing = 4f;
        boardTitleTmp.alignment = TextAlignmentOptions.Center;
        Place(boardTitleTmp.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -14f, 680f, 24f);

        var headRank = Tmp(board.transform, "HRank", 13f, Muted, true);
        headRank.text = "RANK";
        headRank.characterSpacing = 8f;
        headRank.alignment = TextAlignmentOptions.Left;
        Place(headRank.rectTransform, 0f, 1f, 0f, 1f, 22f, -46f, 72f, 20f);

        var headPlayer = Tmp(board.transform, "HPlayer", 13f, Muted, true);
        headPlayer.text = "PLAYER";
        headPlayer.characterSpacing = 8f;
        headPlayer.alignment = TextAlignmentOptions.Left;
        Place(headPlayer.rectTransform, 0f, 1f, 0f, 1f, 102f, -46f, 200f, 20f);

        var headScore = Tmp(board.transform, "HScore", 13f, Muted, true);
        headScore.text = "SCORE";
        headScore.characterSpacing = 8f;
        headScore.alignment = TextAlignmentOptions.Right;
        Place(headScore.rectTransform, 1f, 1f, 1f, 1f, -210f, -46f, 168f, 20f);

        var headTime = Tmp(board.transform, "HTime", 13f, Muted, true);
        headTime.text = "TIME";
        headTime.characterSpacing = 8f;
        headTime.alignment = TextAlignmentOptions.Right;
        Place(headTime.rectTransform, 1f, 1f, 1f, 1f, -22f, -46f, 88f, 20f);

        var headLine = Img(board.transform, "HeadLine", new Color(0f, 0.941f, 1f, 0.10f));
        Place(headLine.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -70f, 676f, 1f);

        // 列表：底部留给左右并排的「我的排名 | 我的分数」
        var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        scrollGo.transform.SetParent(board.transform, false);
        Place(scrollGo.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, -78f, 720f, 460f);
        var scrollImg = scrollGo.GetComponent<Image>();
        scrollImg.color = new Color(0, 0, 0, 0.001f);
        scrollImg.raycastTarget = true;

        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        viewport.transform.SetParent(scrollGo.transform, false);
        Stretch(viewport.GetComponent<RectTransform>());
        var vpImg = viewport.GetComponent<Image>();
        vpImg.color = new Color(1, 1, 1, 0.002f);
        vpImg.raycastTarget = true;

        var content = new GameObject("Content", typeof(RectTransform));
        content.transform.SetParent(viewport.transform, false);
        listContent = content.GetComponent<RectTransform>();
        listContent.anchorMin = new Vector2(0f, 1f);
        listContent.anchorMax = new Vector2(1f, 1f);
        listContent.pivot = new Vector2(0.5f, 1f);
        listContent.anchoredPosition = Vector2.zero;
        listContent.sizeDelta = new Vector2(0f, TopN * RowH);

        var scroll = scrollGo.GetComponent<ScrollRect>();
        scroll.viewport = viewport.GetComponent<RectTransform>();
        scroll.content = listContent;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 42f;

        // Loading / 空状态（盖在列表区）— 默认隐藏，避免 Steam 卡住时一直挡着
        loadingRoot = new GameObject("Loading", typeof(RectTransform));
        loadingRoot.transform.SetParent(board.transform, false);
        Place(loadingRoot.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, -78f, 720f, 460f);
        loadingRoot.SetActive(false);

        var spinImg = Img(loadingRoot.transform, "Spinner", new Color(0f, 0.941f, 1f, 0.15f));
        loadingSpinner = spinImg.rectTransform;
        Place(loadingSpinner, 0.5f, 0.5f, 0.5f, 0.5f, 0f, 28f, 42f, 42f);
        var spinOl = loadingRoot.transform.Find("Spinner").gameObject.AddComponent<Outline>();
        spinOl.effectColor = Cyan;
        spinOl.effectDistance = new Vector2(2f, -2f);

        loadingLabelTmp = Tmp(loadingRoot.transform, "LoadingLabel", 22f, Muted, false);
        loadingLabelTmp.fontStyle = FontStyles.Normal;
        loadingLabelTmp.alignment = TextAlignmentOptions.Center;
        loadingLabelTmp.text = Loc("Leaderboard_LoadingSteam", "正在从 Steam 拉取…");
        Place(loadingLabelTmp.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0f, -28f, 560f, 32f);

        emptyLabelTmp = Tmp(board.transform, "EmptyLabel", 20f, Muted, false);
        emptyLabelTmp.fontStyle = FontStyles.Normal;
        emptyLabelTmp.alignment = TextAlignmentOptions.Center;
        emptyLabelTmp.enableWordWrapping = true;
        emptyLabelTmp.text = Loc("Leaderboard_Empty", "暂无记录，去无限模式冲一局吧");
        Place(emptyLabelTmp.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -300f, 560f, 96f);
        emptyLabelTmp.gameObject.SetActive(false);

        var div = Img(board.transform, "Div", new Color(0f, 0.941f, 1f, 0.4f));
        Place(div.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -552f, 560f, 2f);

        // —— 我的排名（左）| 我的分数（右），同一行 ——
        const float meY = 48f;
        myRankLabelTmp = Tmp(board.transform, "MyRankL", 24f, Ink, false);
        myRankLabelTmp.fontStyle = FontStyles.Normal;
        myRankLabelTmp.text = Loc("Leaderboard_MyRank", "我的排名：");
        myRankLabelTmp.alignment = TextAlignmentOptions.Right;
        Place(myRankLabelTmp.rectTransform, 0.25f, 0f, 1f, 0.5f, -6f, meY, 160f, 34f);

        myRankValueTmp = Tmp(board.transform, "MyRankV", 28f, Yellow, true);
        myRankValueTmp.text = "—";
        myRankValueTmp.alignment = TextAlignmentOptions.Left;
        Place(myRankValueTmp.rectTransform, 0.25f, 0f, 0f, 0.5f, 6f, meY, 120f, 34f);

        myScoreLabelTmp = Tmp(board.transform, "MyScoreL", 24f, Ink, false);
        myScoreLabelTmp.fontStyle = FontStyles.Normal;
        myScoreLabelTmp.text = Loc("Leaderboard_MyScore", "我的分数：");
        myScoreLabelTmp.alignment = TextAlignmentOptions.Right;
        Place(myScoreLabelTmp.rectTransform, 0.75f, 0f, 1f, 0.5f, -6f, meY, 160f, 34f);

        myScoreValueTmp = Tmp(board.transform, "MyScoreV", 28f, Cyan, true);
        myScoreValueTmp.text = "—";
        myScoreValueTmp.alignment = TextAlignmentOptions.Left;
        Place(myScoreValueTmp.rectTransform, 0.75f, 0f, 0f, 0.5f, 6f, meY, 140f, 34f);

        // foot：去体验正式版（点击跳转 Steam 商店）
        var footGo = new GameObject("Foot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        footGo.transform.SetParent(page.transform, false);
        Place(footGo.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, -810f, 360f, 36f);
        var footImg = footGo.GetComponent<Image>();
        footImg.color = new Color(0, 0, 0, 0.01f);
        footImg.raycastTarget = true;
        var footBtn = footGo.GetComponent<Button>();
        footBtn.targetGraphic = footImg;
        footBtn.transition = Selectable.Transition.None;
        footBtn.onClick.AddListener(() =>
        {
            Application.OpenURL(DemoGate.SteamStoreUrl);
        });
        var foot = Tmp(footGo.transform, "L", 16f, Cyan, false);
        foot.fontStyle = FontStyles.Normal;
        foot.alignment = TextAlignmentOptions.Center;
        foot.raycastTarget = false;
        foot.text = Loc("Leaderboard_TryFullVersion", "去体验正式版");
        Stretch(foot.rectTransform);
        // 下划线暗示可点
        var footUl = Img(footGo.transform, "Ul", new Color(0f, 0.941f, 1f, 0.45f));
        Place(footUl.rectTransform, 0.5f, 0f, 0.5f, 0f, 0f, 4f, 160f, 1f);

        // back
        var back = new GameObject("Back", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        back.transform.SetParent(page.transform, false);
        Place(back.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, -860f, 200f, 46f);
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
            SetVisible(false);
            HtmlStyleHomeMenu.Instance?.ShowRankSelect();
        });
        var backLabel = Tmp(back.transform, "L", 22f, Cyan, false);
        Stretch(backLabel.rectTransform);
        LocalizationManager.SafeSetText(backLabel, Loc("Button_Back", "返回"), ResolveBody());
        backLabel.fontStyle = FontStyles.Bold;
        backLabel.alignment = TextAlignmentOptions.Center;
        backLabel.raycastTarget = false;
    }

    static void Edge(Transform parent, bool top)
    {
        var e = Img(parent, top ? "TopEdge" : "BotEdge", Line);
        var rt = e.rectTransform;
        rt.anchorMin = top ? new Vector2(0f, 1f) : new Vector2(0f, 0f);
        rt.anchorMax = top ? new Vector2(1f, 1f) : new Vector2(1f, 0f);
        rt.pivot = top ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(0f, 1f);
        rt.anchoredPosition = Vector2.zero;
    }

    static void Rail(Transform parent, bool left)
    {
        var e = Img(parent, left ? "RailL" : "RailR", new Color(0f, 0.941f, 1f, 0.3f));
        var rt = e.rectTransform;
        rt.anchorMin = left ? new Vector2(0f, 0f) : new Vector2(1f, 0f);
        rt.anchorMax = left ? new Vector2(0f, 1f) : new Vector2(1f, 1f);
        rt.pivot = left ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
        rt.sizeDelta = new Vector2(1f, 0f);
        rt.anchoredPosition = Vector2.zero;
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

    static Image Img(Transform parent, string name, Color c)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
        return img;
    }

    static TextMeshProUGUI Tmp(Transform parent, string name, float size, Color c, bool orbitron)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = size;
        tmp.color = c;
        tmp.fontStyle = FontStyles.Bold;
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = false;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.richText = false;
        var font = orbitron ? ResolveOrbitron() : ResolveBody();
        if (font == null) font = ResolveBody();
        if (font == null) font = TMP_Settings.defaultFontAsset;
        if (font != null) tmp.font = font;
        return tmp;
    }

    void SetVisible(bool on)
    {
        if (!on && loadingSpinner != null) DOTween.Kill(loadingSpinner);
        if (canvas != null) canvas.gameObject.SetActive(on);
        if (on && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    static TMP_FontAsset s_orbitron, s_body;

    static TMP_FontAsset ResolveOrbitron()
    {
        if (s_orbitron != null) return s_orbitron;
        s_orbitron = Resources.Load<TMP_FontAsset>(OrbitronResource);
#if UNITY_EDITOR
        if (s_orbitron == null)
            s_orbitron = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/Fonts/N/Orbitron-VariableFont_wght SDF.asset");
#endif
        if (s_orbitron == null)
        {
            foreach (var a in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (a != null && a.name.IndexOf("Orbitron", System.StringComparison.OrdinalIgnoreCase) >= 0)
                { s_orbitron = a; break; }
            }
        }
        return s_orbitron;
    }

    static TMP_FontAsset ResolveBody()
    {
        return LocalizationManager.GetCurrentFont()
            ?? LocalizationManager.GetChineseUiFont()
            ?? TMP_Settings.defaultFontAsset;
    }

    static string Loc(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        return string.IsNullOrEmpty(t) || t == key ? fallback : t;
    }
}
