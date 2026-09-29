// SPDX-License-Identifier: MIT
using System.IO;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Demo 第 1 关：黑屏欢迎 → 开始按钮 → 全屏高手演示视频，播完后进入第 2 关。
/// 不改玩法系统，只挡在进关入口上。
/// </summary>
public class Level5ExpertDemoUi : MonoBehaviour
{
    public static Level5ExpertDemoUi Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.open;

    const int CanvasSort = 32000;
    const float MasterAspect = 16f / 9f;
    const float FadeIn = 0.22f;
    const float FadeOut = 0.22f;
    const float CueInterval = 5f;
    const float CueRightPad = 50f;
    const float CueRestX = -50f;

    Canvas canvas;
    CanvasGroup group;
    CanvasGroup welcomeGroup;
    CanvasGroup titleGroup;
    CanvasGroup bodyGroup;
    CanvasGroup readyGroup;
    CanvasGroup startBtnGroup;
    CanvasGroup videoGroup;
    TextMeshProUGUI titleTmp;
    TextMeshProUGUI bodyTmp;
    TextMeshProUGUI readyTmp;
    Button startBtn;
    RawImage videoImage;
    AspectRatioFitter aspectFit;
    TextMeshProUGUI cueTmp;
    CanvasGroup cueGroup;
    RectTransform cueRt;
    Outline cueOutline;
    Image cueBorder;
    Image cueFill;
    Image cueTail;
    CanvasGroup progressGroup;
    RectTransform progressRt;
    Image progressFill;
    RectTransform progressDotRt;
    static Sprite cueRoundSprite;
    static Sprite cueTailSprite;
    static Sprite progressDotSprite;
    VideoPlayer player;
    AudioSource audioSrc;
    Level5ExpertDemoConfig config;
    bool open;
    bool ending;
    bool frozen;
    bool welcoming;
    bool startArmed;
    bool startingPlayback;
    bool videoPrepared;
    bool videoFailed;
    int cueIndex;
    int savedUpdateFlag = 1;
    bool savedListenerPause;
    bool savedNavEvents;
    Coroutine prepareCo;
    Coroutine playCo;
    float welcomeClock;

    public static bool TryBeginForCurrentLevel()
    {
        if (EndlessMode.Active)
            return false;
        if (StatusContant.levelIndex != ChapterUtil.DemoVideoLevelId)
            return false;
        Ensure().ShowInternal();
        return true;
    }

    static Level5ExpertDemoUi Ensure()
    {
        if (Instance != null)
            return Instance;
        var go = new GameObject(nameof(Level5ExpertDemoUi));
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<Level5ExpertDemoUi>();
        return Instance;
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
        if (Instance == this)
            Instance = null;
        UnhookPlayer();
        if (open)
            Unfreeze();
    }

    void Update()
    {
        if (!open || ending)
            return;
        if (welcoming && !startingPlayback)
        {
            TickWelcome();
            if (startArmed
                && (Input.GetKeyDown(KeyCode.Return)
                    || Input.GetKeyDown(KeyCode.KeypadEnter)
                    || Input.GetKeyDown(KeyCode.Space)))
                OnStartClicked();
            return;
        }
        if (welcoming || startingPlayback || player == null)
            return;
        if (!player.isPrepared)
            return;

        double t = player.time;
        TryShowCue(t);
        TickProgress(t);

        if (player.length > 0.05 && t >= player.length - 0.04)
            BeginEnding();
    }

    void TickWelcome()
    {
        welcomeClock += Time.unscaledDeltaTime;
        if (titleGroup != null && welcomeClock >= 0.12f)
            titleGroup.alpha = 1f;
        if (bodyGroup != null && welcomeClock >= 0.55f)
            bodyGroup.alpha = 1f;
        if (readyGroup != null && welcomeClock >= 1.0f)
            readyGroup.alpha = 1f;
        if (startArmed || welcomeClock < 1.45f || startBtnGroup == null)
            return;
        startBtnGroup.alpha = 1f;
        startBtnGroup.interactable = true;
        startBtnGroup.blocksRaycasts = true;
        startArmed = true;
    }

    void ShowInternal()
    {
        if (open)
            return;
        config = Level5ExpertDemoConfig.LoadOrDefault();
        if (canvas == null)
            Build();
        cueIndex = 0;
        ending = false;
        welcoming = true;
        startArmed = false;
        startingPlayback = false;
        videoPrepared = false;
        videoFailed = false;
        welcomeClock = 0f;
        if (cueGroup != null)
        {
            DOTween.Kill(cueGroup);
            cueGroup.alpha = 0f;
        }
        if (cueTmp != null)
            cueTmp.text = "";
        HideProgress(instant: true);
        ResetWelcomeVisuals();

        canvas.gameObject.SetActive(true);
        canvas.enabled = true;
        open = true;
        Freeze();
        if (HtmlStyleLevelSelect.Instance != null)
            HtmlStyleLevelSelect.Instance.HideOverlay();
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowOnly("no");
            UIManager.Instance.CollapseSettingKeyPanel(animated: false);
        }
        if (canvas != null)
        {
            canvas.gameObject.SetActive(true);
            canvas.enabled = true;
        }
        LevelScorePanel.HideForVictoryOverlay();
        Cursor.visible = true;
        if (prepareCo != null)
            StopCoroutine(prepareCo);
        if (playCo != null)
            StopCoroutine(playCo);
        prepareCo = null;
        playCo = null;
        if (titleGroup != null)
            titleGroup.alpha = 1f;
    }

    void ResetWelcomeVisuals()
    {
        if (welcomeGroup != null)
        {
            DOTween.Kill(welcomeGroup);
            welcomeGroup.alpha = 1f;
            welcomeGroup.gameObject.SetActive(true);
        }
        SetLine(titleGroup, titleTmp, "Level5_Demo_WelcomeTitle", "欢迎来到 Boom Cube", 1f);
        SetLine(bodyGroup, bodyTmp, "Level5_Demo_WelcomeBody", "带你体验一个 3D 空间的俄罗斯方块", 0f);
        SetLine(readyGroup, readyTmp, "Level5_Demo_WelcomeReady", "即将开启游戏演示与介绍", 0f);
        if (startBtnGroup != null)
        {
            DOTween.Kill(startBtnGroup);
            startBtnGroup.alpha = 0f;
            startBtnGroup.interactable = false;
            startBtnGroup.blocksRaycasts = false;
        }
        if (startBtn != null)
            GuideContinueButtonStyle.RefreshTexts(
                startBtn.transform as RectTransform,
                "Level5_Demo_Start",
                "开始");
        if (videoGroup != null)
        {
            DOTween.Kill(videoGroup);
            videoGroup.alpha = 0f;
        }
        if (videoImage != null)
            videoImage.texture = null;
    }

    void SetLine(CanvasGroup cg, TextMeshProUGUI tmp, string key, string fallback, float alpha)
    {
        if (tmp != null)
        {
            var font = LocalizationManager.GetCurrentFont()
                ?? LocalizationManager.GetChineseUiFont()
                ?? Resources.Load<TMP_FontAsset>("Fonts/AlibabaPuHuiTi-3-55-Regular SDF")
                ?? TMP_Settings.defaultFontAsset;
            if (font != null)
                tmp.font = font;
            tmp.text = Loc(key, fallback);
            tmp.color = new Color(tmp.color.r, tmp.color.g, tmp.color.b, 1f);
        }
        if (cg == null)
            return;
        DOTween.Kill(cg);
        cg.alpha = alpha;
    }

    System.Collections.IEnumerator PrepareRoutine()
    {
        string url = ResolveVideoUrl();
        if (string.IsNullOrEmpty(url) || player == null)
        {
            videoFailed = true;
            prepareCo = null;
            yield break;
        }

        AudioListener.pause = false;
        BindVideoAudio();
        player.source = VideoSource.Url;
        player.url = url;
        player.Prepare();
        while (player != null && !player.isPrepared && !videoFailed)
            yield return null;
        if (player == null || !open || ending || videoFailed)
        {
            prepareCo = null;
            yield break;
        }

        BindVideoAudio();
        ApplyAspect();
        videoPrepared = true;
        prepareCo = null;
    }

    void BindVideoAudio()
    {
        if (player == null)
            return;
        if (audioSrc == null)
        {
            audioSrc = gameObject.GetComponent<AudioSource>();
            if (audioSrc == null)
                audioSrc = gameObject.AddComponent<AudioSource>();
        }
        audioSrc.playOnAwake = false;
        audioSrc.loop = false;
        audioSrc.mute = false;
        audioSrc.volume = 1f;
        audioSrc.spatialBlend = 0f;
        audioSrc.ignoreListenerPause = true;
        audioSrc.bypassListenerEffects = true;
        audioSrc.outputAudioMixerGroup = null;

        player.audioOutputMode = VideoAudioOutputMode.AudioSource;
        if (player.controlledAudioTrackCount < 1)
            player.controlledAudioTrackCount = 1;
        player.EnableAudioTrack(0, true);
        player.SetTargetAudioSource(0, audioSrc);
    }

    void OnStartClicked()
    {
        if (!open || ending || startingPlayback || !startArmed)
            return;
        startingPlayback = true;
        startArmed = false;
        welcoming = false;
        if (startBtnGroup != null)
        {
            startBtnGroup.interactable = false;
            startBtnGroup.blocksRaycasts = false;
        }
        if (playCo != null)
            StopCoroutine(playCo);
        if (prepareCo == null && !videoPrepared && !videoFailed)
            prepareCo = StartCoroutine(PrepareRoutine());
        playCo = StartCoroutine(CoverAndPlayRoutine());
    }

    System.Collections.IEnumerator CoverAndPlayRoutine()
    {
        if (welcomeGroup != null)
        {
            DOTween.Kill(welcomeGroup);
            welcomeGroup.DOFade(0f, 0.28f).SetUpdate(true);
        }
        yield return new WaitForSecondsRealtime(0.28f);
        if (welcomeGroup != null)
            welcomeGroup.gameObject.SetActive(false);

        float wait = 0f;
        while (!videoPrepared && !videoFailed && wait < 12f)
        {
            wait += Time.unscaledDeltaTime;
            yield return null;
        }
        if (!open || ending)
            yield break;
        if (videoFailed || player == null || !player.isPrepared)
        {
            Debug.LogError("[Level5ExpertDemo] 找不到或无法播放演示视频，直接进入第 2 关");
            GoToLevel2();
            yield break;
        }

        videoImage.texture = player.texture;
        ApplyAspect();
        Cursor.visible = false;
        if (videoGroup != null)
        {
            DOTween.Kill(videoGroup);
            videoGroup.DOFade(1f, 0.35f).SetUpdate(true).SetEase(Ease.OutSine);
        }
        AudioListener.pause = false;
        BindVideoAudio();
        player.Play();
        ShowProgress();
        startingPlayback = false;
        playCo = null;
    }

    void ApplyAspect()
    {
        float aspect = MasterAspect;
        if (player != null && player.texture != null && player.texture.height > 0)
            aspect = (float)player.texture.width / player.texture.height;
        else if (player != null && player.width > 0 && player.height > 0)
            aspect = (float)player.width / player.height;
        if (aspectFit != null)
            aspectFit.aspectRatio = aspect;
    }

    void TryShowCue(double videoTime)
    {
        if (ending || config == null || config.cues == null)
            return;
        if (videoTime < 0.35)
            return;
        int index = Mathf.FloorToInt((float)(videoTime / CueInterval));
        if (index < cueIndex || index >= config.cues.Length)
            return;
        var cue = config.cues[index];
        cueIndex = index + 1;
        if (cue == null || string.IsNullOrEmpty(cue.text))
            return;
        PlayCue(cue.text, hold: false);
    }

    void PlayCue(string text, bool hold)
    {
        if (cueTmp == null)
            return;
        var font = LocalizationManager.GetCurrentFont()
            ?? LocalizationManager.GetChineseUiFont()
            ?? Resources.Load<TMP_FontAsset>("Fonts/AlibabaPuHuiTi-3-55-Regular SDF")
            ?? TMP_Settings.defaultFontAsset;
        if (font != null)
            cueTmp.font = font;
        cueTmp.text = text;
        cueTmp.ForceMeshUpdate();
        FitCueBubble();

        DOTween.Kill("Level5DemoCue");
        if (cueGroup != null)
            DOTween.Kill(cueGroup);
        if (cueRt != null)
            DOTween.Kill(cueRt);

        if (cueGroup == null)
            return;
        cueGroup.alpha = 0f;
        if (cueRt != null)
        {
            cueRt.anchoredPosition = new Vector2(CueRestX, 0f);
            cueRt.localScale = new Vector3(0.18f, 0.18f, 1f);
        }

        Sequence seq = DOTween.Sequence().SetUpdate(true).SetId("Level5DemoCue");
        seq.Append(cueGroup.DOFade(1f, 0.16f).SetEase(Ease.OutCubic));
        if (cueRt != null)
            seq.Join(cueRt.DOScale(1.12f, 0.34f).SetEase(Ease.OutBack));
        seq.Append(cueRt != null
            ? cueRt.DOScale(1f, 0.12f).SetEase(Ease.InOutSine)
            : cueGroup.DOFade(1f, 0.01f));
        if (!hold)
        {
            float stay = Mathf.Max(0.8f, CueInterval - 0.95f);
            seq.AppendInterval(stay);
            seq.Append(cueGroup.DOFade(0f, 0.22f).SetEase(Ease.InCubic));
            if (cueRt != null)
                seq.Join(cueRt.DOScale(0.2f, 0.22f).SetEase(Ease.InBack));
        }
    }

    void FitCueBubble()
    {
        if (cueRt == null || cueTmp == null)
            return;
        const float maxW = 520f;
        Vector2 pref = cueTmp.GetPreferredValues(maxW, 220f);
        float w = Mathf.Clamp(pref.x + 56f, 168f, 620f);
        float h = Mathf.Clamp(pref.y + 44f, 76f, 188f);
        cueRt.sizeDelta = new Vector2(w, h);
    }

    void OnLoopPoint(VideoPlayer vp)
    {
        BeginEnding();
    }

    void BeginEnding()
    {
        if (!open || ending)
            return;
        ending = true;
        HideProgress(instant: false);
        PlayCue(Loc("Level5_Demo_YourTurn", "现在，轮到你了"), hold: true);
        float hold = config != null ? Mathf.Max(0.6f, config.endHoldSeconds) : 1.5f;
        DOVirtual.DelayedCall(hold, GoToLevel2, false).SetUpdate(true).SetId("Level5DemoEnd");
    }

    void GoToLevel2()
    {
        if (prepareCo != null)
        {
            StopCoroutine(prepareCo);
            prepareCo = null;
        }
        if (playCo != null)
        {
            StopCoroutine(playCo);
            playCo = null;
        }
        DOTween.Kill("Level5DemoEnd");
        DOTween.Kill("Level5DemoCue");
        StopPlayback();
        HideOverlay();
        Unfreeze();
        StartLevel2();
    }

    void StopPlayback()
    {
        UnhookPlayer();
        if (player != null && player.isPlaying)
            player.Stop();
        if (videoImage != null)
            videoImage.texture = null;
    }

    void HideOverlay()
    {
        open = false;
        ending = false;
        welcoming = false;
        startArmed = false;
        startingPlayback = false;
        if (group != null)
            DOTween.Kill(group);
        if (welcomeGroup != null)
            DOTween.Kill(welcomeGroup);
        if (videoGroup != null)
            DOTween.Kill(videoGroup);
        HideProgress(instant: true);
        if (canvas != null)
            canvas.gameObject.SetActive(false);
    }

    void StartLevel2()
    {
        SaveManager.UpdateLevelData(ChapterUtil.DemoVideoLevelId, 10f, 3, 20f, recordClearTime: false);
        StatusContant.levelIndex = ChapterUtil.TeachMoveLevelId;
        StatusContant.FILDTYPE = 1;
        LevelConfig cfg = LevelConfigLoader.Instance != null
            ? LevelConfigLoader.Instance.GetLevel(ChapterUtil.TeachMoveLevelId)
            : null;
        if (cfg != null)
        {
            StatusContant.levelConfig = cfg;
            if (cfg.difficultyObject?.paramsData?.colorTypes != null)
                StatusContant.colorTypes = GameUtils.ConvertTypes(cfg.difficultyObject.paramsData.colorTypes);
        }
        if (LevelDataGenerator.LevelGenerators != null && LevelDataGenerator.LevelGenerators.Length > 0)
        {
            int slot = GameConfig.GetLevelScriptSlot(ChapterUtil.TeachMoveLevelId);
            if (slot >= 0 && slot < LevelDataGenerator.LevelGenerators.Length)
                LevelDataGenerator.LevelGenerators[slot]();
        }

        StatusContant.cubeColor = GameUtils.UnifiedBlockColor;
        StatusContant.isToFuck = 1;
        StatusContant.isAutogenerate = 0;
        StatusContant.UPDATEFLAG = 1;
        StatusContant.FLAG = 1;
        StatusContant.GAMESTATUS = 1;
        StatusContant.moveType = 1;
        SkillLoadout.Clear();
        Score2Manager.Instance?.resetScore();
        AchievementManager.Instance?.ResetPerGameAchievements();
        InputStatus.SetAll(true);
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        Cursor.visible = true;

        var pc = LevelManager.Instance != null
            ? LevelManager.Instance.playerController
            : PlayerController.Instance;
        GameUtils.ResetPlayColorsForNewGame(pc);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowOnly("no");
            UIManager.Instance.PrepareSettingPanelForGameplay();
            UIManager.Instance.CollapseSettingKeyPanel(animated: false);
        }
        if (LevelManager.Instance != null)
            LevelManager.Instance.LoadLevel(ChapterUtil.TeachMoveLevelId);
        LevelScorePanel.ShowForGameplay();
        HousePanelClearPressure.NotifyGameplayStarted();
        PhotoCycleHouseSync.NotifyGameplayStarted();
        if (PowerUI.Instance != null)
        {
            PowerUI.Instance.reset();
            PowerUI.Instance.gameObject.SetActive(true);
        }
    }

    void Freeze()
    {
        if (frozen)
            return;
        frozen = true;
        savedUpdateFlag = StatusContant.UPDATEFLAG;
        savedListenerPause = AudioListener.pause;
        savedNavEvents = EventSystem.current != null && EventSystem.current.sendNavigationEvents;
        StatusContant.UPDATEFLAG = 2;
        AudioListener.pause = false;
        if (EventSystem.current != null)
            EventSystem.current.sendNavigationEvents = false;
        InputStatus.SetAll(false);
        try
        {
            if (MusicManager.Instance != null && MusicManager.Instance.musicMain != null)
                MusicManager.Instance.musicMain.PauseGame();
        }
        catch { /* ignore */ }
        FakeLoadingBarManager.SetMenuPaused(true);
        LevelStartCountdown.SetMenuPaused(true);
    }

    void Unfreeze()
    {
        if (!frozen)
            return;
        frozen = false;
        StatusContant.UPDATEFLAG = savedUpdateFlag == 2 ? 1 : savedUpdateFlag;
        AudioListener.pause = savedListenerPause;
        if (EventSystem.current != null)
            EventSystem.current.sendNavigationEvents = savedNavEvents;
        try
        {
            if (MusicManager.Instance != null && MusicManager.Instance.musicMain != null)
                MusicManager.Instance.musicMain.ResumeGame();
        }
        catch { /* ignore */ }
        FakeLoadingBarManager.SetMenuPaused(false);
        LevelStartCountdown.SetMenuPaused(false);
    }

    void Build()
    {
        var root = new GameObject("Level5ExpertDemoCanvasKeepAlive", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = CanvasSort;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();
        group = root.AddComponent<CanvasGroup>();
        group.blocksRaycasts = true;
        group.interactable = true;
        Stretch(root.GetComponent<RectTransform>());

        var dim = Img(root.transform, "Letterbox", Color.black);
        dim.raycastTarget = true;
        Stretch(dim.rectTransform);

        var videoGo = new GameObject("Video", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(AspectRatioFitter), typeof(CanvasGroup));
        videoGo.transform.SetParent(root.transform, false);
        var videoRt = videoGo.GetComponent<RectTransform>();
        Stretch(videoRt);
        videoImage = videoGo.GetComponent<RawImage>();
        videoImage.color = Color.white;
        videoImage.raycastTarget = false;
        aspectFit = videoGo.GetComponent<AspectRatioFitter>();
        aspectFit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        aspectFit.aspectRatio = MasterAspect;
        videoGroup = videoGo.GetComponent<CanvasGroup>();
        videoGroup.alpha = 0f;
        videoGroup.blocksRaycasts = false;

        var welcomeGo = new GameObject("Welcome", typeof(RectTransform), typeof(CanvasGroup));
        welcomeGo.transform.SetParent(root.transform, false);
        Stretch(welcomeGo.GetComponent<RectTransform>());
        welcomeGroup = welcomeGo.GetComponent<CanvasGroup>();
        welcomeGroup.alpha = 1f;
        welcomeGroup.blocksRaycasts = true;
        welcomeGroup.interactable = true;

        titleTmp = Tmp(welcomeGo.transform, "Title", 52f, Color.white);
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.enableWordWrapping = true;
        var titleRt = titleTmp.rectTransform;
        titleRt.anchorMin = titleRt.anchorMax = titleRt.pivot = new Vector2(0.5f, 0.5f);
        titleRt.anchoredPosition = new Vector2(0f, 88f);
        titleRt.sizeDelta = new Vector2(1200f, 72f);
        titleGroup = titleTmp.gameObject.AddComponent<CanvasGroup>();
        titleGroup.alpha = 1f;

        bodyTmp = Tmp(welcomeGo.transform, "Body", 30f, new Color(0.92f, 0.95f, 1f, 0.92f));
        bodyTmp.alignment = TextAlignmentOptions.Center;
        bodyTmp.enableWordWrapping = true;
        bodyTmp.fontStyle = FontStyles.Normal;
        var bodyRt = bodyTmp.rectTransform;
        bodyRt.anchorMin = bodyRt.anchorMax = bodyRt.pivot = new Vector2(0.5f, 0.5f);
        bodyRt.anchoredPosition = new Vector2(0f, 18f);
        bodyRt.sizeDelta = new Vector2(1200f, 48f);
        bodyGroup = bodyTmp.gameObject.AddComponent<CanvasGroup>();
        bodyGroup.alpha = 0f;

        readyTmp = Tmp(welcomeGo.transform, "Ready", 26f, new Color(0.78f, 0.86f, 0.94f, 0.88f));
        readyTmp.alignment = TextAlignmentOptions.Center;
        readyTmp.enableWordWrapping = true;
        readyTmp.fontStyle = FontStyles.Normal;
        var readyRt = readyTmp.rectTransform;
        readyRt.anchorMin = readyRt.anchorMax = readyRt.pivot = new Vector2(0.5f, 0.5f);
        readyRt.anchoredPosition = new Vector2(0f, -36f);
        readyRt.sizeDelta = new Vector2(1200f, 40f);
        readyGroup = readyTmp.gameObject.AddComponent<CanvasGroup>();
        readyGroup.alpha = 0f;

        var btnGo = new GameObject("StartButton", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(welcomeGo.transform, false);
        var btnRt = btnGo.GetComponent<RectTransform>();
        btnRt.anchorMin = btnRt.anchorMax = btnRt.pivot = new Vector2(0.5f, 0.5f);
        btnRt.anchoredPosition = new Vector2(0f, -128f);
        startBtnGroup = btnGo.GetComponent<CanvasGroup>();
        startBtn = btnGo.GetComponent<Button>();
        GuideContinueButtonStyle.ApplyChrome(btnRt, 240f, "Level5_Demo_Start", "开始");
        startBtn.onClick.RemoveAllListeners();
        startBtn.onClick.AddListener(OnStartClicked);
        startBtnGroup.alpha = 0f;
        startBtnGroup.interactable = false;
        startBtnGroup.blocksRaycasts = false;

        var bubbleGo = new GameObject("CueBubble", typeof(RectTransform), typeof(CanvasGroup));
        bubbleGo.transform.SetParent(root.transform, false);
        cueRt = bubbleGo.GetComponent<RectTransform>();
        cueRt.anchorMin = cueRt.anchorMax = new Vector2(1f, 0.5f);
        cueRt.pivot = new Vector2(1f, 0.5f);
        cueRt.anchoredPosition = new Vector2(CueRestX, 0f);
        cueRt.sizeDelta = new Vector2(280f, 88f);
        cueGroup = bubbleGo.GetComponent<CanvasGroup>();
        cueGroup.alpha = 0f;
        cueGroup.blocksRaycasts = false;

        Sprite round = CueRoundSprite();
        cueBorder = Img(bubbleGo.transform, "Border", new Color(0.35f, 0.98f, 1f, 0.95f));
        cueBorder.sprite = round;
        cueBorder.type = Image.Type.Sliced;
        cueBorder.pixelsPerUnitMultiplier = 1.05f;
        cueBorder.raycastTarget = false;
        Stretch(cueBorder.rectTransform);

        cueFill = Img(bubbleGo.transform, "Fill", new Color(0.03f, 0.07f, 0.12f, 0.88f));
        cueFill.sprite = round;
        cueFill.type = Image.Type.Sliced;
        cueFill.pixelsPerUnitMultiplier = 1.15f;
        cueFill.raycastTarget = false;
        var fillRt = cueFill.rectTransform;
        Stretch(fillRt);
        fillRt.offsetMin = new Vector2(3.5f, 3.5f);
        fillRt.offsetMax = new Vector2(-3.5f, -3.5f);

        cueTail = Img(bubbleGo.transform, "Tail", new Color(0.35f, 0.98f, 1f, 0.95f));
        cueTail.sprite = CueTailSprite();
        cueTail.type = Image.Type.Simple;
        cueTail.preserveAspect = true;
        cueTail.raycastTarget = false;
        var tailRt = cueTail.rectTransform;
        tailRt.anchorMin = tailRt.anchorMax = new Vector2(1f, 0.5f);
        tailRt.pivot = new Vector2(0f, 0.5f);
        tailRt.sizeDelta = new Vector2(18f, 22f);
        tailRt.anchoredPosition = new Vector2(-2f, 0f);

        var tailInner = Img(cueTail.transform, "TailInner", new Color(0.03f, 0.07f, 0.12f, 0.88f));
        tailInner.sprite = CueTailSprite();
        tailInner.type = Image.Type.Simple;
        tailInner.preserveAspect = true;
        tailInner.raycastTarget = false;
        var tiRt = tailInner.rectTransform;
        Stretch(tiRt);
        tiRt.offsetMin = new Vector2(3f, 4f);
        tiRt.offsetMax = new Vector2(-1f, -4f);

        cueTmp = Tmp(bubbleGo.transform, "Cue", 42f, new Color(0.92f, 0.99f, 1f, 1f));
        cueTmp.alignment = TextAlignmentOptions.MidlineRight;
        cueTmp.enableWordWrapping = true;
        cueTmp.overflowMode = TextOverflowModes.Overflow;
        cueTmp.fontStyle = FontStyles.Bold;
        var textRt = cueTmp.rectTransform;
        Stretch(textRt);
        textRt.offsetMin = new Vector2(22f, 14f);
        textRt.offsetMax = new Vector2(-22f, -14f);
        cueOutline = cueTmp.gameObject.AddComponent<Outline>();
        cueOutline.effectColor = new Color(0f, 0f, 0f, 0.7f);
        cueOutline.effectDistance = new Vector2(1.4f, -1.4f);

        BuildProgressBar(root.transform);

        audioSrc = gameObject.GetComponent<AudioSource>();
        if (audioSrc == null)
            audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.playOnAwake = false;
        audioSrc.spatialBlend = 0f;
        audioSrc.loop = false;
        audioSrc.mute = false;
        audioSrc.volume = 1f;
        audioSrc.ignoreListenerPause = true;
        audioSrc.bypassListenerEffects = true;
        audioSrc.outputAudioMixerGroup = null;

        player = gameObject.GetComponent<VideoPlayer>();
        if (player == null)
            player = gameObject.AddComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.isLooping = false;
        player.skipOnDrop = true;
        player.waitForFirstFrame = true;
        player.renderMode = VideoRenderMode.APIOnly;
        player.audioOutputMode = VideoAudioOutputMode.AudioSource;
        player.controlledAudioTrackCount = 1;
        player.EnableAudioTrack(0, true);
        player.SetTargetAudioSource(0, audioSrc);
        player.loopPointReached -= OnLoopPoint;
        player.loopPointReached += OnLoopPoint;
        player.errorReceived -= OnVideoError;
        player.errorReceived += OnVideoError;
    }

    void UnhookPlayer()
    {
        if (player == null)
            return;
        player.loopPointReached -= OnLoopPoint;
        player.errorReceived -= OnVideoError;
    }

    void OnVideoError(VideoPlayer vp, string message)
    {
        Debug.LogError("[Level5ExpertDemo] 视频错误: " + message);
        videoFailed = true;
        if (open && !ending && !welcoming && !startingPlayback)
            GoToLevel2();
    }

    string ResolveVideoUrl()
    {
        string fileName = config != null && !string.IsNullOrEmpty(config.videoFileName)
            ? config.videoFileName
            : Level5ExpertDemoConfig.DefaultVideoFile;
        string src = Path.Combine(Application.streamingAssetsPath, fileName);
        if (!File.Exists(src))
        {
            string alt = Path.Combine(Application.dataPath, "StreamingAssets", fileName);
            if (File.Exists(alt))
                src = alt;
            else
                return null;
        }
        string n = src.Replace("\\", "/");
        if (n.Length >= 2 && n[1] == ':')
            return "file:///" + n;
        return n;
    }

    static Sprite CueRoundSprite()
    {
        if (cueRoundSprite != null)
            return cueRoundSprite;
        const int size = 64;
        const int radius = 26;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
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
                    a = d <= r - 0.6f
                        ? (byte)255
                        : d >= r + 0.6f
                            ? (byte)0
                            : (byte)Mathf.Clamp(Mathf.RoundToInt((r + 0.6f - d) / 1.2f * 255f), 0, 255);
                }
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        cueRoundSprite = Sprite.Create(
            tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        cueRoundSprite.name = "Level5DemoBubbleRound";
        return cueRoundSprite;
    }

    static Sprite CueTailSprite()
    {
        if (cueTailSprite != null)
            return cueTailSprite;
        const int w = 32;
        const int h = 32;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float v = (y + 0.5f) / h;
                float t = 1f - u;
                float half = 0.5f * t;
                bool inside = Mathf.Abs(v - 0.5f) <= half + 0.02f && u <= 1f;
                px[y * w + x] = inside
                    ? new Color32(255, 255, 255, 255)
                    : new Color32(255, 255, 255, 0);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        cueTailSprite = Sprite.Create(
            tex, new Rect(0, 0, w, h), new Vector2(0f, 0.5f), 100f);
        cueTailSprite.name = "Level5DemoBubbleTail";
        return cueTailSprite;
    }

    void BuildProgressBar(Transform parent)
    {
        var go = new GameObject("Progress", typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(parent, false);
        progressRt = go.GetComponent<RectTransform>();
        progressRt.anchorMin = new Vector2(0.125f, 0f);
        progressRt.anchorMax = new Vector2(0.875f, 0f);
        progressRt.pivot = new Vector2(0.5f, 0f);
        progressRt.anchoredPosition = new Vector2(0f, 25f);
        progressRt.sizeDelta = new Vector2(0f, 3.5f);
        progressGroup = go.GetComponent<CanvasGroup>();
        progressGroup.alpha = 0f;
        progressGroup.blocksRaycasts = false;
        progressGroup.interactable = false;

        var track = Img(go.transform, "Track", new Color(0.06f, 0.07f, 0.09f, 0.55f));
        Stretch(track.rectTransform);

        progressFill = Img(go.transform, "Fill", new Color(0.22f, 0.96f, 1f, 0.95f));
        var fillRt = progressFill.rectTransform;
        fillRt.anchorMin = new Vector2(0f, 0f);
        fillRt.anchorMax = new Vector2(0f, 1f);
        fillRt.pivot = new Vector2(0f, 0.5f);
        fillRt.anchoredPosition = Vector2.zero;
        fillRt.sizeDelta = new Vector2(0f, 0f);

        var dot = Img(go.transform, "Dot", new Color(0.55f, 0.99f, 1f, 1f));
        dot.sprite = ProgressDotSprite();
        dot.type = Image.Type.Simple;
        dot.preserveAspect = true;
        progressDotRt = dot.rectTransform;
        progressDotRt.anchorMin = progressDotRt.anchorMax = new Vector2(0f, 0.5f);
        progressDotRt.pivot = new Vector2(0.5f, 0.5f);
        progressDotRt.sizeDelta = new Vector2(8f, 8f);
        progressDotRt.anchoredPosition = Vector2.zero;
    }

    void ShowProgress()
    {
        if (progressGroup == null)
            return;
        TickProgress(0);
        DOTween.Kill(progressGroup);
        progressGroup.alpha = 0f;
        progressGroup.DOFade(1f, 0.28f).SetUpdate(true).SetEase(Ease.OutSine);
    }

    void HideProgress(bool instant)
    {
        if (progressGroup == null)
            return;
        DOTween.Kill(progressGroup);
        if (instant)
        {
            progressGroup.alpha = 0f;
            return;
        }
        progressGroup.DOFade(0f, 0.18f).SetUpdate(true).SetEase(Ease.InSine);
    }

    void TickProgress(double videoTime)
    {
        if (progressFill == null || progressRt == null || player == null)
            return;
        double len = player.length;
        float t = 0f;
        if (len > 0.05)
            t = Mathf.Clamp01((float)(videoTime / len));
        float w = progressRt.rect.width;
        if (progressFill != null)
        {
            var fillRt = progressFill.rectTransform;
            fillRt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, t * Mathf.Max(0f, w));
        }
        if (progressDotRt != null)
            progressDotRt.anchoredPosition = new Vector2(t * Mathf.Max(0f, w), 0f);
    }

    static Sprite ProgressDotSprite()
    {
        if (progressDotSprite != null)
            return progressDotSprite;
        const int size = 32;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var px = new Color32[size * size];
        float cx = (size - 1) * 0.5f;
        float r = size * 0.5f - 0.6f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cx) * (y - cx));
                byte a = d <= r - 0.6f
                    ? (byte)255
                    : d >= r + 0.6f
                        ? (byte)0
                        : (byte)Mathf.Clamp(Mathf.RoundToInt((r + 0.6f - d) / 1.2f * 255f), 0, 255);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        progressDotSprite = Sprite.Create(
            tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect);
        progressDotSprite.name = "Level5DemoProgressDot";
        return progressDotSprite;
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

    static TextMeshProUGUI Tmp(Transform parent, string name, float size, Color c)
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
        var font = LocalizationManager.GetCurrentFont()
            ?? LocalizationManager.GetChineseUiFont()
            ?? TMP_Settings.defaultFontAsset;
        if (font != null)
            tmp.font = font;
        return tmp;
    }

    static string Loc(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        return string.IsNullOrEmpty(t) || t == key ? fallback : t;
    }
}
