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
    const float CueRightPad = 50f;
    const float CueRestX = -50f;
    const float CuePadX = 40f;
    const float CuePadY = 26f;
    const float ProgressBarBottom = 25f;
    const float ProgressBarHeight = 3.5f;
    const float ProgressBgAbove = 100f;
    const float SkipBtnW = 180f;
    const float SkipBtnH = 40f;
    static readonly Color[] CueFillColors =
    {
        new Color(0.04f, 0.18f, 0.24f, 0.92f),
        new Color(0.20f, 0.07f, 0.30f, 0.92f),
        new Color(0.30f, 0.12f, 0.04f, 0.92f)
    };
    static readonly Color[] CueBorderColors =
    {
        new Color(0.35f, 0.98f, 1f, 0.95f),
        new Color(0.94f, 0.52f, 1f, 0.95f),
        new Color(1f, 0.72f, 0.28f, 0.95f)
    };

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
    Image cueTailInner;
    CanvasGroup progressGroup;
    RectTransform progressRt;
    Image progressFill;
    RectTransform progressDotRt;
    CanvasGroup skipBtnGroup;
    Button skipBtn;
    TextMeshProUGUI skipTmp;
    CanvasGroup endGroup;
    TextMeshProUGUI endTmp;
    CanvasGroup endBtnGroup;
    Button endBtn;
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
    bool endArmed;
    bool startingPlayback;
    bool videoPrepared;
    bool videoFailed;
    bool skipped;
    bool demoEndSent;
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
        if (!open)
            return;
        if (ending)
        {
            if (endArmed
                && (Input.GetKeyDown(KeyCode.Return)
                    || Input.GetKeyDown(KeyCode.KeypadEnter)
                    || Input.GetKeyDown(KeyCode.Space)))
                OnEndConfirmClicked();
            return;
        }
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
        cueIndex = -1;
        ending = false;
        welcoming = true;
        startArmed = false;
        endArmed = false;
        startingPlayback = false;
        videoPrepared = false;
        videoFailed = false;
        skipped = false;
        demoEndSent = false;
        welcomeClock = 0f;
        if (cueGroup != null)
        {
            DOTween.Kill(cueGroup);
            cueGroup.alpha = 0f;
        }
        if (cueTmp != null)
            cueTmp.text = "";
        HideProgress(instant: true);
        HideEndPrompt(instant: true);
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
        AnalyticsManager.Instance?.NotifyLevelStart();
        AnalyticsManager.Instance?.NotifyDemoOpen();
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
        AnalyticsManager.Instance?.NotifyDemoStart();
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
            TrackDemoEnd("fail");
            GoToLevel2();
            yield break;
        }

        videoImage.texture = player.texture;
        ApplyAspect();
        if (videoGroup != null)
        {
            DOTween.Kill(videoGroup);
            videoGroup.DOFade(1f, 0.35f).SetUpdate(true).SetEase(Ease.OutSine);
        }
        AudioListener.pause = false;
        BindVideoAudio();
        player.Play();
        Cursor.visible = true;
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
        int index = -1;
        for (int i = 0; i < config.cues.Length; i++)
        {
            var c = config.cues[i];
            if (c == null)
                continue;
            if (videoTime + 0.001 >= c.time)
                index = i;
        }
        if (index < 0 || index == cueIndex)
            return;
        var cue = config.cues[index];
        if (cue == null || string.IsNullOrEmpty(cue.text))
            return;
        cueIndex = index;
        string key = "Level5_Demo_CueStage" + (index + 1);
        PlayCue(Loc(key, cue.text), hold: true, colorIndex: index);
    }

    void PlayCue(string text, bool hold, int colorIndex = 0)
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

        bool first = cueGroup.alpha < 0.4f;
        ApplyCueColors(colorIndex, first);
        if (cueRt != null)
            cueRt.anchoredPosition = new Vector2(CueRestX, 0f);

        Sequence seq = DOTween.Sequence().SetUpdate(true).SetId("Level5DemoCue");
        if (first)
        {
            cueGroup.alpha = 0f;
            if (cueRt != null)
                cueRt.localScale = new Vector3(0.18f, 0.18f, 1f);
            seq.Append(cueGroup.DOFade(1f, 0.16f).SetEase(Ease.OutCubic));
            if (cueRt != null)
                seq.Join(cueRt.DOScale(1.12f, 0.34f).SetEase(Ease.OutBack));
            seq.Append(cueRt != null
                ? cueRt.DOScale(1f, 0.12f).SetEase(Ease.InOutSine)
                : cueGroup.DOFade(1f, 0.01f));
        }
        else
        {
            cueGroup.alpha = 1f;
            if (cueRt != null)
            {
                cueRt.localScale = Vector3.one;
                seq.Append(cueRt.DOScale(1.08f, 0.14f).SetEase(Ease.OutBack));
                seq.Append(cueRt.DOScale(1f, 0.12f).SetEase(Ease.InOutSine));
            }
        }
        if (!hold)
        {
            seq.AppendInterval(1.6f);
            seq.Append(cueGroup.DOFade(0f, 0.22f).SetEase(Ease.InCubic));
            if (cueRt != null)
                seq.Join(cueRt.DOScale(0.2f, 0.22f).SetEase(Ease.InBack));
        }
    }

    void ApplyCueColors(int colorIndex, bool instant)
    {
        int i = Mathf.Clamp(colorIndex, 0, CueFillColors.Length - 1);
        Color fill = CueFillColors[i];
        Color border = CueBorderColors[i];
        const float d = 0.22f;
        TweenColor(cueFill, fill, instant, d);
        TweenColor(cueBorder, border, instant, d);
        TweenColor(cueTail, border, instant, d);
        TweenColor(cueTailInner, fill, instant, d);
    }

    static void TweenColor(Image img, Color col, bool instant, float dur)
    {
        if (img == null)
            return;
        DOTween.Kill(img);
        if (instant)
            img.color = col;
        else
            img.DOColor(col, dur).SetEase(Ease.OutSine).SetUpdate(true);
    }

    void FitCueBubble()
    {
        if (cueRt == null || cueTmp == null)
            return;
        const float maxBubbleW = 720f;
        float maxTextW = maxBubbleW - CuePadX * 2f;
        Vector2 pref = cueTmp.GetPreferredValues(maxTextW, 240f);
        float w = Mathf.Clamp(pref.x + CuePadX * 2f, 200f, maxBubbleW);
        float h = Mathf.Clamp(pref.y + CuePadY * 2f, 92f, 240f);
        cueRt.sizeDelta = new Vector2(w, h);
        var textRt = cueTmp.rectTransform;
        Stretch(textRt);
        textRt.offsetMin = new Vector2(CuePadX, CuePadY);
        textRt.offsetMax = new Vector2(-CuePadX, -CuePadY);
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
        TrackDemoEnd(skipped ? "skip" : "complete");
        if (player != null && player.isPlaying)
            player.Pause();
        HideProgress(instant: false);
        ShowEndPrompt();
    }

    void ShowEndPrompt()
    {
        Cursor.visible = true;
        if (endGroup == null)
        {
            GoToLevel2();
            return;
        }
        if (endTmp != null)
            SetLine(null, endTmp, "Level5_Demo_ReadyChallenge", "准备好开始挑战 Boom Cube 吧", 1f);
        if (endBtn != null)
            GuideContinueButtonStyle.RefreshTexts(
                endBtn.transform as RectTransform,
                "Level5_Demo_Confirm",
                "确认");
        endGroup.gameObject.SetActive(true);
        endGroup.transform.SetAsLastSibling();
        DOTween.Kill(endGroup);
        endGroup.alpha = 0f;
        endGroup.blocksRaycasts = true;
        endGroup.interactable = true;
        if (endBtnGroup != null)
        {
            DOTween.Kill(endBtnGroup);
            endBtnGroup.alpha = 0f;
            endBtnGroup.interactable = false;
            endBtnGroup.blocksRaycasts = false;
        }
        endArmed = false;
        Sequence seq = DOTween.Sequence().SetUpdate(true).SetId("Level5DemoEnd");
        seq.Append(endGroup.DOFade(1f, 0.28f).SetEase(Ease.OutSine));
        if (endTmp != null)
            endTmp.color = new Color(endTmp.color.r, endTmp.color.g, endTmp.color.b, 1f);
        if (endBtnGroup != null)
            seq.Append(endBtnGroup.DOFade(1f, 0.18f).SetEase(Ease.OutSine));
        seq.OnComplete(() =>
        {
            endArmed = true;
            if (endBtnGroup != null)
            {
                endBtnGroup.interactable = true;
                endBtnGroup.blocksRaycasts = true;
            }
        });
    }

    void HideEndPrompt(bool instant)
    {
        endArmed = false;
        if (endGroup == null)
            return;
        DOTween.Kill(endGroup);
        DOTween.Kill("Level5DemoEnd");
        if (endBtnGroup != null)
        {
            DOTween.Kill(endBtnGroup);
            endBtnGroup.interactable = false;
            endBtnGroup.blocksRaycasts = false;
            endBtnGroup.alpha = 0f;
        }
        if (instant)
        {
            endGroup.alpha = 0f;
            endGroup.blocksRaycasts = false;
            endGroup.interactable = false;
            endGroup.gameObject.SetActive(false);
            return;
        }
        endGroup.DOFade(0f, 0.18f).SetUpdate(true).OnComplete(() =>
        {
            if (endGroup != null)
                endGroup.gameObject.SetActive(false);
        });
    }

    void OnEndConfirmClicked()
    {
        if (!open || !ending || !endArmed)
            return;
        endArmed = false;
        if (endBtnGroup != null)
        {
            endBtnGroup.interactable = false;
            endBtnGroup.blocksRaycasts = false;
        }
        AnalyticsManager.Instance?.NotifyDemoConfirm(skipped ? "skip" : "complete");
        GoToLevel2();
    }

    void GoToLevel2()
    {
        TrackDemoEnd("fail");
        AnalyticsManager.Instance?.NotifyLevelComplete();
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
        HideEndPrompt(instant: true);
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
        cueBorder = Img(bubbleGo.transform, "Border", CueBorderColors[0]);
        cueBorder.sprite = round;
        cueBorder.type = Image.Type.Sliced;
        cueBorder.pixelsPerUnitMultiplier = 1.05f;
        cueBorder.raycastTarget = false;
        Stretch(cueBorder.rectTransform);

        cueFill = Img(bubbleGo.transform, "Fill", CueFillColors[0]);
        cueFill.sprite = round;
        cueFill.type = Image.Type.Sliced;
        cueFill.pixelsPerUnitMultiplier = 1.15f;
        cueFill.raycastTarget = false;
        var fillRt = cueFill.rectTransform;
        Stretch(fillRt);
        fillRt.offsetMin = new Vector2(3.5f, 3.5f);
        fillRt.offsetMax = new Vector2(-3.5f, -3.5f);

        cueTail = Img(bubbleGo.transform, "Tail", CueBorderColors[0]);
        cueTail.sprite = CueTailSprite();
        cueTail.type = Image.Type.Simple;
        cueTail.preserveAspect = true;
        cueTail.raycastTarget = false;
        var tailRt = cueTail.rectTransform;
        tailRt.anchorMin = tailRt.anchorMax = new Vector2(1f, 0.5f);
        tailRt.pivot = new Vector2(0f, 0.5f);
        tailRt.sizeDelta = new Vector2(18f, 22f);
        tailRt.anchoredPosition = new Vector2(-2f, 0f);

        cueTailInner = Img(cueTail.transform, "TailInner", CueFillColors[0]);
        cueTailInner.sprite = CueTailSprite();
        cueTailInner.type = Image.Type.Simple;
        cueTailInner.preserveAspect = true;
        cueTailInner.raycastTarget = false;
        var tiRt = cueTailInner.rectTransform;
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
        textRt.offsetMin = new Vector2(CuePadX, CuePadY);
        textRt.offsetMax = new Vector2(-CuePadX, -CuePadY);
        cueOutline = cueTmp.gameObject.AddComponent<Outline>();
        cueOutline.effectColor = new Color(0f, 0f, 0f, 0.7f);
        cueOutline.effectDistance = new Vector2(1.4f, -1.4f);

        BuildProgressBar(root.transform);
        BuildEndPrompt(root.transform);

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
        {
            TrackDemoEnd("fail");
            GoToLevel2();
        }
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
        var plate = new GameObject("ProgressPlate", typeof(RectTransform), typeof(CanvasGroup));
        plate.transform.SetParent(parent, false);
        var plateRt = plate.GetComponent<RectTransform>();
        plateRt.anchorMin = new Vector2(0f, 0f);
        plateRt.anchorMax = new Vector2(1f, 0f);
        plateRt.pivot = new Vector2(0.5f, 0f);
        plateRt.anchoredPosition = Vector2.zero;
        plateRt.sizeDelta = new Vector2(0f, ProgressBarBottom + ProgressBarHeight + ProgressBgAbove);
        progressGroup = plate.GetComponent<CanvasGroup>();
        progressGroup.alpha = 0f;
        progressGroup.blocksRaycasts = false;
        progressGroup.interactable = false;

        var dim = Img(plate.transform, "Dim", new Color(0.15f, 0.72f, 1f, 0.92f));
        Stretch(dim.rectTransform);

        var go = new GameObject("Progress", typeof(RectTransform));
        go.transform.SetParent(plate.transform, false);
        progressRt = go.GetComponent<RectTransform>();
        progressRt.anchorMin = new Vector2(0.125f, 0f);
        progressRt.anchorMax = new Vector2(0.875f, 0f);
        progressRt.pivot = new Vector2(0.5f, 0f);
        progressRt.anchoredPosition = new Vector2(0f, ProgressBarBottom);
        progressRt.sizeDelta = new Vector2(0f, ProgressBarHeight);

        var track = Img(go.transform, "Track", new Color(0f, 0f, 0f, 0.18f));
        Stretch(track.rectTransform);

        progressFill = Img(go.transform, "Fill", Color.black);
        var fillRt = progressFill.rectTransform;
        fillRt.anchorMin = new Vector2(0f, 0f);
        fillRt.anchorMax = new Vector2(0f, 1f);
        fillRt.pivot = new Vector2(0f, 0.5f);
        fillRt.anchoredPosition = Vector2.zero;
        fillRt.sizeDelta = new Vector2(0f, 0f);

        var dot = Img(go.transform, "Dot", Color.black);
        dot.sprite = ProgressDotSprite();
        dot.type = Image.Type.Simple;
        dot.preserveAspect = true;
        progressDotRt = dot.rectTransform;
        progressDotRt.anchorMin = progressDotRt.anchorMax = new Vector2(0f, 0.5f);
        progressDotRt.pivot = new Vector2(0.5f, 0.5f);
        progressDotRt.sizeDelta = new Vector2(8f, 8f);
        progressDotRt.anchoredPosition = Vector2.zero;

        float barTop = ProgressBarBottom + ProgressBarHeight;
        float plateTop = ProgressBarBottom + ProgressBarHeight + ProgressBgAbove;
        float skipY = (barTop + plateTop) * 0.5f;
        var skipGo = new GameObject("SkipButton", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button));
        skipGo.transform.SetParent(plate.transform, false);
        var skipRt = skipGo.GetComponent<RectTransform>();
        skipRt.anchorMin = skipRt.anchorMax = new Vector2(0.5f, 0f);
        skipRt.pivot = new Vector2(0.5f, 0.5f);
        skipRt.anchoredPosition = new Vector2(0f, skipY);
        skipRt.sizeDelta = new Vector2(SkipBtnW, SkipBtnH);
        var skipImg = skipGo.GetComponent<Image>();
        skipImg.sprite = CueRoundSprite();
        skipImg.type = Image.Type.Sliced;
        skipImg.pixelsPerUnitMultiplier = 1.2f;
        skipImg.color = Color.black;
        skipImg.raycastTarget = true;
        skipBtn = skipGo.GetComponent<Button>();
        skipBtn.targetGraphic = skipImg;
        skipBtn.transition = Selectable.Transition.ColorTint;
        var cols = skipBtn.colors;
        cols.normalColor = Color.white;
        cols.highlightedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
        cols.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        cols.selectedColor = Color.white;
        cols.disabledColor = new Color(1f, 1f, 1f, 0.45f);
        cols.fadeDuration = 0.08f;
        skipBtn.colors = cols;
        skipBtn.onClick.RemoveAllListeners();
        skipBtn.onClick.AddListener(OnSkipClicked);
        skipBtnGroup = skipGo.GetComponent<CanvasGroup>();
        skipBtnGroup.interactable = false;
        skipBtnGroup.blocksRaycasts = false;
        skipTmp = Tmp(skipGo.transform, "Label", 22f, Color.white);
        skipTmp.alignment = TextAlignmentOptions.Center;
        skipTmp.raycastTarget = false;
        Stretch(skipTmp.rectTransform);
        RefreshSkipLabel();
        plate.AddComponent<RectMask2D>();
    }

    void RefreshSkipLabel()
    {
        if (skipTmp == null)
            return;
        skipTmp.text = Loc("Level5_Demo_Skip", "跳过");
    }

    void OnSkipClicked()
    {
        if (!open || ending || welcoming || startingPlayback)
            return;
        skipped = true;
        DemoWatch(out int t, out int len, out float p);
        AnalyticsManager.Instance?.NotifyDemoSkip(t, len, p);
        BeginEnding();
    }

    void TrackDemoEnd(string reason)
    {
        if (demoEndSent)
            return;
        demoEndSent = true;
        DemoWatch(out int t, out int len, out float p);
        AnalyticsManager.Instance?.NotifyDemoEnd(reason, t, len, p);
    }

    void DemoWatch(out int videoTime, out int videoLength, out float progress)
    {
        double t = player != null ? player.time : 0;
        double len = player != null ? player.length : 0;
        videoTime = Mathf.Max(0, Mathf.RoundToInt((float)t));
        videoLength = Mathf.Max(0, Mathf.RoundToInt((float)len));
        progress = len > 0.05 ? Mathf.Clamp01((float)(t / len)) : 0f;
    }

    void BuildEndPrompt(Transform parent)
    {
        var go = new GameObject("EndPrompt", typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(parent, false);
        Stretch(go.GetComponent<RectTransform>());
        endGroup = go.GetComponent<CanvasGroup>();
        endGroup.alpha = 0f;
        endGroup.blocksRaycasts = false;
        endGroup.interactable = false;
        go.SetActive(false);

        var dim = Img(go.transform, "Dim", new Color(0f, 0f, 0f, 0.72f));
        dim.raycastTarget = true;
        Stretch(dim.rectTransform);

        endTmp = Tmp(go.transform, "Prompt", 40f, new Color(0.92f, 0.97f, 1f, 1f));
        endTmp.alignment = TextAlignmentOptions.Center;
        endTmp.enableWordWrapping = true;
        endTmp.fontStyle = FontStyles.Bold;
        var promptRt = endTmp.rectTransform;
        promptRt.anchorMin = promptRt.anchorMax = promptRt.pivot = new Vector2(0.5f, 0.5f);
        promptRt.anchoredPosition = new Vector2(0f, 36f);
        promptRt.sizeDelta = new Vector2(1280f, 80f);

        var btnGo = new GameObject("ConfirmButton", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(go.transform, false);
        var btnRt = btnGo.GetComponent<RectTransform>();
        btnRt.anchorMin = btnRt.anchorMax = btnRt.pivot = new Vector2(0.5f, 0.5f);
        btnRt.anchoredPosition = new Vector2(0f, -56f);
        endBtnGroup = btnGo.GetComponent<CanvasGroup>();
        endBtn = btnGo.GetComponent<Button>();
        GuideContinueButtonStyle.ApplyChrome(btnRt, 240f, "Level5_Demo_Confirm", "确认");
        endBtn.onClick.RemoveAllListeners();
        endBtn.onClick.AddListener(OnEndConfirmClicked);
        endBtnGroup.alpha = 0f;
        endBtnGroup.interactable = false;
        endBtnGroup.blocksRaycasts = false;
    }

    void ShowProgress()
    {
        if (progressGroup == null)
            return;
        TickProgress(0);
        RefreshSkipLabel();
        DOTween.Kill(progressGroup);
        progressGroup.alpha = 0f;
        progressGroup.blocksRaycasts = true;
        progressGroup.interactable = true;
        if (skipBtnGroup != null)
        {
            skipBtnGroup.interactable = true;
            skipBtnGroup.blocksRaycasts = true;
        }
        progressGroup.DOFade(1f, 0.28f).SetUpdate(true).SetEase(Ease.OutSine);
    }

    void HideProgress(bool instant)
    {
        if (progressGroup == null)
            return;
        DOTween.Kill(progressGroup);
        progressGroup.blocksRaycasts = false;
        progressGroup.interactable = false;
        if (skipBtnGroup != null)
        {
            skipBtnGroup.interactable = false;
            skipBtnGroup.blocksRaycasts = false;
        }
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
