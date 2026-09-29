using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;
using System.Collections.Generic;
public class PowerUI : MonoBehaviour
{
    public static PowerUI Instance;

    [Header("主能量条")]
    public Image animBar;
    public Image frontBar;

    [Header("保护期 HighBar")]
    public Image highBar;
    private Image highValue;
    public float highCountdownDuration = 10f;
    private float highTimer = 0f;
    private bool protectionActive = false;
    public Material panelMaterial;

    [Header("原本的 LowBar（保留但不使用逻辑）")]
    public Image lowBar;
    private Image lowValue;

    [Header("自动减少")]
    public float reduceSpeed = 0.001f;
    private bool isReducing = true;
    public float power = 0f;

    float normalHeight;
    private int lastPowerTier = -1;
    private int currentMusicLevel = -1;
    private int atmosphereLevel = 0;
    private bool inLastTenSeconds = false;
    public PlayerController playerController;
    
    public RectTransform barRect;

    private Tween animTween;
    int lastFieldType = -1;
    Tween flashScaleTween;
    bool wasFullLastFrame = false;
    bool isFinish=true;
    public bool isSucssese = false;
    int[] segmentCounts = {3,5,2,4};  // 每段消除次数
    private List<float> ticks = new List<float>();
    private int currentStep = -1; // 初始未消除
    private int eliminatedBlockCount;
    public TextMeshProUGUI AllNumText;

    public int GetEliminatedBlockScore() => eliminatedBlockCount;

    /// <summary>关卡目标消除数（能量条刻度总数）。</summary>
    public int GetLevelEliminationTarget() => Mathf.Max(0, ticks.Count);
    float cachedHeight;
    private void Awake()
    {
        Instance = this;

        if (highBar != null)
        {
            highValue = highBar.transform.Find("Value").GetComponent<Image>();
            highBar.gameObject.SetActive(false);
        }

        if (lowBar != null)
        {
            lowValue = lowBar.transform.Find("Value").GetComponent<Image>();
            lowBar.gameObject.SetActive(false);
        }

        if (animBar != null)
            normalHeight = animBar.rectTransform.sizeDelta.y;

        // 不要 ForceUpdateCanvases：场景里若有缺 atlas 的 TMP fallback 会 NRE
        if (barRect != null)
        {
            cachedHeight = barRect.rect.height;
            if (cachedHeight < 1f)
                cachedHeight = Mathf.Abs(barRect.sizeDelta.y);
        }
        HidePowerBar();
    }
    public void ResetBar()
    {
        HidePowerBar();
    }

    public void ShowBar()
    {
        HidePowerBar();
    }

    public void EnsureBarVisible()
    {
        HidePowerBar();
    }

    public void ShowBarFromBottom()
    {
        HidePowerBar();
    }

    void HidePowerBar()
    {
        if (barRect == null) return;
        barRect.DOKill();
        // 藏到底下，不再升起
        float h = cachedHeight > 1f ? cachedHeight : barRect.rect.height;
        barRect.anchoredPosition = new Vector2(0, -h - 200f);
        barRect.gameObject.SetActive(false);
        if (ProgressTicksDrawer.Instance != null)
        {
            if (ProgressTicksDrawer.Instance.tickRoot != null)
                ProgressTicksDrawer.Instance.tickRoot.gameObject.SetActive(false);
            if (ProgressTicksDrawer.Instance.barRect != null)
                ProgressTicksDrawer.Instance.barRect.gameObject.SetActive(false);
        }
    }
    public void GenerateTicks()
    {
        segmentCounts = StatusContant.levelConfig.difficultyObject.paramsData.segmentCounts;
        ticks.Clear();
        float start = 0f;

        for (int i = 0; i < segmentCounts.Length; i++)
        {
            int count = segmentCounts[i];
            float segmentLength = 0.25f;
            float step = segmentLength / count;

            for (int j = 1; j <= count; j++)
            {
                float t = start + step * j;
                ticks.Add(t);
            }

            start += segmentLength;
        }
        AllNumText.text = ""+(ticks.Count);
        LevelScorePanel.EnsureVisible();
        LevelScorePanel.Instance?.Refresh();
        // 底部进度条已关闭，不再绘制刻度
        if (ProgressTicksDrawer.Instance != null)
        {
            ProgressTicksDrawer.Instance.segmentCounts = segmentCounts;
            if (ProgressTicksDrawer.Instance.tickRoot != null)
                ProgressTicksDrawer.Instance.tickRoot.gameObject.SetActive(false);
        }
        HidePowerBar();
    }
    public void OnEliminate()
    {
        currentStep++;
        if(currentStep >= ticks.Count)
        {
            currentStep = ticks.Count-1;
            power = ticks[currentStep];
            ClearCountUI.Instance?.SetCount(ticks.Count);
        }
        else
        {
            power = ticks[currentStep];
            ClearCountUI.Instance?.SetCount(currentStep);
        }
        power = ticks[currentStep];
        setDownSpeed();
        LevelScorePanel.Instance?.Refresh();
        
        // highBar.fillAmount = ticks[currentStep];
    }

    /// <summary>消除方块时推进能量条；首次消除直接拉满气氛并启动边框变窄。</summary>
    public void OnBlocksEliminated(int blockCount)
    {
        if (blockCount <= 0) return;
        if (Level1.IsClearTutorialRunning)
            return;
        if (Level1.IsTutorialFlowActive)
            return;
        if (playerController != null && playerController.clearTutorialPauseAutoFall)
            return;

        bool firstClear = eliminatedBlockCount == 0;
        int previousSteps = eliminatedBlockCount / 10;
        eliminatedBlockCount += blockCount;
        int stepsToAdd = eliminatedBlockCount / 10 - previousSteps;

        // 普通首次消除不变色；连消/多消变色由 PlayLineClearPresentation 负责

        // 每次消除气氛 +1；音频侧只播过渡音效，循环 BGM 等视频最高档
        RaiseAtmosphereLevel(1);

        // 进度条已隐藏：仍推进内部 power（影响下落速度），不播条动画
        if (firstClear)
        {
            CalcPowerJump();
            for (int i = 1; i < stepsToAdd; i++)
                CalcPowerJump();
        }
        else
        {
            for (int i = 0; i < stepsToAdd; i++)
                CalcPowerJump();
        }
        GameUtils.ApplyLevelDownSpeed(power, playerController);
        HidePowerBar();

        LevelScorePanel.Instance?.Refresh();
    }

    /// <summary>气氛等级升高（最高 4）。</summary>
    void RaiseAtmosphereLevel(int steps)
    {
        if (steps <= 0) return;
        // 第三章 house：音阶只跟倒计时走，消除不加档
        if (LevelAtmosphereGate.UsesLevel5PhotoAtmosphere)
            return;

        int previous = atmosphereLevel;
        atmosphereLevel = Mathf.Min(4, atmosphereLevel + steps);
        if (atmosphereLevel == previous) return;

        bool levelUp = atmosphereLevel > previous;
        currentMusicLevel = atmosphereLevel;
        AtmosphereProxy.SetMusicLevel(atmosphereLevel);
        ApplyEnergyVisual(levelUp);
    }
    void StartFlash(float speed)
    {
        // if (flashTween != null && flashTween.IsActive())
        //     flashTween.Kill();

        // flashTween = animBar
        //     .DOFade(0.3f, speed)
        //     .SetLoops(-1, LoopType.Yoyo)
        //     .SetEase(Ease.InOutSine);
        if (flashScaleTween != null && flashScaleTween.IsActive())
            flashScaleTween.Kill();

            flashScaleTween = DOTween.Sequence()

        // ⚡ 透明度闪烁
        .Join(
            animBar.DOFade(0.35f, speed)
            .SetLoops(-1, LoopType.Yoyo)
            .SetEase(Ease.InOutSine)
        )

        // 🌈 颜色闪烁（绿 ↔ 白）
        .Join(
            animBar.DOColor(Color.white, speed)
            .SetLoops(-1, LoopType.Yoyo)
                    )

        // 💓 放大缩小（鼓胀）
        .Join(
            animBar.rectTransform
            .DOScaleY(3f, speed)
            .SetLoops(-1, LoopType.Yoyo)
            .SetEase(Ease.InOutSine)
        );
    }
    public void StopFlashAndPulseY()
    {
        if (flashScaleTween != null)
            flashScaleTween.Kill();

        animBar.DOFade(1f, 0.2f);
        animBar.DOColor(Color.green, 0.2f);

        // 恢复高度
        animBar.rectTransform.DOScaleY(1f, 0.2f);
    }
    public void OnPowerFull()
    {
        if (EndlessMode.Active)
            return;
        if (LevelClearPass.BlocksScoreVictory)
            return;
        if (LevelGoalUtil.GetTargetScore() > 0)
            return;
        BeginVictory("能量满格");
    }

    /// <summary>累计得分达到本关目标总分时通关（与能量满格共用过关演出）。</summary>
    public void TryVictoryByTargetScore()
    {
        if (EndlessMode.Active)
            return;
        if (LevelClearPass.BlocksScoreVictory)
            return;
        if (StatusContant.FLAG == 2 || StatusContant.UPDATEFLAG == 2)
            return;
        if (Level1.IsTutorialFlowActive || Level1.IsClearTutorialRunning)
            return;
        if (Score2Manager.Instance == null) return;

        int goal = LevelGoalUtil.GetTargetScore();
        if (goal <= 0) return;
        if (Score2Manager.Instance.LogicalScore < goal) return;

        Debug.Log($"[PowerUI] TryVictoryByTargetScore goal={goal} score={Score2Manager.Instance.LogicalScore}");
        BeginVictory("目标总分");
    }

    /// <summary>调试：强制走完整通关演出（毛玻璃→闪→炸方块→成功界面）。</summary>
    public void DebugForceVictory()
    {
        if (StatusContant.FLAG == 2)
            return;
        BeginVictory("调试K", forceFullRunEnd: true);
    }

    public void BeginVictory(string reason)
    {
        BeginVictory(reason, false);
    }

    public void BeginVictory(string reason, bool forceFullRunEnd)
    {
        if (!forceFullRunEnd && Chapter2SectionComplete.TryHandleGoal())
            return;
        if (StatusContant.FLAG == 2)
            return;

        ClearCountUI.Instance?.SetCount(ticks.Count);
        SlowBorderPowerController.Instance?.ForceEndSlowTime();
        HousePanelClearPressure.StopAndRestore();
        isFinish = true;
        StatusContant.UPDATEFLAG = 2;
        StatusContant.FLAG = 2;
        LevelPlayTimer.CaptureIfNeeded();
        try { ScreenWaterRippleFx.StopAll(); } catch { /* ignore */ }
        Debug.Log($"通关 ⚡ {reason}");

        // 先扫剩余块，再停手（Stop 会清 clones 列表，晚扫会漏）
        var fieldBlocks = CubeParticleBurstFx.CollectLeftoverPlayCubes();
        CubeParticleBurstFx.ArmVictoryLeftovers(fieldBlocks);
        Debug.Log($"[PowerUI] 通关清场 leftover={fieldBlocks.Count}");
        PlayerController pcStop = playerController != null ? playerController : PlayerController.Instance;
        pcStop?.StopGameplayForVictory();

        // 停音 → 毛玻璃立刻出现并闪烁 → 方块逐个炸 → 成功界面
        VictoryScreenFx.Play(() =>
        {
            if (Camera.main != null)
                Camera.main.transform.DOShakePosition(0.2f, 0.35f).SetUpdate(true);

            PlayerController pc = playerController != null ? playerController : PlayerController.Instance;
            if (pc != null && pc.tsCubes != null)
            {
                foreach (GameObject ts in pc.tsCubes)
                {
                    if (ts != null)
                        ts.SetActive(false);
                }
            }

            CubeParticleBurstFx.ExplodeBlocksStaggered(fieldBlocks, () =>
            {
                VictoryScreenFx.Hide();
                VictoryScreenFx.ResumeAudioForVictoryUi();
                CubeParticleBurstFx.CreditBurstToHudThen(() =>
                {
                    if (AchievementManager.Instance != null)
                        AchievementManager.Instance.victoryAction();
                    if (LevelManager.Instance != null)
                        LevelManager.Instance.Victory();
                });
            }, CubeParticleBurstFx.StaggerSec);
        });
    }
    public void OverGame()
    {
        if (EndlessMode.Active)
            return;
        // 第三章限时消除：只看倒计时，不因能量空失败
        if (Chapter3TimedClearMode.Active)
            return;
        // 引导收尾 / 弹窗等待 / 未开打：禁止能量空导致失败
        if (Level1.IsTutorialFlowActive || Level1ChallengeOffer.IsVisible || Level2ClearHintUi.IsVisible
            || Level2KeysIntroUi.IsBlocking
            || Level2StageReveal.IsBlocking
            || Level3RotateUnlock.IsBlocking
            || InGameKeyBindPopupUi.IsOpen
            || Chapter2GoldRecycleIntroUi.IsVisible
            || Chapter3IntroUi.IsVisible
            || Level1.IsLevel2GoldBalanceGuideRunning || HintOverlayAudio.IsHolding)
            return;
        if (StatusContant.GAMESTATUS != 1 || StatusContant.FLAG != 1)
            return;
        MainManager.ile.Defeat();
    }
    private void Update()
    {
        if (isFinish)
        {
            return;
        }
        // 第 1 关引导中能量常为 0，绝不能因此判失败
        if (Level1.IsTutorialFlowActive || Level1.IsClearTutorialRunning || Level1.IsMoveKeyGuideRunning)
            return;
        if (Level1ChallengeOffer.IsVisible || Level2ClearHintUi.IsVisible
            || Level2KeysIntroUi.IsBlocking
            || Level2StageReveal.IsBlocking
            || Level3RotateUnlock.IsBlocking
            || InGameKeyBindPopupUi.IsOpen
            || Chapter2GoldRecycleIntroUi.IsVisible
            || Chapter3IntroUi.IsVisible
            || Level1.IsLevel2GoldBalanceGuideRunning || HintOverlayAudio.IsHolding)
            return;
        if (StatusContant.GAMESTATUS != 1 || StatusContant.FLAG != 1)
            return;
        // 无限模式 / 第三章限时：能量可空但不结束对局
        if (power==0 && !EndlessMode.Active && !Chapter3TimedClearMode.Active)
        {
            isFinish=true;
            OverGame();
        }
        bool isFullNow = power >= .99f;

        if (isFullNow && !wasFullLastFrame)
        {
            isSucssese=true;
            // OnPowerFull();   // ⭐ 满格瞬间触发
        }

        wasFullLastFrame = isFullNow;
        // if (SlowBorderController.Instance.status==2)
        // {
        //     return;
        // }
        HandleHighBarProtection();

        if (!isReducing) return;
        if (protectionActive) return;  // 核心：保护期不掉

        float currentReduceSpeed = GetDynamicReduceSpeed();

        power -= currentReduceSpeed * Time.deltaTime;
        power = Mathf.Clamp01(power);
        animBar.fillAmount = power;

        int tier = GetMusicLevelByPower(power);
        if (tier != lastPowerTier)
        {
            lastPowerTier = tier;
            setDownSpeed();
        }

        float remainTime = power / reduceSpeed;
        if (!inLastTenSeconds && remainTime <= 10f)
        {
            inLastTenSeconds = true;
            Debug.Log("最后10秒阶段触发");
        }
        updateFILDTYPE();
        updateCurrentStep();
    }
    public void setDownSpeed()
    {
        GameUtils.ApplyLevelDownSpeed(power, playerController);
    }

    void OnEnable()
    {
        if (StatusContant.levelConfig != null)
            setDownSpeed();
    }
    void updateFILDTYPE()
    {
        // if (power>.3)
        // {
        //     StatusContant.FILDTYPE=2;
        // }
        // else
        // {
        //     ShowOnlyChildByName("Cube");
        //     StatusContant.FILDTYPE=1;
        // }
        int nextType = power > 0.2f ? 2 : 1;

        // 状态没变，什么都不做
        if (nextType == lastFieldType)
            return;

        // 状态真的切换了
        lastFieldType = nextType;
        

        // OnFieldTypeChanged(nextType);
        
    }
    void OnFieldTypeChanged(int type)
    {
        switch (type)
        {
            case 1:
                // 按章节解析实际存在的外观节点（缺 Cube2 时回退 Cube1）
                if (playerController != null)
                {
                    foreach (var block in playerController.blocks)
                    {
                        if (block != null)
                            GameUtils.ShowBlockVisual(block.transform);
                    }
                }
                break;

            case 2:
                ShowOnlyChildByName("an");
                // 切换到另一种形态
                break;
        }
    }
    public void ShowOnlyChildByName(string childName)
    {
        foreach (var block in playerController.blocks)
        {
            if (block == null) continue;
            // 走安全版：缺 Cube2 时不会把整块关掉
            GameUtils.ShowOnlyChild(block.transform, childName);
        }
    }
    public void UpdatePowerLevelVisual()
    {
        if (atmosphereLevel == currentMusicLevel) return;

        bool levelUp = atmosphereLevel > currentMusicLevel;
        currentMusicLevel = atmosphereLevel;
        ApplyEnergyVisual(levelUp);
    }
    // =====================================================================
    // 保护条逻辑
    // =====================================================================
    void HandleHighBarProtection()
    {
        if (!protectionActive) return;

        highTimer -= Time.deltaTime;
        highCountdownDuration = GetHighCountdownDuration();
        float t = Mathf.Clamp01(highTimer / highCountdownDuration);
        highValue.fillAmount = t;

        if (highTimer <= 0f)
        {
            StatusContant.FILDTYPE = 1;
            protectionActive = false;
            highBar.gameObject.SetActive(false);
            isReducing = true;
            AtmosphereProxy.SetTracksPitch(1f);
        }
        // case 4: SetColor(new Color(0f, 1f, 0f), levelUp); break;
        //     case 3: SetColor(new Color(0.9f, 1f, 0f), levelUp); break;
        //     case 2: SetColor(new Color(1f, 0.4f, 0f), levelUp); break;
        //     case 1: SetColor(Color.red, levelUp); break;
        // Color c;
        // float alph = t;
        // if (power > 0.75f)
        // {
        //     c = new Color(0f, 1f, 0f, alph);
        // }
        // else if (power > 0.5f)
        // {
        //     c = new Color(0.9f, 1f, 0f, alph);
        // }
        // else if (power >= 0.25f) {
        //     c = new Color(1f, 0.4f, 0f, alph);
        // }
        // else
        // {
        //     c = new Color(1f,0,1f, alph);
        // }
        // if (t<=0f)
        // {
        //     c = new Color(0f,0f,0f, .5f);
        // }
        // panelMaterial.color = c;
        
        // if (t>.98f)
        // {
        //     SlowBorderPowerController.Instance.ForceEndSlowTime();
        //     // panelMaterial.color = new Color(0f, 0f, 0f,1f);
        // }
    }

    /// 外部“能量上升”必须触发（新逻辑）
    void TriggerHighProtection()
    {
        protectionActive = true;
        highCountdownDuration = GetHighCountdownDuration();
        SlowBorderPowerController.Instance.Play(highCountdownDuration);
        isReducing = false;

        highBar.gameObject.SetActive(true);
        highTimer = GetHighCountdownDuration();
        highValue.fillAmount = 1f;
        // 第 2 关 / 第二章第 1 关（同款）固定软下落，不因高能保护切硬落
        if (!ChapterUtil.PlaysLikeChapter1Level2)
            StatusContant.FILDTYPE = 2;
        else
            StatusContant.FILDTYPE = 1;
    }
     float GetHighCountdownDuration()
    {
        if (power==0)
        {
            return 0;
        }
        float[] gainArray = StatusContant.levelConfig.difficultyObject.paramsData.highCountdownDuration;
        float s = reduceSpeed;
        if (power > 0.75f) s = gainArray[3];
        else if (power > 0.5f) s = gainArray[2];
        else if (power > 0.25f) s = gainArray[1];
        else if (power > 0f) s =gainArray[0];
        return s;
    }
    float GetDynamicReduceSpeed()
    {
        if (power==0)
        {
            return 0;
        }
        float[] gainArray = StatusContant.levelConfig.difficultyObject.paramsData.energyDecayMultiplier;
        float s = reduceSpeed;
        if (power > 0.75f) s *= gainArray[3];
        else if (power > 0.5f) s *= gainArray[2];
        else if (power > 0.25f) s *= gainArray[1];
        else if (power > 0f) s *=gainArray[0];
        return s;
    }

    int GetMusicLevelByPower(float p)
    {
        if (p >= 0.75f) return 4;
        if (p >= 0.5f) return 3;
        if (p >= 0.25f) return 2;
        if (p > 0) return 1;
        return 0;
    }

    // =====================================================================
    // ★★★★ 兼容旧接口（你外部调用的都还在）★★★★
    // =====================================================================

    /// 仍然可用（外部旧逻辑调用）
    public void CalcPowerJump()
    {
        // power += valued;
        // power = Mathf.Clamp01(power);
        // animBar.fillAmount = power;
        AddPowerByTier();
        TriggerHighProtection(); // 接入新逻辑
    }
    public void AddPowerByTier()
    {
        // 每个档位对应固定增加值（你自己改成想要的数值）
        // float[] gainArray = StatusContant.levelConfig.difficultyObject.paramsData.energyGainMultiplier;
        // float[] tierAddValues = gainArray;
        // int level = GetMusicLevelByPower(power);
        // int tier = Mathf.Clamp(level, 0, tierAddValues.Length - 1);

        // power = Mathf.Clamp01(power + tierAddValues[tier]);

        // UpdatePowerUI();   // 如果你有 UI 刷新方法就保留，没有可以删掉
        OnEliminate();
    }

    /// 原来外部用的升级判断函数 — 保留
    public void changeMusicLevelAdd()
    {
        inLastTenSeconds = false;
    }
    void updateCurrentStep()
    {
        float minDiff = Mathf.Abs(ticks[0] - power);
        int nearestIndex = 0;

        for (int i = 1; i < ticks.Count; i++)
        {
            float diff = Mathf.Abs(ticks[i] - power);

            if (diff < minDiff)
            {
                minDiff = diff;
                nearestIndex = i;
            }
        }
        currentStep = nearestIndex;
        ClearCountUI.Instance?.SetCount(currentStep);
    }
    public void SetProgressDirect(float targetProgress)
    {
        
        isFinish=false;
        // 找最近的刻度
        float minDiff = Mathf.Abs(ticks[0] - targetProgress);
        int nearestIndex = 0;

        for (int i = 1; i < ticks.Count; i++)
        {
            float diff = Mathf.Abs(ticks[i] - targetProgress);

            if (diff < minDiff)
            {
                minDiff = diff;
                nearestIndex = i;
            }
        }
        power=targetProgress;
        currentStep = nearestIndex;
        // ProgressTicksDrawer.Instance.SetProgressDirect(targetProgress);
        SetProgress(power, 1f);
    }

    /// 外部还在用的数值设置动画 — 保留 & 内置保护机制
    public void SetProgress(float value, float actionTime)
    {
        
        value = Mathf.Clamp01(value);

        changeMusicLevelAdd();

        isReducing = false;
        TriggerHighProtection(); // 接入新机制

        if (frontBar != null)
            frontBar.fillAmount = value;

        if (animTween != null && animTween.IsActive())
            animTween.Kill();

        float startValue = animBar.fillAmount;

        animTween = DOVirtual.Float(
            startValue,
            value,
            actionTime,
            v => animBar.fillAmount = v
        )
        .SetEase(Ease.Linear)
        .OnComplete(() =>
        {
            if (frontBar != null)
                frontBar.fillAmount = 0f;

            isReducing = true;
        });
        UpdatePowerLevelVisual();
    }


    // =====================================================================
    // UI 视觉（沿用你的逻辑）
    // =====================================================================
    
    void ApplyEnergyVisual(bool levelUp)
    {
        switch (currentMusicLevel)
        {
            case 4: SetColor(GameUtils.UnifiedBlockColor, levelUp); break;                 // 灰
            case 3: SetColor(new Color(0f, 0.94f, 1f), levelUp); break;                    // 电青
            case 2: SetColor(new Color(1f, 0.92f, 0.08f), levelUp); break;                 // 电黄
            case 1: SetColor(new Color(1f, 0.28f, 0.42f), levelUp); break;                 // 品红
        }
    }
    public void SetColor(Color mainColor, bool isLevelUp)
    {
        if (animBar == null) return;

        RectTransform rt = animBar.rectTransform;
        rt.DOKill();
        animBar.DOKill();

        float targetHeight = isLevelUp ? normalHeight * .5f : normalHeight * 2f;

        rt.sizeDelta = new Vector2(rt.sizeDelta.x, targetHeight);
        animBar.DOColor(mainColor, 1f);

        rt.DOSizeDelta(
            new Vector2(rt.sizeDelta.x, normalHeight),
            1f
        ).SetEase(isLevelUp ? Ease.OutCubic : Ease.OutQuad);
    }
    /// <summary>供 housePanel 压力渐黑同步音阶档位（与 SetMusicLevel 一致）。</summary>
    public int GetAtmosphereLevel() => atmosphereLevel;

    public void SyncAtmosphereLevel(int level)
    {
        atmosphereLevel = Mathf.Clamp(level, 0, 4);
        currentMusicLevel = atmosphereLevel;
        lastPowerTier = atmosphereLevel;
    }

    public void reset()
    {
        atmosphereLevel = 0;
        currentMusicLevel = -1;
        lastPowerTier = -1;
        if (LevelAtmosphereGate.UsesLevel5PhotoAtmosphere)
            Chapter3TimedClearMode.ForceResyncMusic();
        else
            AtmosphereProxy.SetMusicLevel(0);
        isFinish=true;
        isSucssese = false;
        StatusContant.FILDTYPE = ChapterUtil.PlaysLikeChapter1Level2 ? 1 : 2;
        power=0;
        currentStep = -1;
        eliminatedBlockCount = 0;
        LevelClearPass.Reset();
        GameUtils.ResetPlayColorsForNewGame(playerController != null ? playerController : PlayerController.Instance);
        if (animBar != null)
            animBar.fillAmount = 0f;
        if (frontBar != null)
            frontBar.fillAmount = 0f;
        HidePowerBar();
        power = 0f;
        LevelScorePanel.EnsureVisible();
        LevelScorePanel.Instance?.Refresh();
    }

    /// <summary>第二章下一小节：能量条归零，可继续玩。不碰 BGM。</summary>
    public void PrepareForNextSection()
    {
        isFinish = false;
        isSucssese = false;
        power = 0f;
        currentStep = -1;
        eliminatedBlockCount = 0;
        LevelClearPass.Reset();
        if (animBar != null)
            animBar.fillAmount = 0f;
        if (frontBar != null)
            frontBar.fillAmount = 0f;
        HidePowerBar();
        LevelScorePanel.EnsureVisible();
        LevelScorePanel.Instance?.Refresh();
    }
}
