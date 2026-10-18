using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;
using TMPro;
public class LevelManager : MonoBehaviour
{
    public List<GameObject> allLevelObjects; // 在Inspector里绑定所有关卡空节点
    private GameObject currentLevelGO;
    private LevelInterface currentLevelLogic;
    public TextMeshProUGUI btimetextGUI; 
    public TextMeshProUGUI ltimetextGUI; 
    // public TextMeshProUGUI showText; 
    private const string KEY_START = "StartNum";
    private const string KEY_SCORE = "ScoreNum";
    public TextMeshProUGUI score2Text;
    public FloatingPlusOne plusOneController;
    public PlayerController playerController;
    public GameObject[] stars;
    public static LevelManager Instance;

    void Awake()
    {
        Instance = this;
        // SaveManager.UpdateLevelData(11,33,3,77);
    }
    
    public void LoadLevel(int levelNumber)
    {
        if (!EndlessMode.Active && levelNumber == ChapterUtil.DemoVideoLevelId && Level5ExpertDemoUi.TryBeginForCurrentLevel())
            return;
        // 进关保持收起；MoveRight 由开始后 2 秒调度
        if (UIManager.Instance != null)
            UIManager.Instance.CollapseSettingKeyPanel(animated: false);

        if(levelNumber==100){
            // showText.gameObject.SetActive(false);
            foreach (var levelGO in allLevelObjects)
            {
                levelGO.SetActive(false);
            }

           
            currentLevelGO = allLevelObjects[allLevelObjects.Count - 1];
            currentLevelGO.SetActive(true);

            // 3. 获取关卡逻辑（脚本）
            currentLevelLogic = currentLevelGO.GetComponent<LevelInterface>();
            if (currentLevelLogic == null)
            {
                Debug.LogError("Level logic script missing on " + currentLevelGO.name);
            }
            else
            {
                MainManager.ile = currentLevelLogic;
                currentLevelLogic.startGame(); // 可选：开始逻辑
            }
        }else{
            // showText.gameObject.SetActive(true);
            // levelNumber--;
            // levelNumber = levelNumber%10+1;
            // 1. 关闭所有关卡
            foreach (var levelGO in allLevelObjects)
            {
                levelGO.SetActive(false);
            }

            // 2. 激活玩法脚本槽（按章节映射，不是按 levelNumber 直接当下标）
            int index = GameConfig.GetLevelScriptSlot(levelNumber);
            if (index < 0 || index >= allLevelObjects.Count)
            {
                Debug.LogError("Invalid level script slot: " + index + " for level " + levelNumber);
                return;
            }

            currentLevelGO = allLevelObjects[index];
            currentLevelGO.SetActive(true);

            // 3. 获取关卡逻辑（脚本）
            currentLevelLogic = currentLevelGO.GetComponent<LevelInterface>();
            if (currentLevelLogic == null)
            {
                Debug.LogError("Level logic script missing on " + currentLevelGO.name);
            }
            else
            {
                MainManager.ile = currentLevelLogic;
                currentLevelLogic.startGame(); // 可选：开始逻辑
            }
        }
        
    }
    public void LoadLevel2()
    {
        if (UIManager.Instance != null)
            UIManager.Instance.CollapseSettingKeyPanel(animated: false);

            // showText.gameObject.SetActive(true);
            // levelNumber--;
            // levelNumber = levelNumber%10+1;
            // 1. 关闭所有关卡
            foreach (var levelGO in allLevelObjects)
            {
                levelGO.SetActive(false);
            }


            currentLevelGO = allLevelObjects[10];
            currentLevelGO.SetActive(true);

            // 3. 获取关卡逻辑（脚本）
            currentLevelLogic = currentLevelGO.GetComponent<LevelInterface>();
            if (currentLevelLogic == null)
            {
                Debug.LogError("Level logic script missing on " + currentLevelGO.name);
            }
            else
            {
                MainManager.ile = currentLevelLogic;
                currentLevelLogic.startGame(); // 可选：开始逻辑
            }

    }
    public void close(){
        if(currentLevelGO!=null){
             currentLevelGO.SetActive(false);
        }
    }
   
    public void UnloadCurrentLevel()
    {
        if (currentLevelGO != null)
        {
            currentLevelGO.SetActive(false);
            currentLevelGO = null;
            currentLevelLogic = null;
        }
    }

    public void Victory(){
        
        
        // int score = TimerManager.Instance.timeLeft
        Chapter3TimedClearMode.End();
        int pendingNode = RoguelikeMap.PendingId;
        bool rogueBoss = RoguelikeMap.IsBossPending();
        AnalyticsManager.Instance?.NotifyLevelComplete();
        if (pendingNode >= 0)
        {
            AnalyticsManager.Instance?.NotifyRoguelikeNodeComplete(pendingNode);
            if (rogueBoss)
                AnalyticsManager.Instance?.NotifyRoguelikeRunComplete();
        }
        float clearTime = LevelPlayTimer.CaptureIfNeeded();
        if (!EndlessMode.Active)
            SaveManager.UpdateLevelData(StatusContant.levelIndex, clearTime, 2, 20);
        if (RoguelikeMap.ActiveEncounter)
            RoguelikeMap.CompletePendingIfAny();
        // }

        if (Score2Manager.Instance != null)
        {
            if (!CubeParticleBurstFx.DidVictoryBurst)
            {
                CubeParticleBurstFx.CaptureRemainingAsBurstBonus();
                int burst = CubeParticleBurstFx.LastVictoryBurstBonus;
                if (burst > 0)
                    Score2Manager.Instance.AddScore(burst, allowDuringVictory: true, animate: false);
            }
            Score2Manager.Instance.SnapDisplayToLogical();
            StatusContant.score += Score2Manager.Instance.LogicalScore;
        }
        HighlightRecorder.Finish();
        
        StatusContant.UPDATEFLAG=2;
        StatusContant.FLAG=2;
        LevelManager.Instance.close();
        MainManager.StopAll();
        try { ScreenWaterRippleFx.StopAll(); } catch { /* ignore */ }
        try { MistyForestAmbientBgm.NotifyGameplayEnded(); } catch { /* ignore */ }
        // 配音挂在 UIManager 胜利面板落下动画回调里（Fall → Land → Joy）
        VictoryScoreFlyFx.PlayThenShowVictory(null);
        
        LevelData data = SaveManager.GetLevelData(StatusContant.levelIndex);
        gameComplate();
        PlayerPrefs.SetInt(KEY_START, StatusContant.startNum);
        Debug.Log("时间结束，游戏失败！");
    }
    public void Defeat(){
        HighlightRecorder.Finish();
        Chapter3TimedClearMode.End();
        AnalyticsManager.Instance?.NotifyLevelFail(null);
        LevelPlayTimer.Reset();
        int lostRunGold = ChapterUtil.IsRoguelikeEncounter ? GoldWallet.GetRun() : 0;
        GoldWallet.BeginRun();
        if (PowerUI.Instance != null)
            PowerUI.Instance.reset();
        StatusContant.UPDATEFLAG=2;
        StatusContant.FLAG=2;
        LevelManager.Instance.close();
        MainManager.StopAll();
        try { ScreenWaterRippleFx.StopAll(); } catch { /* ignore */ }
        try { MistyForestAmbientBgm.NotifyGameplayEnded(); } catch { /* ignore */ }
        if (!EndlessMode.Active && !ChapterUtil.IsRoguelikeEncounter)
            MainManager.DefeatMusic();
        gameComplate();

        // 无限模式：独立 Game Over 页，不碰章节 defeat 面板
        if (EndlessMode.Active)
        {
            int score = Score2Manager.Instance != null ? Score2Manager.Instance.LogicalScore : 0;
            float duration = EndlessMode.GetPlayDurationSeconds();
            EndlessLeaderboardService.TouchBestScore(score);
            UIManager.Instance?.HideAllRegisteredPanels();
            EndlessGameOverUi.Show(score, duration);
            Debug.Log($"[LevelManager] Endless Game Over score={score} time={duration:0.0}s");
            return;
        }

        if (ChapterUtil.IsRoguelikeEncounter)
        {
            Chapter2RunUpgrades.Reset();
            UIManager.Instance?.HideAllRegisteredPanels();
            Chapter2DefeatUi.Show(lostRunGold);
            Debug.Log("[LevelManager] 第二章征途失败 → 独立失败页");
            return;
        }

        Chapter2DefeatUi.Hide();
        UIManager.Instance.ShowOnly("defeat");
        Debug.Log("时间结束，游戏失败！");
    }
    public void gameComplate()
    {
        AchievementManager.Instance.AddProgress(AchievementType.PlayGameCount,1);
        
    }
}
