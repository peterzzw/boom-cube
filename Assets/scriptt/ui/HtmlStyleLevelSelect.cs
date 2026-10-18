// SPDX-License-Identifier: MIT
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using DG.Tweening;

/// <summary>
/// 对齐 demo/levels.html 第一版 Mission Select：图层顺序、切角渐变贴图、方块氛围层。
/// </summary>
public class HtmlStyleLevelSelect : MonoBehaviour
{
    public static HtmlStyleLevelSelect Instance { get; private set; }

    static int Slots => ChapterUtil.LevelsPerChapter;
    int LevelIdOf(int slot) => ChapterUtil.LevelIdOf(chapterIndex, slot);
    static int LevelIdOf(int chapter, int slot) => ChapterUtil.LevelIdOf(chapter, slot);

    static readonly Color Boom = new Color(0f, 0.941f, 1f, 1f);
    static readonly Color Cube = new Color(0f, 0.867f, 0.094f, 1f);
    static readonly Color Hot = new Color(1f, 0.922f, 0.016f, 1f);
    static readonly Color Ink = new Color(0.918f, 0.965f, 1f, 1f);
    static readonly Color Muted = new Color(0.745f, 0.843f, 0.922f, 0.62f);
    static readonly Color Locked = new Color(0.290f, 0.333f, 0.392f, 1f);
    static readonly Color ConfirmFill = new Color(1f, 0.902f, 0.290f, 1f);
    static readonly Color ConfirmInk = new Color(0.086f, 0.071f, 0f, 1f);
    static readonly Color GhostFill = new Color(0.05f, 0.09f, 0.16f, 0.94f);
    static readonly Color GhostLine = new Color(1f, 1f, 1f, 0.22f);
    static readonly Color BtnOffFill = new Color(0.22f, 0.25f, 0.29f, 0.95f);
    static readonly Color BtnOffInk = new Color(0.54f, 0.57f, 0.61f, 1f);
    static readonly Color[] ChapterTint =
    {
        new Color(0f, 0.941f, 1f),
        new Color(1f, 0.420f, 0.290f),
        new Color(1f, 0.922f, 0.016f),
        new Color(0f, 0.867f, 0.094f),
        new Color(0.369f, 0.906f, 1f),
    };

    const int ChapterCount = 5;

    static TMP_FontAsset uiFont;
    static Sprite whiteSprite;
    static Sprite chipSprite;
    static Sprite softGlow;
    static Sprite padDone, padOpen, padLocked;
    static Sprite round12Sprite;
    static Texture2D worldTex;
    static Texture2D arenaGridTex;
    static Sprite beamSprite;
    static Sprite shineSprite;
    static Sprite skillUnlockSprite;
    static Sprite unlockGradSprite;
    static Sprite trialGradSprite;
    static Sprite unlockLockSprite;
    static Sprite trialMarkSprite;
    static Sprite markHaloSprite;
    static Texture2D scanTex;

    GameObject overlay;
    RectTransform uiRoot;
    RectTransform chaptersHost;
    RectTransform gridHost;
    RoguelikeMapView rogueMap;
    ChapterLevelChainView levelChain;
    RectTransform boardRt;
    RectTransform detailRt;
    Image boardBeam;
    Image playImg;
    Image statusBg;
    TextMeshProUGUI eyebrowTmp, titleTmp, subTmp, backLabelTmp;
    TextMeshProUGUI chapterTitleTmp, chapterDisTmp, legendTmp, detailLabelTmp;
    TextMeshProUGUI levelNoTmp, levelChapterTmp, levelStatusTmp, levelTipTmp, playLabelTmp;
    RectTransform unlockBoxRt;
    RectTransform unlockListRt;
    TextMeshProUGUI unlockTitleTmp;
    Image unlockBoxBg;
    Image unlockHeadIco;
    Image unlockHeadGlow;
    Outline unlockBoxOl;
    readonly List<UnlockSkillRow> unlockRows = new List<UnlockSkillRow>();

    struct UnlockSkillRow
    {
        public GameObject go;
        public Image bar;
        public TextMeshProUGUI name;
        public TextMeshProUGUI desc;
    }
    TextMeshProUGUI footHintTmp, footEscTmp;
    Button playBtn;
    Image restartImg;
    Button restartBtn;
    TextMeshProUGUI restartLabelTmp;
    Outline restartFocusOl;

    // 试玩：未开放章节蒙层
    GameObject demoMaskGo;
    TextMeshProUGUI demoTitleTmp;
    TextMeshProUGUI demoBodyTmp;
    Button demoSteamBtn;
    TextMeshProUGUI demoSteamLabel;
    class ChapterCell
    {
        public GameObject go;
        public RectTransform rt;
        public Image bg;
        public Outline outline;
        public Image glow;
        public TextMeshProUGUI no;
        public TextMeshProUGUI name;
        public RectTransform fillRt;
        public Image fillImg;
        public Button btn;
    }

    class LevelCell
    {
        public GameObject go;
        public RectTransform rt;
        public Image glow;
        public Image pad;
        public Image ring;
        public Outline ringOl;
        public TextMeshProUGUI num;
        public TextMeshProUGUI badge;
        public RectTransform unlockHold;
        public Image unlockGlow;
        public Image unlockIco;
        public CanvasGroup cg;
        public Button btn;
        public int slot;
    }

    readonly List<ChapterCell> chapterCells = new List<ChapterCell>();
    readonly List<LevelCell> levelCells = new List<LevelCell>();
    readonly List<Button> focusButtons = new List<Button>();

    Button backBtn;
    int focusIndex;
    Outline backFocusOl;
    Outline playFocusOl;

    enum FocusZone { Back, Chapter, Level, Play, Restart }
    FocusZone focusZone = FocusZone.Level;

    int chapterIndex;
    int levelIndex;
    Color theme = Boom;
    bool IsRogueChapter => ChapterUtil.IsRogueUiChapter(chapterIndex);
    bool UsesLevelChain =>
        chapterIndex >= ChapterUtil.UiChapter2Index && chapterIndex <= ChapterUtil.UiChapter4Index;
    bool built;
    bool oldHidden;
    bool laidOut;
    /// <summary>打开关卡页后忽略确认键若干帧，避免首页 Enter「选择关卡」同帧又触发开第一关。</summary>
    int ignoreConfirmUntilFrame;

    /// <summary>关卡选择指定开局后，短时间内忽略主菜单 startGame 对 levelIndex 的覆盖。</summary>
    public static int LockedLevelId { get; private set; }
    public static int LockedLevelFrame { get; private set; }

    public static void LockLevelStart(int levelId)
    {
        LockedLevelId = levelId;
        LockedLevelFrame = Time.frameCount;
        StatusContant.levelIndex = levelId;
    }

    /// <summary>若本帧/刚由关卡页指定了关卡，返回 true 并写回 StatusContant。</summary>
    public static bool TryConsumeLevelLock()
    {
        if (LockedLevelId <= 0) return false;
        // 同帧或紧随其后的 Submit 都算
        if (Time.frameCount - LockedLevelFrame > 2)
        {
            LockedLevelId = 0;
            return false;
        }
        StatusContant.levelIndex = LockedLevelId;
        return true;
    }

    public static void ClearLevelLock()
    {
        LockedLevelId = 0;
    }

    /// <summary>关卡选择页是否正在显示（供其它导航避开抢键）。</summary>
    public bool IsOpen => overlay != null && overlay.activeInHierarchy;

    public void HideOverlay()
    {
        if (overlay != null)
            overlay.SetActive(false);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("HtmlStyleLevelSelect");
        DontDestroyOnLoad(go);
        go.AddComponent<HtmlStyleLevelSelect>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        CacheFonts();
        LocalizationManager.OnLanguageChanged += OnLanguageChanged;
        StartCoroutine(CoPrewarmUi());
    }

    void OnDestroy()
    {
        LocalizationManager.OnLanguageChanged -= OnLanguageChanged;
        if (Instance == this) Instance = null;
    }

    void OnLanguageChanged()
    {
        if (!built || overlay == null) return;
        ApplyFonts();
        ApplyStaticLocalizedTexts();
        RefreshChapterVisuals();
        RefreshLevelVisuals();
        RefreshDetail();
        RefreshDemoOverlay();
    }

    static string L(string key, params object[] args) => LocalizationManager.GetText(key, args);

    string LegendHtml()
    {
        string skill = L("Select_SkillUnlockLegend");
        if (IsMissingLoc(skill, "Select_SkillUnlockLegend"))
            skill = "解锁技能";
        string trial = TrialLabel();
        return
            $"<color=#{ColorUtility.ToHtmlStringRGB(Cube)}>◆ {L("Info_Togame_3")}</color>\n" +
            $"<color=#{ColorUtility.ToHtmlStringRGB(Boom)}>◆ {L("Info_Togame_2")}</color>\n" +
            $"<color=#{ColorUtility.ToHtmlStringRGB(Locked)}>◆ {L("Info_Togame_1")}</color>\n" +
            $"<color=#{ColorUtility.ToHtmlStringRGB(Hot)}>◆ {skill}</color>\n" +
            $"<color=#{ColorUtility.ToHtmlStringRGB(Boom)}>◆ {trial}</color>";
    }

    static bool IsSelectTrial(int levelId) =>
        levelId == ChapterUtil.PushWallLevelId;

    static string TrialLabel()
    {
        string t = L("Select_TrialLegend");
        if (IsMissingLoc(t, "Select_TrialLegend"))
            t = "体验局";
        return t;
    }

    static bool HasSkillUnlock(int levelId)
    {
        if (IsSelectTrial(levelId)) return false;
        for (int i = 0; i < SkillCatalog.Count; i++)
        {
            if (SkillCatalog.GetUnlockLevel(i) == levelId)
                return true;
        }
        return false;
    }

    static List<(string name, string desc)> SkillsUnlockingAt(int levelId)
    {
        var list = new List<(string, string)>(8);
        if (levelId <= 0) return list;
        for (int i = 0; i < SkillCatalog.Count; i++)
        {
            if (SkillCatalog.GetUnlockLevel(i) != levelId) continue;
            string name = SkillCatalog.GetName(i);
            if (string.IsNullOrEmpty(name)) continue;
            list.Add((name, SkillCatalog.GetDesc(i)));
        }
        return list;
    }

    void LayoutUnlockBox(int levelId)
    {
        if (unlockBoxRt == null || unlockListRt == null)
            return;
        bool trial = IsSelectTrial(levelId);
        var skills = trial ? TrialPoints() : SkillsUnlockingAt(levelId);
        bool show = skills.Count > 0;
        unlockBoxRt.gameObject.SetActive(show);
        const float actionH = 50f;
        const float actionGap = 12f;
        const float actionBottom = 20f;
        float actions = actionBottom + actionH * 2f + actionGap;
        const float HeadH = 22f;
        const float Pad = 11f;
        const float Gap = 7f;
        const float RowH = 52f;
        float need = Pad + HeadH + 8f + skills.Count * (RowH + Gap) - Gap + Pad;
        float boxH = show ? Mathf.Clamp(need, 96f, 228f) : 0f;
        unlockBoxRt.anchorMin = new Vector2(0f, 0f);
        unlockBoxRt.anchorMax = new Vector2(1f, 0f);
        unlockBoxRt.pivot = new Vector2(0.5f, 0f);
        unlockBoxRt.offsetMin = new Vector2(18f, actions + 8f);
        unlockBoxRt.offsetMax = new Vector2(-18f, actions + 8f + boxH);
        if (levelTipTmp != null)
        {
            var tipRt = levelTipTmp.rectTransform;
            tipRt.offsetMin = new Vector2(18f, actions + 16f + (show ? boxH + 8f : 0f));
        }
        if (!show)
        {
            if (unlockHeadGlow != null)
                unlockHeadGlow.DOKill();
            return;
        }

        ApplyInfoBoxTheme(trial);
        string title = trial ? TrialLabel() : L("Select_SkillUnlockTitle");
        if (!trial && IsMissingLoc(title, "Select_SkillUnlockTitle"))
            title = "本关将解锁技能";
        if (unlockTitleTmp != null)
        {
            LocalizationManager.SafeSetText(unlockTitleTmp, title, LocalizationManager.GetCurrentFont() ?? uiFont);
            unlockTitleTmp.color = trial ? Boom : Hot;
        }

        Color nameCol = trial ? new Color(0.78f, 0.98f, 1f) : new Color(1f, 0.965f, 0.784f);
        Color barCol = trial ? Boom : Hot;
        EnsureUnlockRows(skills.Count);
        for (int i = 0; i < unlockRows.Count; i++)
        {
            bool on = i < skills.Count;
            unlockRows[i].go.SetActive(on);
            if (!on) continue;
            unlockRows[i].name.text = skills[i].name;
            unlockRows[i].name.color = nameCol;
            if (unlockRows[i].bar != null)
                unlockRows[i].bar.color = barCol;
            unlockRows[i].desc.text = skills[i].desc ?? "";
            unlockRows[i].desc.gameObject.SetActive(!string.IsNullOrEmpty(skills[i].desc));
        }
    }

    void ApplyInfoBoxTheme(bool trial)
    {
        if (unlockBoxBg != null)
            unlockBoxBg.sprite = trial ? TrialGradSprite() : UnlockGradSprite();
        if (unlockBoxOl != null)
            unlockBoxOl.effectColor = trial
                ? new Color(Boom.r, Boom.g, Boom.b, 0.5f)
                : new Color(Hot.r, Hot.g, Hot.b, 0.42f);
        Sprite headMark = trial ? TrialMarkSprite() : UnlockLockSprite();
        Color halo = trial ? Boom : Hot;
        RectTransform headHold = unlockHeadIco != null
            ? unlockHeadIco.rectTransform.parent as RectTransform
            : null;
        PulseMarkHalo(unlockHeadGlow, unlockHeadIco, headHold, headMark, halo, false, 36f);
    }

    static List<(string name, string desc)> TrialPoints()
    {
        return new List<(string, string)>
        {
            (LocOr("Select_TrialSkillName", "技能免费"), LocOr("Select_TrialSkillDesc", "最多购买 10 个，本关免费体验")),
            (LocOr("Select_TrialGoldName", "金币不计"), LocOr("Select_TrialGoldDesc", "本关获得的金币不计入总金币")),
            (LocOr("Select_TrialBoardName", "宽平台"), LocOr("Select_TrialBoardDesc", "横纵连续 10 个即可消除")),
        };
    }

    static string LocOr(string key, string fallback)
    {
        string t = L(key);
        return IsMissingLoc(t, key) ? fallback : t;
    }

    void EnsureUnlockRows(int n)
    {
        while (unlockRows.Count < n)
            unlockRows.Add(MakeUnlockRow(unlockRows.Count));
    }

    UnlockSkillRow MakeUnlockRow(int index)
    {
        var go = new GameObject("Skill" + index, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        go.transform.SetParent(unlockListRt, false);
        var img = go.GetComponent<Image>();
        img.sprite = whiteSprite;
        img.color = new Color(0f, 0f, 0f, 0.28f);
        img.raycastTarget = false;
        var le = go.GetComponent<LayoutElement>();
        le.minHeight = 48f;
        le.preferredHeight = 52f;
        le.flexibleWidth = 1f;

        var bar = Img(go.transform, "Bar", whiteSprite, Hot, false);
        var bRt = bar.rectTransform;
        bRt.anchorMin = new Vector2(0f, 0f);
        bRt.anchorMax = new Vector2(0f, 1f);
        bRt.pivot = new Vector2(0f, 0.5f);
        bRt.anchoredPosition = Vector2.zero;
        bRt.sizeDelta = new Vector2(2f, 0f);

        var name = Tmp(go.transform, "N", "", 14f, new Color(1f, 0.965f, 0.784f), false, TextAlignmentOptions.TopLeft);
        name.fontStyle = FontStyles.Bold;
        name.enableWordWrapping = false;
        name.overflowMode = TextOverflowModes.Ellipsis;
        var nRt = name.rectTransform;
        nRt.anchorMin = new Vector2(0f, 1f);
        nRt.anchorMax = new Vector2(1f, 1f);
        nRt.pivot = new Vector2(0f, 1f);
        nRt.anchoredPosition = new Vector2(10f, -6f);
        nRt.sizeDelta = new Vector2(-16f, 18f);

        var desc = Tmp(go.transform, "D", "", 11.5f, Muted, false, TextAlignmentOptions.TopLeft);
        desc.enableWordWrapping = true;
        desc.overflowMode = TextOverflowModes.Ellipsis;
        desc.lineSpacing = -4f;
        var dRt = desc.rectTransform;
        dRt.anchorMin = Vector2.zero;
        dRt.anchorMax = Vector2.one;
        dRt.offsetMin = new Vector2(10f, 4f);
        dRt.offsetMax = new Vector2(-8f, -22f);

        return new UnlockSkillRow { go = go, bar = bar, name = name, desc = desc };
    }

    static string ChapterTitle(int i)
    {
        i = Mathf.Clamp(i, 0, ChapterCount - 1);
        string key = "Select_Chapter_" + i;
        string t = L(key);
        if (!IsMissingLoc(t, key)) return t;
        // 旧 key 兜底（一直能取到）
        t = L("Info_LevelRemark_" + i);
        if (!IsMissingLoc(t, "Info_LevelRemark_" + i)) return t;
        return LocalizationManager.IsChineseLanguage()
            ? ChapterTitleZh[i]
            : ChapterTitleEn[i];
    }

    static string ChapterShort(int i)
    {
        i = Mathf.Clamp(i, 0, ChapterCount - 1);
        string key = "Select_ChapterShort_" + i;
        string t = L(key);
        if (!IsMissingLoc(t, key)) return t;

        // 从完整标题「第一章:冷启动」截取短名
        string title = ChapterTitle(i);
        int colon = title.IndexOf(':');
        if (colon < 0) colon = title.IndexOf('：');
        if (colon >= 0 && colon + 1 < title.Length)
        {
            string shortName = title.Substring(colon + 1).Trim();
            if (!string.IsNullOrEmpty(shortName)) return shortName;
        }

        return LocalizationManager.IsChineseLanguage()
            ? ChapterShortZh[i]
            : ChapterShortEn[i];
    }

    static string ChapterDis(int i)
    {
        i = Mathf.Clamp(i, 0, ChapterCount - 1);
        string key = "Select_ChapterDis_" + i;
        string t = L(key);
        if (!IsMissingLoc(t, key)) return t;
        t = L("Info_LevelDis_" + i);
        if (!IsMissingLoc(t, "Info_LevelDis_" + i)) return t;
        return ChapterDisZh[i];
    }

    static string ChapterTip(int i)
    {
        i = Mathf.Clamp(i, 0, ChapterCount - 1);
        string key = "Select_ChapterTip_" + i;
        string t = L(key);
        if (!IsMissingLoc(t, key)) return t;
        return LocalizationManager.IsChineseLanguage()
            ? ChapterTipZh[i]
            : ChapterTipEn[i];
    }

    static string LevelRuleTip(int chapterIndex, int levelId)
    {
        if (chapterIndex == ChapterUtil.UiChapter3Index)
            return Chapter3RuleTip(levelId);
        if (chapterIndex == ChapterUtil.UiChapter4Index)
            return Chapter4RuleTip(levelId);
        return ChapterTip(chapterIndex);
    }

    static string Chapter3RuleTip(int levelId)
    {
        string duration = FormatRuleDuration(HousePanelClearPressure.GetFadeSecondsForLevel(levelId));
        int goal = LevelGoalUtil.GetTargetScoreForLevel(levelId);
        if (goal > 0)
        {
            string t = L("Select_Chapter3LevelTip", duration, goal);
            if (!IsMissingLoc(t, "Select_Chapter3LevelTip"))
                return t;
            return string.Format("{0}内必须完成一次新的消除，否则失败；累计消除分数达到 {1} 即可过关。", duration, goal);
        }
        string fallback = L("Select_Chapter3LevelTipNoScore", duration);
        if (!IsMissingLoc(fallback, "Select_Chapter3LevelTipNoScore"))
            return fallback;
        return string.Format("{0}内必须完成一次新的消除，否则失败；累计消除分数达到过关分即可通关。", duration);
    }

    static string Chapter4RuleTip(int levelId)
    {
        string duration = FormatRuleDuration(Chapter3TimedClearMode.PeekTimeLimitForLevel(levelId));
        int goal = LevelGoalUtil.GetTargetScoreForLevel(levelId);
        if (goal > 0)
        {
            string t = L("Select_Chapter4LevelTip", duration, goal);
            if (!IsMissingLoc(t, "Select_Chapter4LevelTip"))
                return t;
            return string.Format("在{0}内达到 {1} 分即可过关。", duration, goal);
        }
        string fallback = L("Select_Chapter4LevelTipNoScore", duration);
        if (!IsMissingLoc(fallback, "Select_Chapter4LevelTipNoScore"))
            return fallback;
        return string.Format("在{0}内达到过关分数即可通关。", duration);
    }

    static string FormatRuleDuration(float seconds)
    {
        int t = Mathf.Max(1, Mathf.RoundToInt(seconds));
        int m = t / 60;
        int s = t % 60;
        if (m <= 0)
        {
            string k = L("Select_DurationSeconds", t);
            if (!IsMissingLoc(k, "Select_DurationSeconds"))
                return k;
            return t + " 秒";
        }
        if (s == 0)
        {
            string k = L("Select_DurationMinutes", m);
            if (!IsMissingLoc(k, "Select_DurationMinutes"))
                return k;
            return m + " 分钟";
        }
        string mixed = L("Select_DurationMinutesSeconds", m, s);
        if (!IsMissingLoc(mixed, "Select_DurationMinutesSeconds"))
            return mixed;
        return m + " 分 " + s + " 秒";
    }

    static string SkillCarryLine(int levelId)
    {
        int n = SkillLoadout.GetMaxPicksForLevel(levelId);
        string t = L("Select_SkillCarry", n);
        if (IsMissingLoc(t, "Select_SkillCarry"))
            t = string.Format("本关卡可携带技能：{0} 个", n);
        return t;
    }

    static string ChapterNoLabel(int i)
    {
        i = Mathf.Clamp(i, 0, ChapterCount - 1);
        return LocalizationManager.IsChineseLanguage()
            ? $"第{i + 1}章"
            : $"CHAPTER 0{i + 1}";
    }

    static bool IsMissingLoc(string value, string key) =>
        string.IsNullOrEmpty(value) || value == key;

    static readonly string[] ChapterTitleZh =
        { "第一章:冷启动", "第二章:分叉段", "第三章:加速段", "第四章:能量流", "第五章:资源枯萎" };
    static readonly string[] ChapterTitleEn =
        { "Chapter 1: Cold Start", "Chapter 2: Branching", "Chapter 3: Acceleration", "Chapter 4: Energy Flow", "Chapter 5: Withering Resources" };
    static readonly string[] ChapterShortZh =
        { "冷启动", "分叉段", "加速段", "能量流", "资源枯萎" };
    static readonly string[] ChapterShortEn =
        { "Cold Start", "Branching", "Acceleration", "Energy Flow", "Withering Resources" };
    static readonly string[] ChapterDisZh =
        { "冷启动阶段，熟悉基础操作。", "选择路线，沿节点连线推进。", "能量流动，开始连锁消除。", "节奏加快，考验反应。", "以消除目标方块为过关目标。" };
    static readonly string[] ChapterTipZh =
        { "熟悉移动、旋转与凑满消除。", "只能走向相连的下一站", "倒计时内必须新消除，累计分数过关", "只能走向相连的下一站", "以消除目标方块为过关目标" };
    static readonly string[] ChapterTipEn =
        { "Learn move, rotate, and fill-to-clear.", "Only connected nodes can be entered.", "Clear a new line before the countdown ends, then reach the target score.", "Only connected nodes can be entered.", "Clear the target blocks to complete the level." };

    static void CacheFonts()
    {
        // 允许在字体修复后重新抓取可用中文字体
        if (!LocalizationManager.IsUsableTmpFont(uiFont))
            uiFont = null;
        if (uiFont != null) return;
        uiFont = LocalizationManager.GetChineseUiFont();
        if (!LocalizationManager.IsUsableTmpFont(uiFont))
            uiFont = TMP_Settings.defaultFontAsset;
    }

    bool prewarmingUi;

    /// <summary>启动白屏期间把选关页建好，避免白屏关掉后才生成 960 贴图和格子。</summary>
    public IEnumerator CoPrewarmUi()
    {
        if (built && overlay != null)
        {
            overlay.SetActive(false);
            yield break;
        }
        if (prewarmingUi)
        {
            while (prewarmingUi && !built)
                yield return null;
            yield break;
        }

        prewarmingUi = true;
        for (int i = 0; i < 180; i++)
        {
            var level = UIManager.Instance != null ? UIManager.Instance.GetPanel("level") : null;
            if (level != null)
            {
                EnsureBuilt(level.transform as RectTransform);
                if (overlay != null) overlay.SetActive(false);
                break;
            }
            yield return null;
        }
        prewarmingUi = false;
    }

    void EnsureBuilt(RectTransform levelRt)
    {
        if (levelRt == null) return;
        CacheFonts();

        // 旧版顶部有 eyebrow/说明时重建一次，避免预创建缓存卡住
        if (built && overlay != null &&
            (overlay.transform.Find("UI/Header/Eyebrow") != null
             || overlay.transform.Find("UI/Header/Sub") != null))
        {
            Object.Destroy(overlay);
            overlay = null;
            built = false;
            laidOut = false;
            oldHidden = false;
            chapterCells.Clear();
            levelCells.Clear();
            focusButtons.Clear();
        }

        if (!built || overlay == null)
        {
            Build(levelRt);
            CreateChapterCells();
            CreateLevelCells();
            ApplyFonts();
            ApplyStaticLocalizedTexts();
            built = true;
        }
        else if (overlay.transform.parent != levelRt)
            overlay.transform.SetParent(levelRt, false);
    }

    public void OnLevelPanelShown()
    {
        var level = UIManager.Instance != null ? UIManager.Instance.GetPanel("level") : null;
        if (level == null) return;

        EnsureBuilt(level.transform as RectTransform);
        if (!oldHidden)
        {
            HideOld(level.transform);
            oldHidden = true;
        }

        if (overlay == null) return;
        // 关卡页不要背景方块，并清掉主菜单残留的 EventSystem 选中（否则 Enter 会点到「开始游戏」）
        HomeMenuCubeField.Instance?.SetActive(false);
        var cube = overlay.transform.Find("HtmlCubeLayer");
        if (cube != null) cube.gameObject.SetActive(false);
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.sendNavigationEvents = false;
        }
        if (ButtonTabNavigator.Instance != null)
            ButtonTabNavigator.Instance.OnPanelOpened(new List<Button>());

        SetMainMenuButtonsInteractable(false);

        overlay.SetActive(true);
        overlay.transform.SetAsLastSibling();

        chapterIndex = 0;
        levelIndex = 0;
        theme = ChapterTint[chapterIndex];

        if (!laidOut)
        {
            Canvas.ForceUpdateCanvases();
            Relayout();
            laidOut = true;
        }

        ApplyThemeColors();
        CacheFonts();
        ApplyFonts();
        ApplyStaticLocalizedTexts();
        // DDOL 预热时若字体未就绪，章节字会空白；每次打开重建一次章节条
        CreateChapterCells();
        RefreshChapterVisuals();
        RefreshLevelVisuals();
        RefreshDetail();
        RefreshDemoOverlay();
        if (IsRogueChapter)
            rogueMap?.Rebuild();
        SetupKeyboardFocus(preferLevel: true);
        // 首页用 Enter 打开本页时，同帧 GetKeyDown 仍为 true，不能立刻当「开第一关」
        ignoreConfirmUntilFrame = Time.frameCount + 1;
    }

    /// <summary>小节返回存档、失败回地图：打开当前肉鸽章节链，不重置征途。</summary>
    public static void ShowChapter2Map()
    {
        Time.timeScale = 1f;
        StatusContant.levelIndex = RoguelikeMap.EncounterLevelId;
        if (MusicManager.Instance != null)
            MusicManager.Instance.StopAll();
        MainManager.OverGame();
        if (UIManager.Instance != null)
            UIManager.Instance.ShowOnly("level");
        int ui = RoguelikeMap.Campaign == RoguelikeMap.CampaignChapter4
            ? ChapterUtil.UiChapter4Index
            : RoguelikeMap.IsPhotoCampaign
                ? ChapterUtil.UiChapter3Index
                : ChapterUtil.UiChapter2Index;
        Instance?.SelectChapter(ui);
    }

    void SyncRogueCampaign()
    {
        if (chapterIndex == ChapterUtil.UiChapter4Index)
            RoguelikeMap.SetCampaign(RoguelikeMap.CampaignChapter4);
        else if (chapterIndex == ChapterUtil.UiChapter3Index)
            RoguelikeMap.SetCampaign(RoguelikeMap.CampaignChapter3);
        else if (chapterIndex == ChapterUtil.UiChapter2Index)
            RoguelikeMap.SetCampaign(RoguelikeMap.CampaignChapter2);
    }

    public void SelectChapter(int index)
    {
        if (!built || overlay == null || !overlay.activeInHierarchy) return;
        index = Mathf.Clamp(index, 0, ChapterCount - 1);
        chapterIndex = index;
        SyncRogueCampaign();
        theme = ChapterTint[index];
        AnalyticsManager.Instance?.NotifyChapterEnter(index + 1);
        int first = 0;
        if (!DemoGate.IsChapterComingSoon(index) && !IsRogueChapter)
        {
            bool found = false;
            for (int n = 0; n < Slots; n++)
            {
                string st = GetStatus(LevelIdOf(index, n));
                if (st == "open") { first = n; found = true; break; }
            }
            if (!found)
            {
                for (int n = 0; n < Slots; n++)
                {
                    string st = GetStatus(LevelIdOf(index, n));
                    if (st == "done") { first = n; found = true; break; }
                }
            }
            if (!found) first = 0;
        }
        levelIndex = first;
        ApplyThemeColors();
        RefreshChapterVisuals();
        RefreshLevelVisuals();
        RefreshDetail();
        RefreshDemoOverlay();
    }

    void HideOld(Transform levelRoot)
    {
        for (int i = 0; i < levelRoot.childCount; i++)
        {
            var c = levelRoot.GetChild(i);
            if (c.name == "HtmlMissionSelect") continue;
            if (c.name.Contains("HomeMenu") || c.name.Contains("CubeField") || c.name.Contains("HtmlLevel") || c.name.Contains("HtmlCube"))
                continue;
            if (c.GetComponent<HtmlMissionSelectTag>() != null) continue;
            c.gameObject.SetActive(false);
        }
    }

    void Build(RectTransform levelRt)
    {
        EnsureSprites();

        overlay = new GameObject("HtmlMissionSelect", typeof(RectTransform), typeof(HtmlMissionSelectTag));
        overlay.transform.SetParent(levelRt, false);
        StretchFull(overlay.GetComponent<RectTransform>());

        // —— 背景（命名对齐 HomeMenuCubeField 插入点）——
        var solid = Img(overlay.transform, "HtmlSolidBackdrop", whiteSprite, Color.black, true);
        StretchFull(solid.rectTransform);

        var world = new GameObject("HtmlWorldLayer", typeof(RectTransform), typeof(RawImage));
        world.transform.SetParent(overlay.transform, false);
        StretchFull(world.GetComponent<RectTransform>());
        var raw = world.GetComponent<RawImage>();
        raw.texture = GetWorldTex();
        raw.raycastTarget = false;

        // 扫描线
        var scan = new GameObject("Scan", typeof(RectTransform), typeof(RawImage));
        scan.transform.SetParent(world.transform, false);
        StretchFull(scan.GetComponent<RectTransform>());
        var scanRaw = scan.GetComponent<RawImage>();
        scanRaw.texture = GetScanTex();
        scanRaw.color = new Color(1f, 1f, 1f, 0.55f);
        scanRaw.raycastTarget = false;
        var scanRt = scan.GetComponent<RectTransform>();
        scanRt.DOAnchorPosY(16f, 9f).SetLoops(-1, LoopType.Restart).SetEase(Ease.Linear);

        // 透视竞技场
        var arena = Img(overlay.transform, "Arena", whiteSprite, new Color(Boom.r, Boom.g, Boom.b, 0.08f), false);
        var aRt = arena.rectTransform;
        aRt.anchorMin = aRt.anchorMax = new Vector2(0.5f, 0.5f);
        aRt.sizeDelta = new Vector2(920f, 520f);
        aRt.anchoredPosition = new Vector2(0f, -20f);
        aRt.localEulerAngles = new Vector3(62f, 0f, 0f);
        aRt.localScale = new Vector3(1.15f, 1.15f, 1f);
        var aOl = arena.gameObject.AddComponent<Outline>();
        aOl.effectColor = new Color(Boom.r, Boom.g, Boom.b, 0.35f);
        aOl.effectDistance = new Vector2(1f, -1f);
        var arenaGrid = new GameObject("ArenaGrid", typeof(RectTransform), typeof(RawImage));
        arenaGrid.transform.SetParent(arena.transform, false);
        StretchFull(arenaGrid.GetComponent<RectTransform>());
        var ag = arenaGrid.GetComponent<RawImage>();
        ag.texture = GetArenaGridTex();
        ag.color = new Color(1f, 1f, 1f, 0.55f);
        ag.raycastTarget = false;

        // UI 根
        var ui = new GameObject("UI", typeof(RectTransform));
        ui.transform.SetParent(overlay.transform, false);
        uiRoot = ui.GetComponent<RectTransform>();
        uiRoot.anchorMin = new Vector2(0.5f, 0f);
        uiRoot.anchorMax = new Vector2(0.5f, 1f);
        uiRoot.pivot = new Vector2(0.5f, 0.5f);
        uiRoot.sizeDelta = new Vector2(1240f, -56f);
        uiRoot.anchoredPosition = Vector2.zero;

        BuildHeader();
        BuildChaptersHost();
        BuildBody();
        BuildFoot();

        Relayout();
    }

    void Relayout()
    {
        if (uiRoot == null) return;
        float h = uiRoot.rect.height;
        if (h < 10f) h = Screen.height - 56f;
        float w = uiRoot.rect.width;
        if (w < 10f) w = Mathf.Min(1240f, Screen.width - 48f);

        float topH = Mathf.Clamp(h * 0.09f, 56f, 72f);
        float chH = Mathf.Clamp(h * 0.145f, 92f, 112f);
        float footH = 32f;
        float gap = 16f;
        float bodyH = h - topH - chH - footH - gap * 3f;

        SetBand(uiRoot.Find("Header") as RectTransform, 0f, topH);
        float y = topH + gap;
        SetBand(chaptersHost, y, chH);
        y += chH + gap;
        SetBand(uiRoot.Find("Body") as RectTransform, y, bodyH);
        y += bodyH + gap;
        SetBand(uiRoot.Find("Foot") as RectTransform, y, footH);

        float detailW = Mathf.Clamp(w * 0.24f, 240f, 300f);
        float bodyGap = 18f;
        float boardW = w - detailW - bodyGap;
        if (boardRt != null)
        {
            boardRt.anchorMin = new Vector2(0f, 0f);
            boardRt.anchorMax = new Vector2(0f, 1f);
            boardRt.pivot = new Vector2(0f, 0.5f);
            boardRt.offsetMin = new Vector2(0f, 0f);
            boardRt.offsetMax = new Vector2(boardW, 0f);
        }
        if (detailRt != null)
        {
            detailRt.anchorMin = new Vector2(1f, 0f);
            detailRt.anchorMax = new Vector2(1f, 1f);
            detailRt.pivot = new Vector2(1f, 0.5f);
            detailRt.offsetMin = new Vector2(-detailW, 0f);
            detailRt.offsetMax = new Vector2(0f, 0f);
        }

        SyncRogueCampaign();
        RefreshChapterVisuals();
        RefreshLevelVisuals();
        if (IsRogueChapter)
            rogueMap?.Rebuild();
    }

    static void SetBand(RectTransform rt, float top, float height)
    {
        if (rt == null) return;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(0f, height);
        rt.anchoredPosition = new Vector2(0f, -top);
    }

    void BuildHeader()
    {
        var header = new GameObject("Header", typeof(RectTransform));
        header.transform.SetParent(uiRoot, false);

        // 顶部只留标题 + 返回，去掉 eyebrow / 长说明，避免拥挤
        eyebrowTmp = null;
        subTmp = null;

        titleTmp = Tmp(header.transform, "Title", "",
            40f, Ink, true, TextAlignmentOptions.MidlineLeft);
        var tRt = titleTmp.rectTransform;
        tRt.anchorMin = new Vector2(0f, 0f);
        tRt.anchorMax = new Vector2(0.72f, 1f);
        tRt.offsetMin = new Vector2(0f, 4f);
        tRt.offsetMax = new Vector2(0f, -4f);
        titleTmp.characterSpacing = 4f;
        titleTmp.enableVertexGradient = true;
        titleTmp.colorGradient = new VertexGradient(
            Color.white,
            Color.white,
            Boom,
            Cube);
        var titleGlow = CreateGlowMat(titleTmp, Boom, 0.4f);
        if (titleGlow != null) titleTmp.fontMaterial = titleGlow;

        var back = Btn(header.transform, "Back", chipSprite, new Color(0.05f, 0.12f, 0.18f, 0.92f));
        backBtn = back;
        StyleSelectableButton(back);
        var bRt = back.GetComponent<RectTransform>();
        bRt.anchorMin = new Vector2(1f, 0.15f);
        bRt.anchorMax = new Vector2(1f, 0.85f);
        bRt.pivot = new Vector2(1f, 0.5f);
        bRt.sizeDelta = new Vector2(120f, 0f);
        bRt.anchoredPosition = Vector2.zero;
        backFocusOl = back.gameObject.AddComponent<Outline>();
        backFocusOl.effectColor = new Color(Boom.r, Boom.g, Boom.b, 0.55f);
        backFocusOl.effectDistance = new Vector2(1.2f, -1.2f);
        backLabelTmp = Tmp(back.transform, "L", "", 18f, Ink, true, TextAlignmentOptions.Center);
        StretchFull(backLabelTmp.rectTransform);
        backLabelTmp.characterSpacing = 12f;
        back.onClick.AddListener(() =>
        {
            UiButtonClickSfx.PlayClick();
            focusZone = FocusZone.Back;
            ApplyFocusVisual();
            ClearLevelLock();
            SetMainMenuButtonsInteractable(true);
            if (EventSystem.current != null)
                EventSystem.current.sendNavigationEvents = true;
            UIManager.Instance?.ShowOnly("main");
            HtmlStyleHomeMenu.Instance?.ShowPlayModeSelect();
        });
    }

    void BuildChaptersHost()
    {
        var go = new GameObject("Chapters", typeof(RectTransform));
        go.transform.SetParent(uiRoot, false);
        chaptersHost = go.GetComponent<RectTransform>();
    }

    void BuildDemoChapterMask(RectTransform board)
    {
        var go = new GameObject("DemoChapterMask", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(board, false);
        demoMaskGo = go;
        var rt = go.GetComponent<RectTransform>();
        StretchFull(rt);
        rt.offsetMin = new Vector2(8f, 8f);
        rt.offsetMax = new Vector2(-8f, -8f);
        var img = go.GetComponent<Image>();
        img.sprite = whiteSprite;
        img.color = new Color(0.02f, 0.04f, 0.07f, 0.92f);
        img.raycastTarget = true;

        demoTitleTmp = Tmp(go.transform, "Title", "", 28f, Hot, true, TextAlignmentOptions.Center);
        var tRt = demoTitleTmp.rectTransform;
        tRt.anchorMin = new Vector2(0.08f, 0.58f);
        tRt.anchorMax = new Vector2(0.92f, 0.78f);
        tRt.offsetMin = tRt.offsetMax = Vector2.zero;
        demoTitleTmp.enableWordWrapping = true;

        demoBodyTmp = Tmp(go.transform, "Body", "", 18f, Ink, false, TextAlignmentOptions.Center);
        var bRt = demoBodyTmp.rectTransform;
        bRt.anchorMin = new Vector2(0.1f, 0.36f);
        bRt.anchorMax = new Vector2(0.9f, 0.58f);
        bRt.offsetMin = bRt.offsetMax = Vector2.zero;
        demoBodyTmp.enableWordWrapping = true;
        demoBodyTmp.richText = true;
        demoBodyTmp.raycastTarget = true;
        var link = demoBodyTmp.gameObject.AddComponent<TMPLinkOpener>();
        link.text = demoBodyTmp;

        demoSteamBtn = Btn(go.transform, "SteamBtn", Round12(), ConfirmFill);
        demoSteamBtn.transition = Selectable.Transition.None;
        var steamImg = demoSteamBtn.GetComponent<Image>();
        steamImg.type = Image.Type.Sliced;
        var sRt = demoSteamBtn.GetComponent<RectTransform>();
        sRt.anchorMin = sRt.anchorMax = new Vector2(0.5f, 0.22f);
        sRt.pivot = new Vector2(0.5f, 0.5f);
        sRt.sizeDelta = new Vector2(280f, 52f);
        var steamOl = demoSteamBtn.gameObject.AddComponent<Outline>();
        steamOl.effectColor = new Color(1f, 1f, 1f, 0f);
        steamOl.effectDistance = new Vector2(1.4f, -1.4f);
        steamOl.useGraphicAlpha = false;
        demoSteamBtn.onClick.AddListener(() =>
        {
            UiButtonClickSfx.PlayClick();
            DemoGate.OpenSteamPage();
        });

        demoSteamLabel = Tmp(demoSteamBtn.transform, "Label", "", 20f, ConfirmInk, true, TextAlignmentOptions.Center);
        StretchFull(demoSteamLabel.rectTransform);
        demoSteamLabel.raycastTarget = false;
        demoSteamLabel.fontStyle = FontStyles.Bold;
        DialogButtonVisual.BindPrimary(demoSteamBtn, demoSteamBtn.GetComponent<Image>(), demoSteamLabel, ConfirmFill, ConfirmInk);

        go.SetActive(false);
    }

    void RefreshDemoOverlay()
    {
        bool coming = DemoGate.IsChapterComingSoon(chapterIndex);
        if (demoMaskGo != null)
            demoMaskGo.SetActive(coming);

        if (gridHost != null)
            gridHost.gameObject.SetActive(!coming);

        ApplyRogueBoard();

        if (!coming) return;

        var font = LocalizationManager.GetCurrentFont() ?? uiFont;
        if (demoTitleTmp != null)
            LocalizationManager.SafeSetText(demoTitleTmp, L("Select_DemoLockedTitle"), font);
        if (demoBodyTmp != null)
            LocalizationManager.SafeSetText(demoBodyTmp, L("Info_MengCeng_1"), font);
        if (demoSteamLabel != null)
            LocalizationManager.SafeSetText(demoSteamLabel, L("Select_DemoGoSteam"), font);
    }

    void BuildBody()
    {
        var body = new GameObject("Body", typeof(RectTransform));
        body.transform.SetParent(uiRoot, false);

        boardRt = new GameObject("Board", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        boardRt.SetParent(body.transform, false);
        var boardImg = boardRt.GetComponent<Image>();
        boardImg.sprite = whiteSprite;
        boardImg.color = new Color(0.031f, 0.071f, 0.125f, 0.88f);
        boardImg.raycastTarget = true;
        var boardOl = boardRt.gameObject.AddComponent<Outline>();
        boardOl.effectColor = new Color(Boom.r, Boom.g, Boom.b, 0.4f);
        boardOl.effectDistance = new Vector2(1.2f, -1.2f);

        boardBeam = Img(boardRt, "Beam", GetBeamSprite(), Color.white, false);
        var beamRt = boardBeam.rectTransform;
        beamRt.anchorMin = new Vector2(0f, 1f);
        beamRt.anchorMax = new Vector2(1f, 1f);
        beamRt.pivot = new Vector2(0.5f, 1f);
        beamRt.sizeDelta = new Vector2(0f, 3f);
        boardBeam.DOFade(0.45f, 1.55f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);

        chapterTitleTmp = Tmp(boardRt, "ChapterTitle", "第一章:冷启动", 24f, Ink, true, TextAlignmentOptions.TopLeft);
        var ct = chapterTitleTmp.rectTransform;
        ct.anchorMin = new Vector2(0f, 1f);
        ct.anchorMax = new Vector2(0.62f, 1f);
        ct.pivot = new Vector2(0f, 1f);
        ct.anchoredPosition = new Vector2(22f, -14f);
        ct.sizeDelta = new Vector2(0f, 36f);
        chapterTitleTmp.characterSpacing = 2f;
        chapterTitleTmp.enableWordWrapping = true;
        chapterTitleTmp.overflowMode = TextOverflowModes.Ellipsis;

        chapterDisTmp = Tmp(boardRt, "ChapterDis", "", 15f, Muted, false, TextAlignmentOptions.TopLeft);
        var cd = chapterDisTmp.rectTransform;
        cd.anchorMin = new Vector2(0f, 1f);
        cd.anchorMax = new Vector2(0.62f, 1f);
        cd.pivot = new Vector2(0f, 1f);
        cd.anchoredPosition = new Vector2(22f, -50f);
        cd.sizeDelta = new Vector2(0f, 48f);
        chapterDisTmp.enableWordWrapping = true;
        chapterDisTmp.overflowMode = TextOverflowModes.Ellipsis;
        chapterDisTmp.enableAutoSizing = true;
        chapterDisTmp.fontSizeMin = 12f;
        chapterDisTmp.fontSizeMax = 15f;

        legendTmp = Tmp(boardRt, "Legend", "", 12f, Muted, true, TextAlignmentOptions.TopRight);
        var lg = legendTmp.rectTransform;
        lg.anchorMin = new Vector2(0.58f, 1f);
        lg.anchorMax = new Vector2(1f, 1f);
        lg.pivot = new Vector2(1f, 1f);
        lg.anchoredPosition = new Vector2(-14f, -14f);
        lg.sizeDelta = new Vector2(0f, 84f);
        legendTmp.richText = true;
        legendTmp.characterSpacing = 1f;
        legendTmp.enableWordWrapping = true;
        legendTmp.overflowMode = TextOverflowModes.Ellipsis;
        legendTmp.enableAutoSizing = true;
        legendTmp.fontSizeMin = 10f;
        legendTmp.fontSizeMax = 12f;

        gridHost = new GameObject("Grid", typeof(RectTransform)).GetComponent<RectTransform>();
        gridHost.SetParent(boardRt, false);
        gridHost.anchorMin = new Vector2(0f, 0f);
        gridHost.anchorMax = new Vector2(1f, 1f);
        gridHost.offsetMin = new Vector2(8f, 12f);
        gridHost.offsetMax = new Vector2(-8f, -96f);

        rogueMap = RoguelikeMapView.Ensure(gridHost, whiteSprite);
        rogueMap.OnNodeChosen = null;
        rogueMap.OnMapChanged = RefreshDetail;
        rogueMap.SetVisible(false);

        levelChain = ChapterLevelChainView.Ensure(gridHost, whiteSprite);
        levelChain.OnNodeChosen = null;
        levelChain.OnPlayClicked = OnPlay;
        levelChain.SetVisible(false);

        BuildDemoChapterMask(boardRt);

        detailRt = new GameObject("Detail", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        detailRt.SetParent(body.transform, false);
        var dImg = detailRt.GetComponent<Image>();
        dImg.sprite = whiteSprite;
        dImg.color = new Color(0.025f, 0.075f, 0.12f, 0.94f);
        var dOl = detailRt.gameObject.AddComponent<Outline>();
        dOl.effectColor = new Color(Boom.r, Boom.g, Boom.b, 0.55f);
        dOl.effectDistance = new Vector2(1.4f, -1.4f);

        var shine = Img(detailRt, "Shine", GetShineSprite(), new Color(1f, 1f, 1f, 0.14f), false);
        StretchFull(shine.rectTransform);
        shine.rectTransform.DOAnchorPosX(48f, 2.25f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);

        float dy = -20f;
        detailLabelTmp = Tmp(detailRt, "Label", "", 14f, Boom, true, TextAlignmentOptions.TopLeft);
        PlaceDetail(detailLabelTmp.rectTransform, ref dy, 22f);
        detailLabelTmp.characterSpacing = 16f;
        var detailGlow = CreateGlowMat(detailLabelTmp, Boom, 0.5f);
        if (detailGlow != null) detailLabelTmp.fontMaterial = detailGlow;

        levelNoTmp = Tmp(detailRt, "LevelNo", "第1关", 40f, Ink, true, TextAlignmentOptions.TopLeft);
        PlaceDetail(levelNoTmp.rectTransform, ref dy, 48f);
        levelNoTmp.characterSpacing = 4f;

        levelChapterTmp = Tmp(detailRt, "LevelChapter", "", 20f, Ink, true, TextAlignmentOptions.TopLeft);
        PlaceDetail(levelChapterTmp.rectTransform, ref dy, 30f);
        levelChapterTmp.characterSpacing = 1.5f;

        statusBg = Img(detailRt, "StatusBg", chipSprite, new Color(0.02f, 0.06f, 0.1f, 0.9f), false);
        var stBgRt = statusBg.rectTransform;
        stBgRt.anchorMin = stBgRt.anchorMax = new Vector2(0f, 1f);
        stBgRt.pivot = new Vector2(0f, 1f);
        stBgRt.anchoredPosition = new Vector2(18f, dy);
        stBgRt.sizeDelta = new Vector2(148f, 32f);
        var stOl = statusBg.gameObject.AddComponent<Outline>();
        stOl.effectColor = Boom;
        stOl.effectDistance = new Vector2(1.2f, -1.2f);

        levelStatusTmp = Tmp(detailRt, "Status", "可挑战", 14f, Boom, true, TextAlignmentOptions.Center);
        StretchFull(levelStatusTmp.rectTransform);
        levelStatusTmp.transform.SetParent(statusBg.transform, false);
        StretchFull(levelStatusTmp.rectTransform);
        levelStatusTmp.enableAutoSizing = true;
        levelStatusTmp.fontSizeMin = 10f;
        levelStatusTmp.fontSizeMax = 14f;
        levelStatusTmp.enableWordWrapping = false;
        levelStatusTmp.overflowMode = TextOverflowModes.Ellipsis;
        dy -= 42f;

        const float actionH = 50f;
        const float actionGap = 12f;
        const float actionSide = 20f;
        const float actionBottom = 20f;

        levelTipTmp = Tmp(detailRt, "Tip", "", 16f, Ink, true, TextAlignmentOptions.TopLeft);
        var tipRt = levelTipTmp.rectTransform;
        tipRt.anchorMin = new Vector2(0f, 0f);
        tipRt.anchorMax = new Vector2(1f, 1f);
        tipRt.pivot = new Vector2(0.5f, 1f);
        tipRt.offsetMin = new Vector2(18f, actionBottom + actionH * 2f + actionGap + 16f);
        tipRt.offsetMax = new Vector2(-18f, dy);
        levelTipTmp.enableWordWrapping = true;
        levelTipTmp.enableAutoSizing = true;
        levelTipTmp.fontSizeMin = 12f;
        levelTipTmp.fontSizeMax = 16f;
        levelTipTmp.overflowMode = TextOverflowModes.Ellipsis;
        levelTipTmp.margin = new Vector4(0f, 0f, 6f, 0f);
        levelTipTmp.lineSpacing = -6f;
        levelTipTmp.richText = true;
        levelTipTmp.raycastTarget = true;
        var tipLink = levelTipTmp.gameObject.AddComponent<TMPLinkOpener>();
        tipLink.text = levelTipTmp;

        unlockBoxRt = new GameObject("UnlockBox", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        unlockBoxRt.SetParent(detailRt, false);
        unlockBoxBg = unlockBoxRt.GetComponent<Image>();
        unlockBoxBg.sprite = UnlockGradSprite();
        unlockBoxBg.color = Color.white;
        unlockBoxBg.raycastTarget = true;
        unlockBoxOl = unlockBoxRt.gameObject.AddComponent<Outline>();
        unlockBoxOl.effectColor = new Color(Hot.r, Hot.g, Hot.b, 0.42f);
        unlockBoxOl.effectDistance = new Vector2(1f, -1f);

        var head = new GameObject("Head", typeof(RectTransform)).GetComponent<RectTransform>();
        head.SetParent(unlockBoxRt, false);
        head.anchorMin = new Vector2(0f, 1f);
        head.anchorMax = new Vector2(1f, 1f);
        head.pivot = new Vector2(0.5f, 1f);
        head.anchoredPosition = new Vector2(0f, -11f);
        head.sizeDelta = new Vector2(-22f, 22f);
        var headLay = head.gameObject.AddComponent<HorizontalLayoutGroup>();
        headLay.spacing = 6f;
        headLay.childAlignment = TextAnchor.MiddleLeft;
        headLay.childControlWidth = false;
        headLay.childControlHeight = false;
        headLay.childForceExpandWidth = false;
        headLay.childForceExpandHeight = false;

        var headIcoHold = new GameObject("HeadIcoHold", typeof(RectTransform), typeof(LayoutElement)).GetComponent<RectTransform>();
        headIcoHold.SetParent(head, false);
        headIcoHold.sizeDelta = new Vector2(18f, 18f);
        var headIcoLe = headIcoHold.GetComponent<LayoutElement>();
        headIcoLe.preferredWidth = 18f;
        headIcoLe.preferredHeight = 18f;
        headIcoLe.minWidth = 18f;
        headIcoLe.minHeight = 18f;

        unlockHeadGlow = Img(headIcoHold, "Glow", MarkHaloSprite(), new Color(Hot.r, Hot.g, Hot.b, 0.8f), false);
        var headGlowRt = unlockHeadGlow.rectTransform;
        headGlowRt.anchorMin = headGlowRt.anchorMax = new Vector2(0.5f, 0.5f);
        headGlowRt.pivot = new Vector2(0.5f, 0.5f);
        headGlowRt.sizeDelta = new Vector2(36f, 36f);
        headGlowRt.anchoredPosition = Vector2.zero;

        unlockHeadIco = Img(headIcoHold, "Lock", UnlockLockSprite(), Color.white, false);
        unlockHeadIco.preserveAspect = true;
        StretchFull(unlockHeadIco.rectTransform);

        unlockTitleTmp = Tmp(head, "Title", "", 11f, Hot, false, TextAlignmentOptions.MidlineLeft);
        unlockTitleTmp.fontStyle = FontStyles.Bold;
        unlockTitleTmp.characterSpacing = 16f;
        unlockTitleTmp.enableWordWrapping = false;
        unlockTitleTmp.overflowMode = TextOverflowModes.Ellipsis;
        var titleLe = unlockTitleTmp.gameObject.AddComponent<LayoutElement>();
        titleLe.flexibleWidth = 1f;
        titleLe.preferredHeight = 18f;
        unlockTitleTmp.rectTransform.sizeDelta = new Vector2(200f, 18f);

        var view = new GameObject("ListView", typeof(RectTransform), typeof(RectMask2D), typeof(ScrollRect)).GetComponent<RectTransform>();
        view.SetParent(unlockBoxRt, false);
        view.anchorMin = Vector2.zero;
        view.anchorMax = Vector2.one;
        view.offsetMin = new Vector2(11f, 11f);
        view.offsetMax = new Vector2(-11f, -38f);
        unlockListRt = new GameObject("List", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter)).GetComponent<RectTransform>();
        unlockListRt.SetParent(view, false);
        unlockListRt.anchorMin = new Vector2(0f, 1f);
        unlockListRt.anchorMax = new Vector2(1f, 1f);
        unlockListRt.pivot = new Vector2(0.5f, 1f);
        unlockListRt.anchoredPosition = Vector2.zero;
        unlockListRt.sizeDelta = new Vector2(0f, 0f);
        var listLay = unlockListRt.GetComponent<VerticalLayoutGroup>();
        listLay.spacing = 7f;
        listLay.childAlignment = TextAnchor.UpperLeft;
        listLay.childControlWidth = true;
        listLay.childControlHeight = true;
        listLay.childForceExpandWidth = true;
        listLay.childForceExpandHeight = false;
        var listFit = unlockListRt.GetComponent<ContentSizeFitter>();
        listFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        listFit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        var listScroll = view.GetComponent<ScrollRect>();
        listScroll.horizontal = false;
        listScroll.vertical = true;
        listScroll.movementType = ScrollRect.MovementType.Clamped;
        listScroll.scrollSensitivity = 28f;
        listScroll.viewport = view;
        listScroll.content = unlockListRt;
        unlockBoxRt.gameObject.SetActive(false);

        playBtn = Btn(detailRt, "Play", Round12(), ConfirmFill);
        playBtn.transition = Selectable.Transition.None;
        playFocusOl = playBtn.gameObject.GetComponent<Outline>();
        if (playFocusOl == null) playFocusOl = playBtn.gameObject.AddComponent<Outline>();
        playFocusOl.effectColor = new Color(1f, 1f, 1f, 0f);
        playFocusOl.effectDistance = new Vector2(1.4f, -1.4f);
        playFocusOl.useGraphicAlpha = false;
        var pRt = playBtn.GetComponent<RectTransform>();
        pRt.anchorMin = new Vector2(0f, 0f);
        pRt.anchorMax = new Vector2(1f, 0f);
        pRt.pivot = new Vector2(0.5f, 0f);
        pRt.offsetMin = new Vector2(actionSide, actionBottom);
        pRt.offsetMax = new Vector2(-actionSide, actionBottom + actionH);
        playImg = playBtn.GetComponent<Image>();
        playImg.type = Image.Type.Sliced;
        playLabelTmp = Tmp(playBtn.transform, "L", "开始挑战", 18f, ConfirmInk, true, TextAlignmentOptions.Center);
        StretchFull(playLabelTmp.rectTransform);
        playLabelTmp.characterSpacing = 1f;
        playLabelTmp.fontStyle = FontStyles.Bold;
        WatchActionFocus(playBtn, FocusZone.Play);
        playBtn.onClick.AddListener(() =>
        {
            UiButtonClickSfx.PlayClick();
            focusZone = FocusZone.Play;
            ApplyFocusVisual();
            OnPlay();
        });

        restartBtn = Btn(detailRt, "Restart", Round12(), GhostFill);
        restartBtn.transition = Selectable.Transition.None;
        restartFocusOl = restartBtn.gameObject.GetComponent<Outline>();
        if (restartFocusOl == null) restartFocusOl = restartBtn.gameObject.AddComponent<Outline>();
        restartFocusOl.effectColor = GhostLine;
        restartFocusOl.effectDistance = new Vector2(1.4f, -1.4f);
        restartFocusOl.useGraphicAlpha = false;
        var rRt = restartBtn.GetComponent<RectTransform>();
        rRt.anchorMin = new Vector2(0f, 0f);
        rRt.anchorMax = new Vector2(1f, 0f);
        rRt.pivot = new Vector2(0.5f, 0f);
        rRt.offsetMin = new Vector2(actionSide, actionBottom + actionH + actionGap);
        rRt.offsetMax = new Vector2(-actionSide, actionBottom + actionH * 2f + actionGap);
        restartImg = restartBtn.GetComponent<Image>();
        restartImg.type = Image.Type.Sliced;
        restartLabelTmp = Tmp(restartBtn.transform, "L", "从头开始", 18f, Ink, true, TextAlignmentOptions.Center);
        StretchFull(restartLabelTmp.rectTransform);
        restartLabelTmp.characterSpacing = 1f;
        restartLabelTmp.fontStyle = FontStyles.Bold;
        WatchActionFocus(restartBtn, FocusZone.Restart);
        restartBtn.onClick.AddListener(() =>
        {
            UiButtonClickSfx.PlayClick();
            focusZone = FocusZone.Restart;
            ApplyFocusVisual();
            OnRestartFromFirst();
        });
        SetRestartVisible(false);
    }

    static void PlaceDetail(RectTransform rt, ref float dy, float height)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, dy);
        rt.sizeDelta = new Vector2(-36f, height);
        dy -= height + 8f;
    }

    void BuildFoot()
    {
        var foot = new GameObject("Foot", typeof(RectTransform));
        foot.transform.SetParent(uiRoot, false);
        footHintTmp = Tmp(foot.transform, "Hint", "",
            13f, new Color(1f, 1f, 1f, 0.32f), true, TextAlignmentOptions.MidlineLeft);
        StretchFull(footHintTmp.rectTransform);
        footHintTmp.characterSpacing = 6f;
        footEscTmp = Tmp(foot.transform, "Esc", "",
            13f, new Color(1f, 1f, 1f, 0.32f), true, TextAlignmentOptions.MidlineRight);
        StretchFull(footEscTmp.rectTransform);
        footEscTmp.characterSpacing = 6f;
    }

    void ApplyFonts()
    {
        if (overlay == null) return;
        CacheFonts();
        TMP_FontAsset font = LocalizationManager.GetCurrentFont() ?? uiFont;
        if (!LocalizationManager.IsUsableTmpFont(font)) return;

        foreach (var tmp in overlay.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (tmp == null) continue;
            LocalizationManager.ApplyFont(tmp, font);
        }
        if (titleTmp != null)
        {
            var glow = CreateGlowMat(titleTmp, Boom, 0.4f);
            if (glow != null) titleTmp.fontMaterial = glow;
        }
        if (eyebrowTmp != null)
        {
            var glow = CreateGlowMat(eyebrowTmp, theme, 0.55f);
            if (glow != null) eyebrowTmp.fontMaterial = glow;
        }
        if (detailLabelTmp != null)
        {
            var glow = CreateGlowMat(detailLabelTmp, Boom, 0.5f);
            if (glow != null) detailLabelTmp.fontMaterial = glow;
        }
    }

    void ApplyStaticLocalizedTexts()
    {
        if (titleTmp != null) titleTmp.text = L("Select_Info_Level_Title");
        if (backLabelTmp != null) backLabelTmp.text = L("Button_Back");
        if (legendTmp != null)
            legendTmp.text = LegendHtml();
        if (detailLabelTmp != null) detailLabelTmp.text = L("Select_LevelInfo");
        if (footHintTmp != null) footHintTmp.text = L("Select_FootHint");
        if (footEscTmp != null) footEscTmp.text = L("Select_FootEsc");
    }

    void ApplyThemeColors()
    {
        if (eyebrowTmp != null) eyebrowTmp.color = theme;
        if (boardRt != null)
        {
            var ol = boardRt.GetComponent<Outline>();
            if (ol != null) ol.effectColor = new Color(theme.r, theme.g, theme.b, 0.42f);
        }
        if (detailRt != null)
        {
            var ol = detailRt.GetComponent<Outline>();
            if (ol != null) ol.effectColor = new Color(theme.r, theme.g, theme.b, 0.55f);
            detailRt.GetComponent<Image>().color = Color.Lerp(
                new Color(0.025f, 0.075f, 0.12f, 0.94f),
                new Color(theme.r, theme.g, theme.b, 0.22f), 0.4f);
        }
    }

    void CreateChapterCells()
    {
        foreach (var c in chapterCells)
            if (c?.go != null) Destroy(c.go);
        chapterCells.Clear();
        if (chaptersHost == null) return;

        for (int i = 0; i < ChapterCount; i++)
        {
            int ci = i;
            Color tint = ChapterTint[i];
            var go = new GameObject("Chapter" + i, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(chaptersHost, false);
            var cell = new ChapterCell
            {
                go = go,
                rt = go.GetComponent<RectTransform>(),
                bg = go.GetComponent<Image>(),
            };
            cell.rt.anchorMin = cell.rt.anchorMax = new Vector2(0f, 0.5f);
            cell.rt.pivot = new Vector2(0f, 0.5f);

            cell.bg.sprite = chipSprite;
            cell.bg.type = Image.Type.Simple;
            cell.outline = go.AddComponent<Outline>();
            cell.outline.effectDistance = new Vector2(1.4f, -1.4f);

            cell.glow = Img(go.transform, "Glow", softGlow, new Color(tint.r, tint.g, tint.b, 0.28f), false);
            var gRt = cell.glow.rectTransform;
            gRt.anchorMin = gRt.anchorMax = new Vector2(0.5f, 0.5f);
            cell.glow.gameObject.SetActive(false);

            // 章节号 + 短名：左移避开斜切边；俄语等允许两行 + 自动缩字
            cell.no = Tmp(go.transform, "No", ChapterNoLabel(i), 12f, tint, true, TextAlignmentOptions.TopLeft);
            var noRt = cell.no.rectTransform;
            noRt.anchorMin = new Vector2(0f, 1f);
            noRt.anchorMax = new Vector2(1f, 1f);
            noRt.pivot = new Vector2(0f, 1f);
            noRt.anchoredPosition = new Vector2(24f, -8f); // 相对斜切左边再右移约 10px
            noRt.sizeDelta = new Vector2(-44f, 18f);
            cell.no.characterSpacing = 1f;
            cell.no.fontStyle = FontStyles.Normal;
            cell.no.enableWordWrapping = false;
            cell.no.overflowMode = TextOverflowModes.Ellipsis;
            cell.no.enableAutoSizing = true;
            cell.no.fontSizeMin = 9f;
            cell.no.fontSizeMax = 12f;
            cell.no.raycastTarget = false;
            cell.no.margin = new Vector4(2f, 0f, 12f, 0f);

            cell.name = Tmp(go.transform, "Name", ChapterShort(i), 18f, Ink, true, TextAlignmentOptions.TopLeft);
            var nRt = cell.name.rectTransform;
            nRt.anchorMin = new Vector2(0f, 1f);
            nRt.anchorMax = new Vector2(1f, 1f);
            nRt.pivot = new Vector2(0f, 1f);
            nRt.anchoredPosition = new Vector2(24f, -28f);
            nRt.sizeDelta = new Vector2(-44f, 42f);
            cell.name.characterSpacing = 0f;
            cell.name.fontStyle = FontStyles.Bold;
            cell.name.enableWordWrapping = true;
            cell.name.overflowMode = TextOverflowModes.Ellipsis;
            cell.name.enableAutoSizing = true;
            cell.name.fontSizeMin = 11f;
            cell.name.fontSizeMax = 18f;
            cell.name.raycastTarget = false;
            cell.name.margin = new Vector4(2f, 0f, 14f, 0f);
            cell.name.lineSpacing = -8f;

            // 文字置顶，避免被 glow / 进度条盖住
            cell.no.transform.SetAsLastSibling();
            cell.name.transform.SetAsLastSibling();

            // 进度条：斜切卡片右侧更窄，右侧多缩进避免穿出边框
            var barBg = Img(go.transform, "BarBg", whiteSprite, new Color(1f, 1f, 1f, 0.08f), false);
            var bb = barBg.rectTransform;
            bb.anchorMin = new Vector2(0f, 0f);
            bb.anchorMax = new Vector2(1f, 0f);
            bb.pivot = new Vector2(0.5f, 0f);
            bb.anchoredPosition = Vector2.zero;
            bb.sizeDelta = Vector2.zero;
            bb.offsetMin = new Vector2(18f, 12f);
            bb.offsetMax = new Vector2(-38f, 15f);
            cell.fillImg = Img(barBg.transform, "Fill", whiteSprite, Color.Lerp(tint, Cube, 0.35f), false);
            cell.fillRt = cell.fillImg.rectTransform;
            cell.fillRt.anchorMin = Vector2.zero;
            cell.fillRt.offsetMin = cell.fillRt.offsetMax = Vector2.zero;

            var btn = go.GetComponent<Button>();
            cell.btn = btn;
            StyleSelectableButton(btn);
            btn.onClick.AddListener(() =>
            {
                focusZone = FocusZone.Chapter;
                SelectChapter(ci);
                focusIndex = IndexOfFocusButton(btn);
                ApplyFocusVisual();
            });

            chapterCells.Add(cell);
        }
        RefreshChapterVisuals();
    }

    void RefreshChapterVisuals()
    {
        if (chaptersHost == null || chapterCells.Count == 0) return;
        float w = chaptersHost.rect.width;
        if (w < 10f) w = 1200f;
        float gap = 8f;
        // 俄语短名较长：尽量吃满章节条宽度，不再死卡 168
        float itemW = (w - gap * 4f) / 5f;
        float itemH = chaptersHost.rect.height;
        if (itemH < 10f) itemH = 86f;
        int cleared = SaveManager.GetMaxUnlockedLevel();

        for (int i = 0; i < chapterCells.Count; i++)
        {
            var cell = chapterCells[i];
            if (cell?.go == null) continue;
            bool active = i == chapterIndex;
            Color tint = ChapterTint[i];
            int done = 0;
            float progress;
            if (i == ChapterUtil.UiChapter2Index)
            {
                progress = RoguelikeMap.Progress01Of(RoguelikeMap.CampaignChapter2);
            }
            else if (i == ChapterUtil.UiChapter3Index)
            {
                progress = RoguelikeMap.Progress01Of(RoguelikeMap.CampaignChapter3);
            }
            else if (i == ChapterUtil.UiChapter4Index)
            {
                progress = RoguelikeMap.Progress01Of(RoguelikeMap.CampaignChapter4);
            }
            else
            {
                for (int n = 0; n < Slots; n++)
                    if (LevelIdOf(i, n) <= cleared) done++;
                progress = done / (float)Slots;
            }

            cell.rt.sizeDelta = new Vector2(itemW, itemH - 6f);
            cell.rt.anchoredPosition = new Vector2(i * (itemW + gap), active ? 4f : 0f);
            cell.bg.color = active
                ? new Color(tint.r * 0.55f + 0.05f, tint.g * 0.55f + 0.05f, tint.b * 0.55f + 0.05f, 0.95f)
                : new Color(0.12f, 0.14f, 0.18f, 0.92f);
            if (cell.outline != null)
                cell.outline.effectColor = active ? Hot : new Color(tint.r, tint.g, tint.b, 0.45f);
            if (cell.glow != null)
            {
                cell.glow.gameObject.SetActive(active);
                if (active)
                {
                    cell.glow.color = new Color(tint.r, tint.g, tint.b, 0.28f);
                    cell.glow.rectTransform.sizeDelta = new Vector2(itemW * 1.4f, itemH * 1.3f);
                }
            }
            if (cell.no != null)
            {
                cell.no.gameObject.SetActive(true);
                cell.no.color = active ? Hot : tint;
                cell.no.enableAutoSizing = true;
                cell.no.overflowMode = TextOverflowModes.Ellipsis;
                LocalizationManager.SafeSetText(cell.no, ChapterNoLabel(i), LocalizationManager.GetCurrentFont() ?? uiFont);
            }
            if (cell.name != null)
            {
                cell.name.gameObject.SetActive(true);
                cell.name.color = active ? Color.white : Ink;
                cell.name.enableWordWrapping = true;
                cell.name.enableAutoSizing = true;
                cell.name.fontSizeMin = 11f;
                cell.name.fontSizeMax = 18f;
                cell.name.overflowMode = TextOverflowModes.Ellipsis;
                LocalizationManager.SafeSetText(cell.name, ChapterShort(i), LocalizationManager.GetCurrentFont() ?? uiFont);
            }
            if (cell.fillRt != null)
                cell.fillRt.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
            if (cell.fillImg != null)
                cell.fillImg.color = Color.Lerp(tint, Cube, 0.35f);

            bool comingSoon = DemoGate.IsChapterComingSoon(i);
            if (comingSoon)
            {
                cell.bg.color = new Color(0.07f, 0.08f, 0.1f, 0.95f);
                if (cell.outline != null)
                    cell.outline.effectColor = new Color(0.35f, 0.38f, 0.42f, 0.55f);
                if (cell.glow != null)
                    cell.glow.gameObject.SetActive(false);
                if (cell.no != null)
                    cell.no.color = Locked;
                if (cell.name != null)
                    cell.name.color = Locked;
                if (cell.fillRt != null)
                    cell.fillRt.anchorMax = new Vector2(0f, 1f);
            }

            // 保证文字在最上层
            if (cell.no != null) cell.no.transform.SetAsLastSibling();
            if (cell.name != null) cell.name.transform.SetAsLastSibling();
        }
    }

    void CreateLevelCells()
    {
        foreach (var c in levelCells)
        {
            if (c?.go == null) continue;
            c.go.transform.DOKill();
            Destroy(c.go);
        }
        levelCells.Clear();
        if (gridHost == null) return;

        for (int i = 0; i < Slots; i++)
        {
            int li = i;
            var go = new GameObject("Lv" + i, typeof(RectTransform), typeof(Image), typeof(Button), typeof(CanvasGroup));
            go.transform.SetParent(gridHost, false);
            var cell = new LevelCell
            {
                go = go,
                rt = go.GetComponent<RectTransform>(),
                slot = i,
                cg = go.GetComponent<CanvasGroup>(),
            };
            cell.rt.anchorMin = cell.rt.anchorMax = new Vector2(0f, 1f);
            cell.rt.pivot = new Vector2(0.5f, 0.5f);

            var hit = go.GetComponent<Image>();
            hit.sprite = whiteSprite;
            hit.color = new Color(1f, 1f, 1f, 0.001f);
            hit.raycastTarget = true;

            cell.glow = Img(go.transform, "Glow", softGlow, new Color(Boom.r, Boom.g, Boom.b, 0.32f), false);
            var gRt = cell.glow.rectTransform;
            gRt.anchorMin = gRt.anchorMax = new Vector2(0.5f, 0.5f);

            cell.pad = Img(go.transform, "Pad", padLocked, Color.white, false);
            StretchFull(cell.pad.rectTransform);

            cell.ring = Img(go.transform, "Ring", padLocked, new Color(Hot.r, Hot.g, Hot.b, 0.001f), false);
            var rRt = cell.ring.rectTransform;
            rRt.anchorMin = Vector2.zero;
            rRt.anchorMax = Vector2.one;
            rRt.offsetMin = new Vector2(-5f, -5f);
            rRt.offsetMax = new Vector2(5f, 5f);
            cell.ringOl = cell.ring.gameObject.AddComponent<Outline>();
            cell.ringOl.effectColor = Hot;
            cell.ringOl.effectDistance = new Vector2(2.8f, -2.8f);
            cell.ring.gameObject.SetActive(false);

            cell.num = Tmp(go.transform, "Num", (i + 1).ToString(), 36f, Ink, true, TextAlignmentOptions.Center);
            var nRt = cell.num.rectTransform;
            nRt.anchorMin = new Vector2(0.1f, 0.28f);
            nRt.anchorMax = new Vector2(0.9f, 0.88f);
            nRt.offsetMin = nRt.offsetMax = Vector2.zero;

            cell.badge = Tmp(go.transform, "Badge", "未解锁", 12f, Locked, false, TextAlignmentOptions.BottomLeft);
            var bRt = cell.badge.rectTransform;
            bRt.anchorMin = new Vector2(0.08f, 0.04f);
            bRt.anchorMax = new Vector2(0.94f, 0.30f);
            bRt.offsetMin = bRt.offsetMax = Vector2.zero;
            cell.badge.enableWordWrapping = true;
            cell.badge.enableAutoSizing = true;
            cell.badge.fontSizeMin = 10f;
            cell.badge.fontSizeMax = 16f;
            cell.badge.overflowMode = TextOverflowModes.Ellipsis;

            var holdGo = new GameObject("UnlockMark", typeof(RectTransform));
            holdGo.transform.SetParent(go.transform, false);
            cell.unlockHold = holdGo.GetComponent<RectTransform>();
            cell.unlockHold.anchorMin = cell.unlockHold.anchorMax = new Vector2(1f, 1f);
            cell.unlockHold.pivot = new Vector2(0.72f, 0.72f);
            cell.unlockHold.sizeDelta = new Vector2(38f, 38f);
            cell.unlockHold.anchoredPosition = new Vector2(-4f, -6f);

            cell.unlockGlow = Img(cell.unlockHold, "Glow", MarkHaloSprite(), new Color(Hot.r, Hot.g, Hot.b, 0.8f), false);
            var glowRt = cell.unlockGlow.rectTransform;
            glowRt.anchorMin = glowRt.anchorMax = new Vector2(0.5f, 0.5f);
            glowRt.pivot = new Vector2(0.5f, 0.5f);
            glowRt.sizeDelta = new Vector2(64f, 64f);
            glowRt.anchoredPosition = Vector2.zero;

            cell.unlockIco = Img(cell.unlockHold, "Ico", SkillUnlockSprite(), Color.white, false);
            StretchFull(cell.unlockIco.rectTransform);
            cell.unlockHold.gameObject.SetActive(false);

            var btn = go.GetComponent<Button>();
            cell.btn = btn;
            StyleSelectableButton(btn);
            btn.onClick.AddListener(() =>
            {
                focusZone = FocusZone.Level;
                levelIndex = li;
                focusIndex = IndexOfFocusButton(btn);
                RefreshLevelVisuals();
                RefreshDetail();
                ApplyFocusVisual();
            });

            levelCells.Add(cell);
        }
        RefreshLevelVisuals();
    }

    void RefreshLevelVisuals()
    {
        ApplyRogueBoard();
        if (UsesLevelChain)
        {
            RefreshChainBoard();
            return;
        }
        if (IsRogueChapter)
        {
            rogueMap?.RefreshNodeVisuals();
            return;
        }
        if (gridHost == null || levelCells.Count == 0) return;

        float gw = gridHost.rect.width;
        float gh = gridHost.rect.height;
        if (gw < 10f) gw = 700f;
        if (gh < 10f) gh = 360f;
        const int cols = 5;
        int rows = Mathf.Max(1, Slots / cols);
        // 左右各留约半格；缝隙按格子比例，卡片用矩形铺满容器
        const float gapK = 0.10f;
        float cellW = gw / (1f + cols + (cols - 1) * gapK);
        float gapX = cellW * gapK;
        float padX = cellW * 0.5f;
        float gapY = Mathf.Max(8f, cellW * gapK);
        float padTop = gapY;
        float padBottom = gapY * 1.5f;
        float cellH = Mathf.Max(48f, (gh - padTop - padBottom - gapY * (rows - 1)) / rows);

        for (int i = 0; i < levelCells.Count; i++)
        {
            var cell = levelCells[i];
            if (cell?.go == null) continue;
            int id = LevelIdOf(i);
            string st = GetStatus(id);
            int row = i / cols;
            int col = i % cols;
            bool selected = i == levelIndex;

            cell.rt.sizeDelta = new Vector2(cellW, cellH);
            cell.rt.anchoredPosition = new Vector2(
                padX + col * (cellW + gapX) + cellW * 0.5f,
                -padTop - row * (cellH + gapY) - cellH * 0.5f);
            cell.rt.localScale = selected ? Vector3.one * 1.03f : Vector3.one;

            if (cell.glow != null)
            {
                cell.glow.DOKill();
                bool showGlow = st == "open" || selected;
                cell.glow.gameObject.SetActive(showGlow);
                if (showGlow)
                {
                    cell.glow.rectTransform.sizeDelta = new Vector2(cellW * 1.18f, cellH * 1.18f);
                    cell.glow.color = selected
                        ? new Color(Hot.r, Hot.g, Hot.b, 0.4f)
                        : new Color(Boom.r, Boom.g, Boom.b, 0.32f);
                    if (st == "open" && !selected)
                        cell.glow.DOFade(0.12f, 1.15f).SetLoops(-1, LoopType.Yoyo);
                }
            }

            if (cell.pad != null)
            {
                cell.pad.DOKill();
                cell.pad.sprite = PadFor(st);
                cell.pad.color = Color.white;
                if (st == "open")
                    cell.pad.DOFade(0.82f, 1.15f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
            }

            if (cell.ring != null)
            {
                cell.ring.DOKill();
                cell.ring.gameObject.SetActive(selected);
                if (selected)
                    cell.ring.DOFade(0.15f, 0.7f).SetLoops(-1, LoopType.Yoyo);
            }

            Color numCol = st == "done" ? new Color(0.784f, 1f, 0.831f)
                : st == "open" ? new Color(0.784f, 0.984f, 1f)
                : st == "full" ? new Color(0.55f, 0.62f, 0.72f)
                : Locked;
            if (selected) numCol = Hot;

            if (cell.num != null)
            {
                cell.num.text = ChapterUtil.DisplayNumberOf(chapterIndex, i).ToString();
                cell.num.fontSize = Mathf.Min(cellW, cellH) * 0.38f;
                cell.num.color = numCol;
            }
            if (cell.badge != null)
            {
                bool trial = IsSelectTrial(id) && st != "locked";
                cell.badge.text = trial ? TrialLabel() : StatusLabel(st);
                cell.badge.fontSize = Mathf.Max(12f, cellH * 0.14f);
                cell.badge.color = trial ? Boom : numCol;
            }
            if (cell.cg != null)
                cell.cg.alpha = st == "locked" ? 0.72f : 1f;
            if (cell.unlockHold != null)
            {
                bool trial = IsSelectTrial(id);
                bool unlock = HasSkillUnlock(id) && st != "done";
                bool mark = trial || unlock;
                if (!mark)
                {
                    cell.unlockHold.DOKill();
                    if (cell.unlockGlow != null)
                    {
                        cell.unlockGlow.DOKill();
                        cell.unlockGlow.rectTransform.DOKill();
                    }
                    cell.unlockHold.gameObject.SetActive(false);
                }
                else
                {
                    cell.unlockHold.gameObject.SetActive(true);
                    Sprite markSp = trial ? TrialMarkSprite() : SkillUnlockSprite();
                    Color halo = trial ? Boom : Hot;
                    PulseMarkHalo(cell.unlockGlow, cell.unlockIco, cell.unlockHold, markSp, halo, selected, 64f);
                }
            }
        }
    }

    static Sprite PadFor(string st)
    {
        if (st == "done") return padDone;
        if (st == "open") return padOpen;
        return padLocked;
    }

    void RefreshDetail()
    {
        if (IsRogueChapter)
        {
            RefreshRogueDetail();
            return;
        }
        SetRestartVisible(false);
        if (legendTmp != null)
            legendTmp.text = LegendHtml();
        int id = LevelIdOf(levelIndex);
        string st = GetStatus(id);

        if (chapterTitleTmp != null)
            LocalizationManager.SafeSetText(chapterTitleTmp, ChapterTitle(chapterIndex), LocalizationManager.GetCurrentFont() ?? uiFont);
        if (chapterDisTmp != null)
            LocalizationManager.SafeSetText(chapterDisTmp, ChapterDis(chapterIndex), LocalizationManager.GetCurrentFont() ?? uiFont);
        if (levelNoTmp != null) levelNoTmp.text = L("Info_LevelNo", ChapterUtil.DisplayNumberOf(chapterIndex, levelIndex));
        if (levelChapterTmp != null) levelChapterTmp.text = ChapterTitle(chapterIndex);
        if (levelTipTmp != null)
        {
            string carry = SkillCarryLine(id);
            string tip = st == "full" ? L("Info_MengCeng_1") : LevelRuleTip(chapterIndex, id);
            string last = "";
            if (st == "done")
            {
                LevelData data = SaveManager.GetLevelData(id);
                float t = data != null ? data.lastClearTime : 0f;
                if (t > 0.05f)
                    last = $"<color=#{ColorUtility.ToHtmlStringRGB(Cube)}>{L("Select_LastClearTime", LevelPlayTimer.Format(t))}</color>\n";
            }
            levelTipTmp.text = last + $"<color=#{ColorUtility.ToHtmlStringRGB(Hot)}>{carry}</color>\n{tip}";
        }
        if (levelStatusTmp != null)
        {
            bool trial = IsSelectTrial(id) && st != "locked";
            levelStatusTmp.text = trial ? TrialLabel() : StatusLabel(st);
            levelStatusTmp.color = trial ? Boom : st == "done" ? Cube : st == "open" ? Boom : Locked;
        }
        if (statusBg != null)
        {
            var ol = statusBg.GetComponent<Outline>();
            if (ol != null)
            {
                bool trial = IsSelectTrial(id) && st != "locked";
                ol.effectColor = trial ? Boom : st == "done" ? Cube : st == "open" ? Boom : Locked;
            }
        }

        bool coming = DemoGate.IsChapterComingSoon(chapterIndex);
        bool isFull = st == "full";
        bool canPlay = !coming && (st == "open" || st == "done");
        bool canSteam = coming || isFull;
        if (playBtn != null) playBtn.interactable = canPlay || canSteam;
        if (playLabelTmp != null)
        {
            if (canSteam)
                playLabelTmp.text = L("Select_DemoGoSteam");
            else
                playLabelTmp.text = st == "locked" ? L("Info_Togame_1")
                    : st == "done" ? L("Select_Replay")
                    : L("Select_Play");
        }
        StyleActionButtons();
        LayoutUnlockBox(id);

        RefreshDemoOverlay();
        if (UsesLevelChain) FillChainCard();
    }

    void ApplyRogueBoard()
    {
        bool chain = UsesLevelChain;
        if (rogueMap != null)
            rogueMap.SetVisible(false);
        if (chain && gridHost != null)
        {
            levelChain = ChapterLevelChainView.Ensure(gridHost, whiteSprite);
            levelChain.OnNodeChosen = null;
            levelChain.OnPlayClicked = OnPlay;
        }
        if (levelChain != null)
        {
            levelChain.SetVisible(chain);
            if (chain) levelChain.transform.SetAsLastSibling();
        }
        for (int i = 0; i < levelCells.Count; i++)
        {
            if (levelCells[i]?.go != null)
                levelCells[i].go.SetActive(!chain);
        }
    }

    int CurrentChainSlot()
    {
        if (IsRogueChapter)
        {
            RoguelikeMap.Ensure();
            int rid = RoguelikeMap.FirstReachableId();
            if (rid < 0 && RoguelikeMap.IsRunCleared())
                return RoguelikeMap.NodeCount - 1;
            if (rid < 0)
                return Mathf.Clamp(Mathf.Max(0, RoguelikeMap.CurrentId), 0, Slots - 1);
            return Mathf.Clamp(rid, 0, Slots - 1);
        }

        int lastDone = 0;
        bool anyDone = false;
        for (int n = 0; n < Slots; n++)
        {
            string st = GetStatus(LevelIdOf(n));
            if (st == "open") return n;
            if (st == "done")
            {
                lastDone = n;
                anyDone = true;
            }
        }
        return anyDone ? lastDone : 0;
    }

    void RefreshChainBoard()
    {
        if (levelChain == null) return;
        levelIndex = CurrentChainSlot();
        var infos = new ChapterLevelChainView.NodeInfo[Slots];
        for (int i = 0; i < Slots; i++)
        {
            if (IsRogueChapter)
            {
                bool done = RoguelikeMap.IsCleared(i);
                bool open = RoguelikeMap.IsReachable(i);
                infos[i] = new ChapterLevelChainView.NodeInfo
                {
                    caption = "LEVEL",
                    number = ChapterUtil.DisplayNumberOf(chapterIndex, i).ToString(),
                    status = done ? "done" : open ? "open" : "locked",
                    isCurrent = i == levelIndex,
                    interactable = false,
                };
            }
            else
            {
                string st = GetStatus(LevelIdOf(i));
                infos[i] = new ChapterLevelChainView.NodeInfo
                {
                    caption = "LEVEL",
                    number = ChapterUtil.DisplayNumberOf(chapterIndex, i).ToString(),
                    status = st,
                    isCurrent = i == levelIndex,
                    interactable = false,
                };
            }
        }
        levelChain.Bind(infos, levelIndex, animate: true);
        FillChainCard();
    }

    void FillChainCard()
    {
        if (levelChain == null) return;
        string play = playLabelTmp != null ? playLabelTmp.text : L("Select_Play");
        string rewardKey = L("Select_ChainReward");
        if (IsMissingLoc(rewardKey, "Select_ChainReward")) rewardKey = "奖励";
        string targetKey = L("Select_ChainTarget");
        if (IsMissingLoc(targetKey, "Select_ChainTarget")) targetKey = "过关分";

        if (IsRogueChapter)
        {
            RoguelikeMap.Ensure();
            var n = RoguelikeMap.Get(Mathf.Clamp(levelIndex, 0, RoguelikeMap.NodeCount - 1));
            string title = L("Info_LevelNo", ChapterUtil.DisplayNumberOf(chapterIndex, levelIndex));
            string reward = n != null ? RoguelikeMap.KindName(n.kind) : "";
            int goal = n != null ? LevelGoalUtil.GetTargetScoreForLevel(RoguelikeMap.LevelIdForNode(n.id)) : 0;
            bool open = n != null && (RoguelikeMap.IsReachable(n.id) || RoguelikeMap.IsRunCleared());
            bool playOn = open || DemoGate.ShouldPromptChapter2DemoEnd();
            levelChain.SetCard(title, rewardKey, reward, targetKey, goal > 0 ? goal.ToString() : "—", play, playOn);
            return;
        }

        int id = LevelIdOf(levelIndex);
        string st = GetStatus(id);
        string title2 = L("Info_LevelNo", ChapterUtil.DisplayNumberOf(chapterIndex, levelIndex));
        int target = LevelGoalUtil.GetTargetScoreForLevel(id);
        bool can = st == "open" || st == "done";
        levelChain.SetCard(title2, rewardKey, StatusLabel(st), targetKey, target > 0 ? target.ToString() : "—", play, can);
    }

    void RefreshRogueDetail()
    {
        RoguelikeMap.Ensure();
        int nextId = RoguelikeMap.FirstReachableId();
        if (nextId < 0)
        {
            int peek = RoguelikeMap.PeekNextNodeId();
            if (peek >= 0 && !DemoGate.IsRoguelikeNodeInDemo(peek))
                nextId = peek;
        }
        var n = nextId >= 0 ? RoguelikeMap.Get(nextId) : RoguelikeMap.Get(RoguelikeMap.CurrentId);
        bool runClear = RoguelikeMap.IsRunCleared();
        if (runClear)
            n = RoguelikeMap.Get(RoguelikeMap.NodeCount - 1);
        bool open = n != null && RoguelikeMap.IsReachable(n.id);
        bool done = n != null && RoguelikeMap.IsCleared(n.id);
        bool bossDone = runClear;
        string stLabel = bossDone ? L("Rogue_RunClear")
            : done ? L("Info_Togame_3")
            : open ? L("Info_Togame_2")
            : L("Info_Togame_1");
        if (IsMissingLoc(stLabel, "Rogue_RunClear")) stLabel = "征途完成";

        if (chapterTitleTmp != null)
            LocalizationManager.SafeSetText(chapterTitleTmp, ChapterTitle(chapterIndex), LocalizationManager.GetCurrentFont() ?? uiFont);
        if (chapterDisTmp != null)
            LocalizationManager.SafeSetText(chapterDisTmp, ChapterDis(chapterIndex), LocalizationManager.GetCurrentFont() ?? uiFont);
        if (legendTmp != null)
        {
            string legend = L("Rogue_Legend");
            if (IsMissingLoc(legend, "Rogue_Legend"))
                legend = "战 战斗 · 精 精英 · 憩 休整 · 店 商店 · 事 事件 · 首 首领";
            legendTmp.text = legend;
        }
        if (levelNoTmp != null && n != null)
        {
            levelNoTmp.text = n.kind == RoguelikeNodeKind.Boss
                ? L("Rogue_Kind_Champion")
                : ChapterUtil.DisplayNumberOf(chapterIndex, n.id) + " · " + RoguelikeMap.KindName(n.kind);
            if (n.kind == RoguelikeNodeKind.Boss && IsMissingLoc(levelNoTmp.text, "Rogue_Kind_Champion"))
                levelNoTmp.text = "夺冠";
        }
        if (levelChapterTmp != null) levelChapterTmp.text = ChapterTitle(chapterIndex);
        if (levelTipTmp != null && n != null)
        {
            string tip = chapterIndex == ChapterUtil.UiChapter3Index
                ? Chapter3RuleTip(RoguelikeMap.LevelIdForNode(n.id))
                : chapterIndex == ChapterUtil.UiChapter4Index
                    ? Chapter4RuleTip(RoguelikeMap.LevelIdForNode(n.id))
                    : ChapterTip(chapterIndex);
            levelTipTmp.text = RoguelikeMap.KindTip(n.kind) + "\n" +
                $"<color=#{ColorUtility.ToHtmlStringRGB(Hot)}>{tip}</color>";
        }
        if (levelStatusTmp != null)
        {
            levelStatusTmp.text = stLabel;
            levelStatusTmp.color = done ? Cube : open ? Boom : Locked;
        }
        if (statusBg != null)
        {
            var ol = statusBg.GetComponent<Outline>();
            if (ol != null)
                ol.effectColor = done ? Cube : open ? Boom : Locked;
        }

        bool demoEnd = DemoGate.ShouldPromptChapter2DemoEnd();
        bool canPlay = open || bossDone || demoEnd;
        if (playBtn != null) playBtn.interactable = canPlay;
        if (playLabelTmp != null)
        {
            string label;
            if (bossDone && !demoEnd)
            {
                label = L("Rogue_NewRun");
                if (IsMissingLoc(label, "Rogue_NewRun")) label = "新的征途";
            }
            else if (open || demoEnd)
            {
                label = L("Chapter2_SectionContinue");
                if (IsMissingLoc(label, "Chapter2_SectionContinue")) label = "继续";
            }
            else
            {
                label = L("Info_Togame_1");
            }
            playLabelTmp.text = label;
        }

        bool coming = DemoGate.IsChapterComingSoon(chapterIndex);
        int nodeId = n != null ? n.id : -1;
        SetRestartVisible(!coming && (DemoGate.IsChapter2DemoLastSection(nodeId) || DemoGate.IsChapter2DemoFinished()));
        if (restartLabelTmp != null)
        {
            string restartLabel = L("Rogue_RestartFromFirst");
            if (IsMissingLoc(restartLabel, "Rogue_RestartFromFirst"))
                restartLabel = "从头开始";
            restartLabelTmp.text = restartLabel;
        }
        StyleActionButtons();
        LayoutUnlockBox(-1);

        RefreshDemoOverlay();
        if (UsesLevelChain) FillChainCard();
    }

    void PlayRogueSelection()
    {
        RoguelikeMap.Ensure();
        if (RoguelikeMap.IsRunCleared())
        {
            AnalyticsManager.Instance?.ClearRoguelikeRun();
            RoguelikeMap.ResetRun();
        }
        if (RoguelikeMap.TryBeginNextEncounter(out int levelId))
        {
            StartLockedLevel(levelId, keepRoguelikeEncounter: true);
            return;
        }
        if (DemoGate.ShouldPromptChapter2DemoEnd())
        {
            DemoExperienceEndUi.Show();
            return;
        }
        rogueMap?.Rebuild();
        RefreshChapterVisuals();
        RefreshRogueDetail();
    }

    void StartLockedLevel(int id, bool keepRoguelikeEncounter = false)
    {
        if (!keepRoguelikeEncounter)
            RoguelikeMap.CancelPendingEncounter();
        Chapter2SectionComplete.ClearLatch();
        LockLevelStart(id);

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.sendNavigationEvents = false;
        }

        Debug.Log($"[HtmlStyleLevelSelect] Start level {id}");
        if (!EndlessMode.Active && id == ChapterUtil.DemoVideoLevelId)
        {
            StatusContant.levelIndex = id;
            if (overlay != null)
                overlay.SetActive(false);
            Level5ExpertDemoUi.TryBeginForCurrentLevel();
            return;
        }
        UIManager.Instance.ShowOnly("ready");
        StatusContant.levelIndex = id;

        var nc = Object.FindObjectOfType<NodeController>(true);
        if (nc != null) { nc.loadingGame(); return; }
        var nc2 = Object.FindObjectOfType<NodeController2>(true);
        if (nc2 != null) { nc2.loadingGame(); return; }
        foreach (var c in Resources.FindObjectsOfTypeAll<NodeController>())
        {
            if (c != null && c.gameObject.scene.IsValid()) { c.loadingGame(); return; }
        }
        foreach (var c in Resources.FindObjectsOfTypeAll<NodeController2>())
        {
            if (c != null && c.gameObject.scene.IsValid()) { c.loadingGame(); return; }
        }
        Debug.LogError("[HtmlStyleLevelSelect] 找不到 NodeController");
    }

    void OnPlay()
    {
        EndlessMode.End();
        if (DemoGate.IsChapterComingSoon(chapterIndex))
        {
            DemoGate.OpenSteamPage();
            return;
        }

        if (IsRogueChapter)
        {
            PlayRogueSelection();
            return;
        }

        int id = LevelIdOf(levelIndex);
        string st = GetStatus(id);
        if (st == "full" || DemoGate.IsFullGameOnlyLevel(id))
        {
            DemoGate.OpenWishlistPage();
            return;
        }
        if (st == "locked")
            return;

        StartLockedLevel(id);
    }

    void OnRestartFromFirst()
    {
        if (!IsRogueChapter) return;
        EndlessMode.End();
        if (DemoGate.IsChapterComingSoon(chapterIndex))
        {
            DemoGate.OpenSteamPage();
            return;
        }

        HighlightRecorder.Abort();
        GoldWallet.BeginRun();
        SkillLoadout.ResetPrompt();
        Chapter2SectionComplete.ClearLatch();
        if (!RoguelikeMap.TryRestartFromFirst(out int levelId))
        {
            rogueMap?.Rebuild();
            RefreshChapterVisuals();
            RefreshRogueDetail();
            return;
        }
        StartLockedLevel(levelId, keepRoguelikeEncounter: true);
    }

    void SetRestartVisible(bool on)
    {
        if (restartBtn != null)
        {
            restartBtn.gameObject.SetActive(on);
            restartBtn.interactable = on;
        }
        RebuildFocusList();
        if (!on && focusZone == FocusZone.Restart)
            SetFocusPlay();
        else if (focusZone == FocusZone.Play)
            focusIndex = IndexOfFocusButton(playBtn);
        else if (focusZone == FocusZone.Restart)
            focusIndex = IndexOfFocusButton(restartBtn);
    }

    static void SetMainMenuButtonsInteractable(bool on)
    {
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main == null) return;
        foreach (var btn in main.GetComponentsInChildren<Button>(true))
        {
            if (btn == null) continue;
            btn.interactable = on;
        }
    }

    void Update()
    {
        if (overlay == null || !overlay.activeInHierarchy) return;
        if (DemoExperienceEndUi.IsVisible) return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            AnalyticsManager.Instance?.NotifyEscPress("level_select");
            AnalyticsManager.Instance?.NotifyReturnHome("level_select");
            ClearLevelLock();
            SetMainMenuButtonsInteractable(true);
            if (EventSystem.current != null)
                EventSystem.current.sendNavigationEvents = true;
            UIManager.Instance?.ShowOnly("main");
            HtmlStyleHomeMenu.Instance?.ShowPlayModeSelect();
            return;
        }

        if (Input.GetKeyDown(KeyCode.RightArrow)) MoveFocus(1, 0);
        else if (Input.GetKeyDown(KeyCode.LeftArrow)) MoveFocus(-1, 0);
        else if (Input.GetKeyDown(KeyCode.DownArrow)) MoveFocus(0, -1);
        else if (Input.GetKeyDown(KeyCode.UpArrow)) MoveFocus(0, 1);
        else if (Input.GetKeyDown(KeyCode.Tab))
        {
            bool back = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            CycleFocus(back ? -1 : 1);
        }
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
        {
            if (Time.frameCount <= ignoreConfirmUntilFrame)
                return;
            ActivateFocused();
        }
    }

    void SetupKeyboardFocus(bool preferLevel)
    {
        RebuildFocusList();
        if (preferLevel && UsesLevelChain && playBtn != null)
        {
            focusZone = FocusZone.Play;
            focusIndex = IndexOfFocusButton(playBtn);
        }
        else if (preferLevel && levelCells.Count > 0)
        {
            focusZone = FocusZone.Level;
            focusIndex = IndexOfFocusButton(levelCells[Mathf.Clamp(levelIndex, 0, levelCells.Count - 1)].btn);
        }
        else if (focusButtons.Count > 0)
            focusIndex = Mathf.Clamp(focusIndex, 0, focusButtons.Count - 1);

        // 不用全局 TabNavigator，避免与本页方向键导航打架
        if (ButtonTabNavigator.Instance != null)
            ButtonTabNavigator.Instance.OnPanelOpened(new List<Button>());

        ApplyFocusVisual();
    }

    void RebuildFocusList()
    {
        focusButtons.Clear();
        if (backBtn != null) focusButtons.Add(backBtn);
        for (int i = 0; i < chapterCells.Count; i++)
            if (chapterCells[i]?.btn != null) focusButtons.Add(chapterCells[i].btn);
        if (!UsesLevelChain)
        {
            for (int i = 0; i < levelCells.Count; i++)
                if (levelCells[i]?.btn != null) focusButtons.Add(levelCells[i].btn);
        }
        if (IsRestartFocusable()) focusButtons.Add(restartBtn);
        if (playBtn != null) focusButtons.Add(playBtn);
    }

    bool IsRestartFocusable()
    {
        return restartBtn != null && restartBtn.gameObject.activeInHierarchy && restartBtn.interactable;
    }

    int IndexOfFocusButton(Button btn)
    {
        if (btn == null || focusButtons.Count == 0) RebuildFocusList();
        int i = focusButtons.IndexOf(btn);
        return i >= 0 ? i : 0;
    }

    static void StyleSelectableButton(Button btn)
    {
        if (btn == null) return;
        var cols = btn.colors;
        cols.normalColor = Color.white;
        cols.highlightedColor = new Color(1f, 0.95f, 0.55f, 1f);
        cols.selectedColor = Hot;
        cols.pressedColor = Hot;
        cols.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
        cols.colorMultiplier = 1f;
        btn.colors = cols;
        var nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;
    }

    void WatchActionFocus(Button btn, FocusZone zone)
    {
        if (btn == null) return;
        var et = btn.gameObject.GetComponent<EventTrigger>();
        if (et == null) et = btn.gameObject.AddComponent<EventTrigger>();
        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ =>
        {
            if (zone == FocusZone.Play) SetFocusPlay();
            else if (zone == FocusZone.Restart) SetFocusRestart();
            ApplyFocusVisual();
        });
        et.triggers.Add(enter);
    }

    void StyleActionButtons()
    {
        bool playEnabled = playBtn != null && playBtn.interactable;
        bool playFocus = focusZone == FocusZone.Play && playEnabled;
        if (playImg != null)
        {
            playImg.type = Image.Type.Sliced;
            playImg.sprite = Round12();
            playImg.color = playEnabled
                ? (playFocus ? Color.Lerp(ConfirmFill, Color.white, 0.18f) : ConfirmFill)
                : BtnOffFill;
        }
        if (playLabelTmp != null)
            playLabelTmp.color = playEnabled ? ConfirmInk : BtnOffInk;
        if (playFocusOl != null)
        {
            playFocusOl.effectColor = playFocus ? Color.white : new Color(1f, 1f, 1f, 0f);
            playFocusOl.effectDistance = playFocus ? new Vector2(2.4f, -2.4f) : new Vector2(1.4f, -1.4f);
        }
        if (playBtn != null)
        {
            playBtn.transition = Selectable.Transition.None;
            playBtn.transform.localScale = playFocus ? new Vector3(1.02f, 1.02f, 1f) : Vector3.one;
        }

        bool restartFocus = focusZone == FocusZone.Restart && IsRestartFocusable();
        if (restartImg != null)
        {
            restartImg.type = Image.Type.Sliced;
            restartImg.sprite = Round12();
            restartImg.color = restartFocus
                ? new Color(0.09f, 0.16f, 0.26f, 0.96f)
                : GhostFill;
        }
        if (restartLabelTmp != null)
            restartLabelTmp.color = restartFocus ? Color.white : Ink;
        if (restartFocusOl != null)
        {
            restartFocusOl.effectColor = restartFocus ? Hot : GhostLine;
            restartFocusOl.effectDistance = restartFocus ? new Vector2(2.2f, -2.2f) : new Vector2(1.4f, -1.4f);
        }
        if (restartBtn != null)
            restartBtn.transform.localScale = restartFocus ? new Vector3(1.02f, 1.02f, 1f) : Vector3.one;
    }

    static Sprite Round12()
    {
        if (round12Sprite == null)
            round12Sprite = MakeRoundSprite(64, 12);
        return round12Sprite;
    }

    static Sprite MakeRoundSprite(int size, int radius)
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
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        sp.name = "HtmlRound" + radius;
        return sp;
    }

    void CycleFocus(int delta)
    {
        if (focusButtons.Count == 0) RebuildFocusList();
        if (focusButtons.Count == 0) return;
        focusIndex = (focusIndex + delta + focusButtons.Count) % focusButtons.Count;
        SyncZoneFromFocusIndex();
        ApplyFocusSelection();
        ApplyFocusVisual();
        PlayFocusSfx();
    }

    void MoveFocus(int dx, int dy)
    {
        if (focusButtons.Count == 0) RebuildFocusList();
        SyncZoneFromFocusIndex();

        switch (focusZone)
        {
            case FocusZone.Back:
                if (dy < 0 || dx != 0)
                    SetFocusChapter(chapterIndex);
                break;

            case FocusZone.Chapter:
                if (dx != 0)
                    SetFocusChapter(Mathf.Clamp(chapterIndex + dx, 0, ChapterCount - 1));
                else if (dy > 0)
                    SetFocusBack();
                else if (dy < 0)
                {
                    if (IsRogueChapter) SetFocusPlay();
                    else SetFocusLevel(Mathf.Clamp(chapterIndex, 0, Slots - 1));
                }
                break;

            case FocusZone.Level:
            {
                int col = levelIndex % 5;
                int row = levelIndex / 5;
                if (dx > 0)
                {
                    if (col < 4) SetFocusLevel(levelIndex + 1);
                    else SetFocusPlay();
                }
                else if (dx < 0)
                {
                    if (col > 0) SetFocusLevel(levelIndex - 1);
                }
                else if (dy > 0)
                {
                    if (row > 0) SetFocusLevel(levelIndex - 5);
                    else SetFocusChapter(Mathf.Clamp(col, 0, ChapterCount - 1));
                }
                else if (dy < 0)
                {
                    if (row < Slots / 5 - 1) SetFocusLevel(levelIndex + 5);
                    else SetFocusPlay();
                }
                break;
            }

            case FocusZone.Play:
                if (IsRogueChapter)
                {
                    if (dy > 0 && IsRestartFocusable())
                        SetFocusRestart();
                    else if (dx < 0 || dy > 0)
                        SetFocusChapter(chapterIndex);
                    else if (dx > 0 || dy < 0)
                        SetFocusBack();
                }
                else if (dx < 0)
                    SetFocusLevel(Mathf.Min(levelIndex, Slots - 1));
                else if (dy > 0)
                    SetFocusLevel(Mathf.Min((Slots - 5) + (levelIndex % 5), Slots - 1));
                else if (dx > 0 || dy < 0)
                    SetFocusBack();
                break;

            case FocusZone.Restart:
                if (dy < 0)
                    SetFocusPlay();
                else if (dx < 0 || dy > 0)
                    SetFocusChapter(chapterIndex);
                else if (dx > 0)
                    SetFocusBack();
                break;
        }

        ApplyFocusVisual();
        PlayFocusSfx();
    }

    void SetFocusBack()
    {
        focusZone = FocusZone.Back;
        focusIndex = IndexOfFocusButton(backBtn);
        ApplyFocusSelection();
    }

    void SetFocusChapter(int index)
    {
        index = Mathf.Clamp(index, 0, ChapterCount - 1);
        focusZone = FocusZone.Chapter;
        if (index != chapterIndex)
            SelectChapter(index);
        else
        {
            RefreshChapterVisuals();
            RefreshLevelVisuals();
            RefreshDetail();
            RefreshDemoOverlay();
        }
        if (index < chapterCells.Count && chapterCells[index]?.btn != null)
            focusIndex = IndexOfFocusButton(chapterCells[index].btn);
        ApplyFocusSelection();
    }

    void SetFocusLevel(int index)
    {
        index = Mathf.Clamp(index, 0, Slots - 1);
        focusZone = FocusZone.Level;
        levelIndex = index;
        RefreshLevelVisuals();
        RefreshDetail();
        if (index < levelCells.Count && levelCells[index]?.btn != null)
            focusIndex = IndexOfFocusButton(levelCells[index].btn);
        ApplyFocusSelection();
    }

    void SetFocusPlay()
    {
        focusZone = FocusZone.Play;
        focusIndex = IndexOfFocusButton(playBtn);
        ApplyFocusSelection();
    }

    void SetFocusRestart()
    {
        if (!IsRestartFocusable())
        {
            SetFocusPlay();
            return;
        }
        focusZone = FocusZone.Restart;
        focusIndex = IndexOfFocusButton(restartBtn);
        ApplyFocusSelection();
    }

    void SyncZoneFromFocusIndex()
    {
        if (focusButtons.Count == 0) return;
        focusIndex = Mathf.Clamp(focusIndex, 0, focusButtons.Count - 1);
        var btn = focusButtons[focusIndex];
        if (btn == backBtn) focusZone = FocusZone.Back;
        else if (btn == playBtn) focusZone = FocusZone.Play;
        else if (btn == restartBtn) focusZone = FocusZone.Restart;
        else
        {
            for (int i = 0; i < chapterCells.Count; i++)
                if (chapterCells[i]?.btn == btn) { focusZone = FocusZone.Chapter; return; }
            for (int i = 0; i < levelCells.Count; i++)
                if (levelCells[i]?.btn == btn) { focusZone = FocusZone.Level; return; }
        }
    }

    void ApplyFocusSelection()
    {
        // 关卡页只用自绘焦点，不写入 EventSystem。
        // 否则 StandaloneInputModule 会把 Enter 交给主菜单残留选中的「开始游戏」。
        if (EventSystem.current == null) return;
        var cur = EventSystem.current.currentSelectedGameObject;
        if (cur != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    void ApplyFocusVisual()
    {
        bool backOn = focusZone == FocusZone.Back;

        if (backFocusOl != null)
        {
            backFocusOl.effectColor = backOn ? Hot : new Color(Boom.r, Boom.g, Boom.b, 0.55f);
            backFocusOl.effectDistance = backOn ? new Vector2(2.4f, -2.4f) : new Vector2(1.2f, -1.2f);
        }
        if (backLabelTmp != null)
            backLabelTmp.color = backOn ? Hot : Ink;

        StyleActionButtons();

        // 章节：焦点描边加亮
        for (int i = 0; i < chapterCells.Count; i++)
        {
            var cell = chapterCells[i];
            if (cell?.outline == null) continue;
            bool on = focusZone == FocusZone.Chapter && i == chapterIndex;
            bool active = i == chapterIndex;
            Color tint = ChapterTint[i];
            cell.outline.effectColor = on ? Hot : (active ? Hot : new Color(tint.r, tint.g, tint.b, 0.45f));
            cell.outline.effectDistance = on ? new Vector2(2.2f, -2.2f) : new Vector2(1.4f, -1.4f);
        }

        ApplyFocusSelection();
    }

    void ActivateFocused()
    {
        // 先掐掉 EventSystem，防止同帧 Submit 点到主菜单「开始游戏」
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        SyncZoneFromFocusIndex();
        switch (focusZone)
        {
            case FocusZone.Back:
                backBtn?.onClick.Invoke();
                break;
            case FocusZone.Chapter:
                SetFocusLevel(levelIndex);
                ApplyFocusVisual();
                PlayFocusSfx();
                break;
            case FocusZone.Level:
            {
                int id = LevelIdOf(levelIndex);
                string st = GetStatus(id);
                if (st == "open" || st == "done")
                    OnPlay();
                else
                {
                    SetFocusPlay();
                    ApplyFocusVisual();
                    PlayFocusSfx();
                }
                break;
            }
            case FocusZone.Play:
                OnPlay();
                break;
            case FocusZone.Restart:
                OnRestartFromFirst();
                break;
        }
    }

    void PlayFocusSfx()
    {
        // 关卡页：仅键盘/手柄切换焦点播选中音，鼠标悬停不播
        if (MusicManager.Instance != null)
            MusicManager.Instance.ButtonHoverMusic();
    }

    static string GetStatus(int levelId)
    {
        if (DemoGate.IsDemo)
        {
            int ch = (levelId - 1) / ChapterUtil.LevelsPerChapter;
            if (!DemoGate.IsChapterOpen(ch))
                return "locked";
            if (DemoGate.IsFullGameOnlyLevel(levelId))
                return "full";
        }

        if (DemoGate.IsLevelCleared(levelId))
            return "done";
        if (DemoGate.CanEnterLevel(levelId))
            return "open";
        return "locked";
    }

    static string StatusLabel(string st)
    {
        if (st == "done") return L("Info_Togame_3");
        if (st == "open") return L("Info_Togame_2");
        if (st == "full") return L("Select_DemoFullOnly");
        return L("Info_Togame_1");
    }

    // ——— helpers ———

    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
    }

    static Sprite MarkHaloSprite()
    {
        if (markHaloSprite == null || markHaloSprite.texture == null || markHaloSprite.texture.width < MarkTexSize)
            markHaloSprite = MakeMarkHaloSprite(MarkTexSize);
        return markHaloSprite;
    }

    static void PulseMarkHalo(Image glow, Image ico, RectTransform hold, Sprite mark, Color halo, bool selected, float glowSize)
    {
        if (ico != null)
        {
            ico.sprite = mark;
            ico.color = Color.white;
            ico.preserveAspect = true;
            var ol = ico.GetComponent<Outline>();
            if (ol != null)
                ol.enabled = false;
        }
        if (glow != null)
        {
            glow.DOKill();
            glow.rectTransform.DOKill();
            glow.sprite = MarkHaloSprite();
            glow.color = new Color(halo.r, halo.g, halo.b, 0.78f);
            glow.rectTransform.sizeDelta = new Vector2(glowSize, glowSize);
            glow.rectTransform.localScale = Vector3.one;
            glow.DOFade(1f, 0.48f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
            glow.rectTransform.DOScale(1.28f, 0.48f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
        }
        if (hold != null)
        {
            hold.DOKill();
            hold.localScale = selected ? Vector3.one * 1.08f : Vector3.one;
            hold.DOScale(selected ? 1.18f : 1.12f, 0.55f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
        }
    }

    static Image Img(Transform parent, string name, Sprite sp, Color c, bool raycast)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sp;
        img.color = c;
        img.raycastTarget = raycast;
        return img;
    }

    static Button Btn(Transform parent, string name, Sprite sp, Color c)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sp;
        img.color = c;
        img.raycastTarget = true;
        var nav = go.GetComponent<Button>().navigation;
        nav.mode = Navigation.Mode.None;
        go.GetComponent<Button>().navigation = nav;
        return go.GetComponent<Button>();
    }

    TextMeshProUGUI Tmp(Transform parent, string name, string text, float size, Color color, bool display, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        var font = LocalizationManager.GetCurrentFont();
        if (!LocalizationManager.IsUsableTmpFont(font))
            font = LocalizationManager.IsUsableTmpFont(uiFont) ? uiFont : LocalizationManager.GetChineseUiFont();
        LocalizationManager.SafeSetText(tmp, text ?? "", font);
        tmp.fontSize = size;
        tmp.color = color;
        tmp.fontStyle = display ? FontStyles.Bold : FontStyles.Normal;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = false;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.richText = true;
        return tmp;
    }

    static Material CreateGlowMat(TextMeshProUGUI tmp, Color glow, float power)
    {
        if (tmp.fontSharedMaterial == null) return null;
        var mat = new Material(tmp.fontSharedMaterial);
        if (mat.HasProperty(ShaderUtilities.ID_GlowColor))
        {
            mat.EnableKeyword("GLOW_ON");
            mat.SetColor(ShaderUtilities.ID_GlowColor, new Color(glow.r, glow.g, glow.b, power));
            mat.SetFloat(ShaderUtilities.ID_GlowPower, power);
            mat.SetFloat(ShaderUtilities.ID_GlowOuter, 0.6f);
        }
        return mat;
    }

    static void EnsureSprites()
    {
        if (whiteSprite == null)
        {
            whiteSprite = Sprite.Create(Texture2D.whiteTexture,
                new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            whiteSprite.name = "HtmlWhite";
        }
        if (chipSprite == null)
            chipSprite = MakePolySprite("HtmlChip", 160, 72, ChipPoly(),
                new Color(0.9f, 0.95f, 1f, 1f), new Color(0.55f, 0.62f, 0.72f, 1f), 0.22f, 2.2f);
        if (padDone == null)
            padDone = MakePadSprite("PadDone",
                new Color(0.03f, 0.14f, 0.07f, 0.98f),
                new Color(0.05f, 0.28f, 0.12f, 0.98f),
                new Color(Cube.r, Cube.g, Cube.b, 0.85f),
                new Color(0f, 0.55f, 0.12f, 0.35f));
        if (padOpen == null)
            padOpen = MakePadSprite("PadOpen",
                new Color(0.02f, 0.1f, 0.16f, 0.98f),
                new Color(0.04f, 0.2f, 0.28f, 0.98f),
                new Color(Boom.r, Boom.g, Boom.b, 0.9f),
                new Color(0f, 0.55f, 0.7f, 0.4f));
        if (padLocked == null)
            padLocked = MakePadSprite("PadLocked",
                new Color(0.08f, 0.09f, 0.11f, 0.95f),
                new Color(0.12f, 0.14f, 0.17f, 0.95f),
                new Color(0.4f, 0.45f, 0.5f, 0.45f),
                Color.clear);
        if (round12Sprite == null)
            round12Sprite = MakeRoundSprite(64, 12);
        if (softGlow == null)
            softGlow = MakeGlowSprite(128);
        if (markHaloSprite == null || markHaloSprite.texture == null || markHaloSprite.texture.width < MarkTexSize)
            markHaloSprite = MakeMarkHaloSprite(MarkTexSize);
        if (skillUnlockSprite != null && skillUnlockSprite.texture != null && skillUnlockSprite.texture.width < MarkTexSize)
            skillUnlockSprite = null;
        if (trialMarkSprite != null && trialMarkSprite.texture != null && trialMarkSprite.texture.width < MarkTexSize)
            trialMarkSprite = null;
        if (unlockLockSprite != null && unlockLockSprite.texture != null && unlockLockSprite.texture.width < 192)
            unlockLockSprite = null;
    }

    static Vector2[] ChipPoly() => new[]
    {
        new Vector2(0.10f, 1f), new Vector2(1f, 1f), new Vector2(0.90f, 0f), new Vector2(0f, 0f)
    };

    static Vector2[] PadPoly() => new[]
    {
        new Vector2(0.14f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0.14f),
        new Vector2(0.86f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0.86f)
    };

    static Sprite MakePadSprite(string name, Color top, Color bot, Color border, Color hi)
    {
        int w = 160, h = 160;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Bilinear };
        var poly = ToPx(PadPoly(), w, h);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            var p = new Vector2(x + 0.5f, y + 0.5f);
            if (!PointInPoly(p, poly)) { tex.SetPixel(x, y, Color.clear); continue; }
            float edge = EdgeDist(p, poly);
            float aa = Mathf.Clamp01(edge / 1.6f);
            float v = y / (float)(h - 1);
            float u = x / (float)(w - 1);
            Color c = Color.Lerp(bot, top, v);
            // 左上高光
            float gloss = Mathf.Clamp01(1.1f - (u * 0.55f + (1f - v) * 0.7f));
            if (hi.a > 0.01f) c = Color.Lerp(c, hi, gloss * 0.55f);
            // 描边
            if (edge < 3.2f) c = Color.Lerp(border, c, Mathf.Clamp01(edge / 3.2f));
            c.a = aa;
            tex.SetPixel(x, y, c);
        }
        tex.Apply(false, false);
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite MakePolySprite(string name, int w, int h, Vector2[] uvPoly, Color top, Color bot, float gloss, float border)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Bilinear };
        var poly = ToPx(uvPoly, w, h);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            var p = new Vector2(x + 0.5f, y + 0.5f);
            if (!PointInPoly(p, poly)) { tex.SetPixel(x, y, Color.clear); continue; }
            float edge = EdgeDist(p, poly);
            float aa = Mathf.Clamp01(edge / 1.5f);
            float v = y / (float)(h - 1);
            Color c = Color.Lerp(bot, top, v);
            float g = Mathf.Clamp01(1f - ((x / (float)(w - 1)) * 0.4f + (1f - v) * 0.5f));
            c = Color.Lerp(c, Color.white, g * gloss * 0.35f);
            if (border > 0.1f && edge < border)
                c = Color.Lerp(new Color(1f, 1f, 1f, 0.55f), c, edge / border);
            c.a = aa;
            tex.SetPixel(x, y, c);
        }
        tex.Apply(false, false);
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    static Vector2[] ToPx(Vector2[] uv, int w, int h)
    {
        var poly = new Vector2[uv.Length];
        for (int i = 0; i < uv.Length; i++)
            poly[i] = new Vector2(uv[i].x * (w - 1), uv[i].y * (h - 1));
        return poly;
    }

    static bool PointInPoly(Vector2 p, Vector2[] poly)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            if (((poly[i].y > p.y) != (poly[j].y > p.y)) &&
                (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y + 1e-6f) + poly[i].x))
                inside = !inside;
        }
        return inside;
    }

    static float EdgeDist(Vector2 p, Vector2[] poly)
    {
        float min = 9999f;
        for (int i = 0; i < poly.Length; i++)
        {
            Vector2 a = poly[i];
            Vector2 b = poly[(i + 1) % poly.Length];
            min = Mathf.Min(min, DistPointSeg(p, a, b));
        }
        return min;
    }

    static float DistPointSeg(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / (ab.sqrMagnitude + 1e-6f));
        return Vector2.Distance(p, a + ab * t);
    }

    static Sprite MakeGlowSprite(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        float r = size * 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
            float a = Mathf.Clamp01(1f - d);
            a = a * a * a;
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        tex.Apply(false, false);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    const int MarkTexSize = 256;

    static Vector2[] MarkHexPoly(int n, float inset01)
    {
        var hex = new[]
        {
            new Vector2(17f, 32.6f), new Vector2(32f, 24f), new Vector2(32f, 9.8f),
            new Vector2(17f, 1.4f), new Vector2(2f, 9.8f), new Vector2(2f, 24f)
        };
        float inset = n * inset01;
        float s = (n - inset * 2f) / 34f;
        for (int i = 0; i < hex.Length; i++)
            hex[i] = new Vector2(hex[i].x * s + inset, hex[i].y * s + inset);
        return hex;
    }

    static Sprite MakeMarkHaloSprite(int n)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Trilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var hex = MarkHexPoly(n, 0.20f);
        float k = 96f / n;
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            var p = new Vector2(x + 0.5f, y + 0.5f);
            float d = EdgeDist(p, hex);
            float a;
            if (PointInPoly(p, hex))
                a = 0.50f + 0.50f * Mathf.Clamp01(1.6f - d / (5f / k));
            else
            {
                a = Mathf.Exp(-d * 0.14f * k) * 0.98f;
                if (a < 0.03f) a = 0f;
            }
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        tex.Apply(true, false);
        var sp = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        sp.name = "MarkHaloHex";
        return sp;
    }

    static Sprite SkillUnlockSprite()
    {
        if (skillUnlockSprite != null) return skillUnlockSprite;
        const int n = MarkTexSize;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Trilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        const float inset01 = 0.05f;
        var hex = MarkHexPoly(n, inset01);
        float inset = n * inset01;
        float s = (n - inset * 2f) / 34f;
        float k = n / 64f;
        float aa = n / 40f;
        Color gold = new Color(1f, 0.922f, 0.016f, 1f);
        Color rim = new Color(1f, 0.965f, 0.69f, 1f);
        Color ink = new Color(0.102f, 0.071f, 0f, 1f);
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            var p = new Vector2(x + 0.5f, y + 0.5f);
            float edge = EdgeDist(p, hex);
            bool inside = PointInPoly(p, hex);
            float sd = inside ? -edge : edge;
            float cover = Mathf.SmoothStep(0f, 1f, (aa - sd) / (aa * 2f));
            if (cover <= 0.01f)
            {
                tex.SetPixel(x, y, Color.clear);
                continue;
            }
            float inner = inside ? edge : 0f;
            Color c = Color.Lerp(gold, rim, Mathf.Clamp01(1.2f - inner / (4f * k)) * 0.35f);
            if (inner < 2.2f * k) c = Color.Lerp(rim, c, Mathf.Clamp01(inner / (2.2f * k)));
            c.a *= cover;
            tex.SetPixel(x, y, c);
        }
        void StampPoly(Vector2[] svg)
        {
            var poly = new Vector2[svg.Length];
            for (int i = 0; i < svg.Length; i++)
            {
                float hx = svg[i].x * 0.916f + 6f;
                float hy = svg[i].y * 0.916f + 6f;
                poly[i] = new Vector2(hx * s + inset, (34f - hy) * s + inset);
            }
            float paa = n / 50f;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float pe = EdgeDist(p, poly);
                bool pin = PointInPoly(p, poly);
                float pcover = Mathf.SmoothStep(0f, 1f, (paa - (pin ? -pe : pe)) / (paa * 2f));
                if (pcover <= 0.02f) continue;
                Color c = tex.GetPixel(x, y);
                if (c.a < 0.04f) continue;
                tex.SetPixel(x, y, Color.Lerp(c, ink, 0.92f * pcover));
            }
        }
        StampPoly(new[]
        {
            new Vector2(14.2f, 3.2f), new Vector2(15.6f, 6.4f), new Vector2(18.8f, 7.8f),
            new Vector2(15.6f, 9.2f), new Vector2(14.2f, 12.4f), new Vector2(12.8f, 9.2f),
            new Vector2(9.6f, 7.8f), new Vector2(12.8f, 6.4f)
        });
        StampPoly(new[]
        {
            new Vector2(4.2f, 19.6f), new Vector2(12.1f, 9.4f), new Vector2(13.4f, 10.7f), new Vector2(5.5f, 20.9f)
        });
        StampPoly(new[] { new Vector2(6.6f, 4.8f), new Vector2(8.1f, 4.8f), new Vector2(8.1f, 6.3f), new Vector2(6.6f, 6.3f) });
        StampPoly(new[] { new Vector2(3.4f, 8.4f), new Vector2(4.9f, 8.4f), new Vector2(4.9f, 9.9f), new Vector2(3.4f, 9.9f) });
        StampPoly(new[] { new Vector2(16.1f, 16.6f), new Vector2(17.6f, 16.6f), new Vector2(17.6f, 18.1f), new Vector2(16.1f, 18.1f) });
        tex.Apply(true, false);
        skillUnlockSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        skillUnlockSprite.name = "SkillUnlockHex";
        return skillUnlockSprite;
    }

    static Sprite UnlockGradSprite()
    {
        if (unlockGradSprite != null) return unlockGradSprite;
        const int w = 48;
        const int h = 64;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        Color navy = new Color(0.024f, 0.047f, 0.086f, 1f);
        Color gold = new Color(1f, 0.922f, 0.016f, 1f);
        Color a = Color.Lerp(navy, gold, 0.18f);
        a.a = 0.96f;
        Color b = new Color(0.047f, 0.031f, 0f, 0.96f);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float u = x / (float)(w - 1);
            float v = 1f - y / (float)(h - 1);
            float t = Mathf.Clamp01(u * 0.22f + v * 0.78f);
            tex.SetPixel(x, y, Color.Lerp(a, b, t));
        }
        tex.Apply(false, false);
        unlockGradSprite = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
        unlockGradSprite.name = "UnlockGrad";
        return unlockGradSprite;
    }

    static Sprite TrialGradSprite()
    {
        if (trialGradSprite != null) return trialGradSprite;
        const int w = 48;
        const int h = 64;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        Color navy = new Color(0.016f, 0.055f, 0.086f, 1f);
        Color a = Color.Lerp(navy, Boom, 0.22f);
        a.a = 0.96f;
        Color b = new Color(0.016f, 0.039f, 0.055f, 0.96f);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float u = x / (float)(w - 1);
            float v = 1f - y / (float)(h - 1);
            float t = Mathf.Clamp01(u * 0.22f + v * 0.78f);
            tex.SetPixel(x, y, Color.Lerp(a, b, t));
        }
        tex.Apply(false, false);
        trialGradSprite = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
        trialGradSprite.name = "TrialGrad";
        return trialGradSprite;
    }

    static Sprite TrialMarkSprite()
    {
        if (trialMarkSprite != null) return trialMarkSprite;
        const int n = MarkTexSize;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Trilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        const float inset01 = 0.05f;
        var hex = MarkHexPoly(n, inset01);
        float inset = n * inset01;
        float s = (n - inset * 2f) / 34f;
        float k = n / 64f;
        float aa = n / 40f;
        Color fill = Boom;
        Color rim = new Color(0.72f, 1f, 1f, 1f);
        Color ink = new Color(0.02f, 0.07f, 0.1f, 1f);
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            var p = new Vector2(x + 0.5f, y + 0.5f);
            float edge = EdgeDist(p, hex);
            bool inside = PointInPoly(p, hex);
            float sd = inside ? -edge : edge;
            float cover = Mathf.SmoothStep(0f, 1f, (aa - sd) / (aa * 2f));
            if (cover <= 0.01f)
            {
                tex.SetPixel(x, y, Color.clear);
                continue;
            }
            float inner = inside ? edge : 0f;
            Color c = Color.Lerp(fill, rim, Mathf.Clamp01(1.2f - inner / (4f * k)) * 0.35f);
            if (inner < 2.2f * k) c = Color.Lerp(rim, c, Mathf.Clamp01(inner / (2.2f * k)));
            c.a *= cover;
            tex.SetPixel(x, y, c);
        }
        var play = new[]
        {
            new Vector2(9.2f, 6.2f), new Vector2(9.2f, 17.8f), new Vector2(19.2f, 12f)
        };
        var poly = new Vector2[play.Length];
        for (int i = 0; i < play.Length; i++)
        {
            float hx = play[i].x * 0.916f + 6f;
            float hy = play[i].y * 0.916f + 6f;
            poly[i] = new Vector2(hx * s + inset, (34f - hy) * s + inset);
        }
        float paa = n / 50f;
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            var p = new Vector2(x + 0.5f, y + 0.5f);
            float pe = EdgeDist(p, poly);
            bool pin = PointInPoly(p, poly);
            float pcover = Mathf.SmoothStep(0f, 1f, (paa - (pin ? -pe : pe)) / (paa * 2f));
            if (pcover <= 0.02f) continue;
            Color c = tex.GetPixel(x, y);
            if (c.a < 0.04f) continue;
            tex.SetPixel(x, y, Color.Lerp(c, ink, 0.92f * pcover));
        }
        tex.Apply(true, false);
        trialMarkSprite = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        trialMarkSprite.name = "TrialMarkHex";
        return trialMarkSprite;
    }

    static Sprite UnlockLockSprite()
    {
        if (unlockLockSprite != null) return unlockLockSprite;
        const int n = 192;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Trilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var px = new Color[n * n];
        Color gold = new Color(1f, 0.922f, 0.016f, 1f);
        Color ink = new Color(0.102f, 0.071f, 0f, 1f);
        void Plot(float x, float y, Color c, float a)
        {
            int ix = Mathf.RoundToInt(x);
            int iy = Mathf.RoundToInt(y);
            if ((uint)ix >= n || (uint)iy >= n || a <= 0f) return;
            int i = iy * n + ix;
            Color o = px[i];
            float na = Mathf.Clamp01(o.a + a * (1f - o.a));
            if (na <= 0.001f) return;
            px[i] = Color.Lerp(o, c, a / na);
            var p = px[i];
            p.a = na;
            px[i] = p;
        }
        void Disk(float cx, float cy, float r, Color c)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - r - 1f));
            int x1 = Mathf.Min(n - 1, Mathf.CeilToInt(cx + r + 1f));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - r - 1f));
            int y1 = Mathf.Min(n - 1, Mathf.CeilToInt(cy + r + 1f));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                float a = Mathf.Clamp01(r + n / 48f - d);
                if (a > 0f) Plot(x, y, c, a);
            }
        }
        void Stroke(float x0, float y0, float x1, float y1, float half, Color c)
        {
            float dx = x1 - x0;
            float dy = y1 - y0;
            int steps = Mathf.Max(2, Mathf.CeilToInt(Mathf.Sqrt(dx * dx + dy * dy) * 1.6f));
            for (int s = 0; s <= steps; s++)
            {
                float t = s / (float)steps;
                Disk(x0 + dx * t, y0 + dy * t, half, c);
            }
        }
        float Sx(float x) => x * (n / 24f);
        float Sy(float y) => (24f - y) * (n / 24f);
        // body
        float bx0 = Sx(4.2f), bx1 = Sx(19.8f), by0 = Sy(21.2f), by1 = Sy(11f);
        float rad = 2f * (n / 24f);
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float pxX = x + 0.5f;
            float pxY = y + 0.5f;
            float ix = Mathf.Clamp(pxX, bx0 + rad, bx1 - rad);
            float iy = Mathf.Clamp(pxY, by0 + rad, by1 - rad);
            float d = Vector2.Distance(new Vector2(pxX, pxY), new Vector2(ix, iy));
            float aa = Mathf.Clamp01(rad + n / 48f - d);
            if (aa > 0.02f) Plot(x, y, gold, aa);
        }
        // shackle
        float half = 1.1f * (n / 24f);
        Stroke(Sx(7.2f), Sy(11f), Sx(7.2f), Sy(8.2f), half, gold);
        Vector2 a0 = new Vector2(Sx(7.2f), Sy(8.2f));
        Vector2 a1 = new Vector2(Sx(16.4f), Sy(7.4f));
        Vector2 mid = (a0 + a1) * 0.5f;
        Vector2 dir = a1 - a0;
        Vector2 perp = new Vector2(-dir.y, dir.x).normalized;
        float chord = dir.magnitude;
        float r = 4.8f * (n / 24f);
        float rise = Mathf.Sqrt(Mathf.Max(0f, r * r - (chord * 0.5f) * (chord * 0.5f)));
        Vector2 c = mid + perp * rise;
        int arc = Mathf.Max(22, Mathf.RoundToInt(22f * n / 48f));
        for (int s = 0; s <= arc; s++)
        {
            float t = s / (float)arc;
            Vector2 p0 = a0 - c;
            Vector2 p1 = a1 - c;
            float ang0 = Mathf.Atan2(p0.y, p0.x);
            float ang1 = Mathf.Atan2(p1.y, p1.x);
            float dang = Mathf.DeltaAngle(ang0 * Mathf.Rad2Deg, ang1 * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            float ang = ang0 + dang * t;
            Disk(c.x + Mathf.Cos(ang) * r, c.y + Mathf.Sin(ang) * r, half, gold);
        }
        Disk(Sx(12f), Sy(16.2f), 1.5f * (n / 24f), ink);
        Stroke(Sx(12f), Sy(17.6f), Sx(12f), Sy(19.4f), 0.8f * (n / 24f), ink);
        tex.SetPixels(px);
        tex.Apply(true, false);
        unlockLockSprite = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        unlockLockSprite.name = "UnlockLock";
        return unlockLockSprite;
    }

    static Sprite GetBeamSprite()
    {
        if (beamSprite != null) return beamSprite;
        int w = 256, h = 4;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int x = 0; x < w; x++)
        {
            float t = x / (float)(w - 1);
            Color c;
            if (t < 0.33f) c = Color.Lerp(new Color(0, 0, 0, 0), Boom, t / 0.33f);
            else if (t < 0.66f) c = Color.Lerp(Boom, Cube, (t - 0.33f) / 0.33f);
            else c = Color.Lerp(Cube, Hot, (t - 0.66f) / 0.34f);
            if (t < 0.08f || t > 0.92f) c.a *= t < 0.08f ? t / 0.08f : (1f - t) / 0.08f;
            for (int y = 0; y < h; y++) tex.SetPixel(x, y, c);
        }
        tex.Apply(false, false);
        beamSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        return beamSprite;
    }

    static Sprite GetShineSprite()
    {
        if (shineSprite != null) return shineSprite;
        int w = 128, h = 256;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float u = x / (float)(w - 1);
            float band = 1f - Mathf.Abs(u - 0.5f) * 2f;
            band = Mathf.Pow(Mathf.Max(0f, band), 2.5f);
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, band * 0.5f));
        }
        tex.Apply(false, false);
        shineSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        return shineSprite;
    }

    static Texture2D GetScanTex()
    {
        if (scanTex != null) return scanTex;
        int w = 8, h = 256;
        scanTex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Point
        };
        var px = new Color[w * h];
        Color line = new Color(Boom.r, Boom.g, Boom.b, 0.06f);
        for (int y = 0; y < h; y++)
        {
            Color c = (y % 4) == 0 ? line : Color.clear;
            for (int x = 0; x < w; x++)
                px[y * w + x] = c;
        }
        scanTex.SetPixels(px);
        scanTex.Apply(false, false);
        return scanTex;
    }

    static Texture2D GetWorldTex()
    {
        if (worldTex != null) return worldTex;
        int w = 640, h = 360;
        worldTex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = y / (float)(h - 1); // 0=底 1=顶
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                Color c = v > 0.55f
                    ? Color.Lerp(new Color(0.008f, 0.016f, 0.039f), new Color(0.039f, 0.082f, 0.141f), (v - 0.55f) / 0.45f)
                    : Color.Lerp(Color.black, new Color(0.008f, 0.016f, 0.039f), v / 0.55f);

                float dx = (u - 0.5f) / 0.45f;
                float dy = (v - 1.05f) / 0.55f;
                float rad = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                c = Color.Lerp(c, new Color(0f, 0.55f, 0.65f), rad * rad * 0.28f);

                float g = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(u, v), new Vector2(0.85f, 0.2f)) / 0.5f);
                c = Color.Lerp(c, new Color(0f, 0.35f, 0.06f), g * g * 0.14f);

                float yel = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(u, v), new Vector2(0.1f, 0.3f)) / 0.42f);
                c = Color.Lerp(c, new Color(0.35f, 0.28f, 0.02f), yel * yel * 0.08f);
                px[y * w + x] = c;
            }
        }
        worldTex.SetPixels(px);
        worldTex.Apply(false, true);
        return worldTex;
    }

    static Texture2D GetArenaGridTex()
    {
        if (arenaGridTex != null) return arenaGridTex;
        int s = 256;
        arenaGridTex = new Texture2D(s, s, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Bilinear
        };
        var px = new Color[s * s];
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                bool line = (x % 32) == 0 || (y % 32) == 0;
                float cx = (x - s * 0.5f) / (s * 0.5f);
                float cy = (y - s * 0.5f) / (s * 0.5f);
                float rad = Mathf.Clamp01(1f - Mathf.Sqrt(cx * cx + cy * cy));
                px[y * s + x] = line
                    ? new Color(Boom.r, Boom.g, Boom.b, 0.22f + rad * 0.2f)
                    : new Color(0f, 0.05f, 0.08f, 0.12f + rad * 0.2f);
            }
        }
        arenaGridTex.SetPixels(px);
        arenaGridTex.Apply(false, true);
        return arenaGridTex;
    }
}

public class HtmlMissionSelectTag : MonoBehaviour { }
