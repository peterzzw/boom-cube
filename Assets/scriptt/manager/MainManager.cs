using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using DG.Tweening;
using UnityEngine.UI;
public static class MainManager
{
    public static LevelInterface ile;
    public static System.Action MyAction;
    public static System.Action DownAction;

    public static  HashSet<Image> flyingImages = new HashSet<Image>();
    // 统一调用接口
    public static void CallMyAction()
    {
        if (PlayerController.Instance != null && PlayerController.Instance.IsInClearFallChain)
            return;
        MyAction?.Invoke();
    }
    public static void CallDownAction(){
        if (PlayerController.Instance != null && PlayerController.Instance.IsInClearFallChain)
            return;
        DownAction?.Invoke();
    }
    public static void MusicDong(){
        ile.MusicDong();
    }
    public static void ChengeLeve(){
    }
    public static void PlayBoom(List<GameObject> list, int combo = 1, int lineCount = 0, int heightBase = -1){
        PlayBoom(list, combo, lineCount, heightBase < 0 ? null : new List<int> { heightBase });
    }

    public static void PlayBoom(List<GameObject> list, int combo, int lineCount, List<int> lineHeightBases)
    {
        PlayBoom(list, combo, lineCount, lineHeightBases, true);
    }

    /// <summary>技能爆炸等：只播消除表现，不加消行分、不通关。</summary>
    public static void PlayBoomFx(List<GameObject> list)
    {
        PlayBoom(list, 1, 0, null, false);
    }

    public static void PlayBoom(List<GameObject> list, int combo, int lineCount, List<int> lineHeightBases, bool awardLineScore)
    {
        bool inLevel1Tutorial = Level1.IsClearTutorialRunning || Level1.IsTutorialFlowActive;
        if (awardLineScore && !inLevel1Tutorial)
        {
            if (lineHeightBases == null || lineHeightBases.Count == 0)
            {
                int fallback = TetrisChecker.SumUniqueBlockHeightBases(list);
                lineHeightBases = fallback > 0 ? new List<int> { fallback } : new List<int>();
            }
            int current = Score2Manager.Instance != null ? Score2Manager.Instance.LogicalScore : 0;
            int comboGained = GameUtils.ApplyDigitScoreScale(list, CalcClearScore(lineHeightBases, combo));
            int comboForScore = Level2StageReveal.ResolvePreUnlockCombo(combo, current, comboGained);
            int gained = GameUtils.ApplyDigitScoreScale(list, CalcClearScore(lineHeightBases, comboForScore));
            gained = Level2StageReveal.ClampPreUnlockGain(current, gained);
            GetClearScoreParts(lineHeightBases, comboForScore, out int unit, out int mult, out _);
            if (gained > 0)
            {
                GameUtils.ShowBlockClearScore(gained, 1, comboForScore, lineCount > 0 ? lineCount : lineHeightBases.Count);
                LevelScorePanel.ShowClearFormula(lineHeightBases, unit, mult, gained);
                List<int> perBlock = GameUtils.BuildPerBlockClearScores(list, gained);
                if (!ScoreNumberBurstFx.PlayFromBlocks(list, perBlock) && Score2Manager.Instance != null)
                {
                    MitBitSfxRuntime.PlayScoreHudLand();
                    Score2Manager.Instance.AddScore(gained);
                }
            }
            HouseSupplyUi.NotifyCleared(list, gained);
        }
        PowerUI.Instance?.OnBlocksEliminated(list != null ? list.Count : 0);
        HousePanelClearPressure.NotifyClear();
        GoldCoinBurstFx.PlayFromBlocks(list);
        GoldRecycleCollectFx.PlayFromBlocks(list);
        ile.PlayBoom(list);
        if (awardLineScore)
            Level1.NotifyLevel2FirstClear();
        AchievementManager.Instance.AddProgress(AchievementType.ClearCount, (list != null ? list.Count : 0) / 10);
        if (!awardLineScore)
            return;
        ScoreNumberBurstFx.WaitUntilIdle(FlushClearVictory);
    }

    static void FlushClearVictory()
    {
        LevelClearPass.FlushPendingVictory();
        Chapter3TimedClearMode.FlushPendingVictory();
        Score2Manager.Instance?.FlushPendingVictory();
    }

    /// <summary>
    /// 单排：该排基数×10；多排：每排(基数×20)再相加；再乘连消倍数 2^(combo-1)。
    /// </summary>
    public static int CalcClearScore(List<int> lineHeightBases, int combo = 1)
    {
        GetClearScoreParts(lineHeightBases, combo, out _, out _, out int score);
        return score;
    }

    /// <summary>
    /// unit=单排10/多排20；mult=连消倍数；score=Σ(每排基数×unit)×mult。
    /// </summary>
    public static void GetClearScoreParts(
        List<int> lineHeightBases,
        int combo,
        out int unit,
        out int mult,
        out int score)
    {
        combo = Mathf.Max(1, combo);
        int lineCount = lineHeightBases != null ? lineHeightBases.Count : 0;
        unit = lineCount >= 2 ? 20 : 10;
        mult = 1 << Mathf.Min(combo - 1, 20);

        int sum = 0;
        if (lineHeightBases != null)
        {
            for (int i = 0; i < lineHeightBases.Count; i++)
            {
                int b = Mathf.Max(0, lineHeightBases[i]);
                sum += b * unit;
            }
        }
        score = sum * mult;
    }
    public static void PlayDownMusic1(){
        if (PlayerController.Instance != null && PlayerController.Instance.IsInClearFallChain)
            return;
        ile.PlayDownMusic1();
        // MusicManager.Instance.PlayDownMusic1();
    }
    public static void ShakeMusic(){
        if (MusicManager.Instance != null)
            MusicManager.Instance.ShakeMusic();
    }
    public static void CollapseFallMusic(){
        if (MusicManager.Instance != null)
            MusicManager.Instance.CollapseFallMusic();
    }
    public static void MergeFallMusic(){
        if (MusicManager.Instance != null)
            MusicManager.Instance.MergeFallMusic();
    }
    public static void VctoryMusic(){
        MusicManager.Instance.VctoryMusic();
    }
    public static void vectoryRedeyMusic()
    {
        MusicManager.Instance.vectoryRedeyMusic();
    }
    public static void DefeatMusic(){
        MusicManager.Instance.DefeatMusic();
    }
    public static void speedDownMusic(){
        MusicManager.Instance.speedDownMusic();
    }
    public static void PlayDownBoom(){
        MusicManager.Instance.PlayDownBoom();
    }
    public static void changeCubeMusic(){
        MusicManager.Instance.changeCubeMusic();
    }

    public static void GetScoreMusic(){
        if (PlayerController.Instance != null && PlayerController.Instance.IsInClearFallChain)
            return;
        MusicManager.Instance.GetScoreMusic();
    }
    public static void donotMusic(){
        if (MusicManager.Instance != null)
            MusicManager.Instance.donotMusic();
    }

    public static void PlayDonotMp3()
    {
        if (MusicManager.Instance != null && MusicManager.Instance.musicMain != null)
            MusicManager.Instance.musicMain.PlayDonotMp3();
    }
    public static void xiyinEndMusic(){
        // 消除/下落链不再播放吸引音效（clipXiyin）
    }
    public static void CountdownMusic(){
        MusicManager.Instance.CountdownMusic();
    }
    public static void StopAll(){
        try
        {
            if (MusicManager.Instance != null)
                MusicManager.Instance.StopAll();
        }
        catch { /* ignore */ }
        try { MistyForestAmbientBgm.NotifyGameplayEnded(); } catch { /* ignore */ }
        try { AtmosphereProxy.HardSilenceAll(); } catch { /* ignore */ }
        try { EndlessClassicBgm.Stop(); } catch { /* ignore */ }
        try { FastDropAccelSfx.Stop(); } catch { /* ignore */ }
        try { GoldRecycleCollectSfx.Stop(); } catch { /* ignore */ }
        try { MitBitSfxRuntime.StopAll(); } catch { /* ignore */ }
    }
    
    public static void FlyMusic(){
        MusicManager.Instance.FlyMusic();
    }
    public static void newCombeMusic(int index){
        if (PlayerController.Instance != null && PlayerController.Instance.IsInClearFallChain)
            return;
        MusicManager.Instance.newCombeMusic(index);
    }
    public static void KillMusic(int index){
        if(ile.KillMusic()){
            MusicManager.Instance.KillMusic(index);
        };
    }
    public static void KillMusicFinale(int combo = -1)
    {
        if (MusicManager.Instance != null)
            MusicManager.Instance.KillMusicFinale(combo);
    }
    public static void DownMusic(){
        if (PlayerController.Instance != null && PlayerController.Instance.IsInClearFallChain)
            return;
         if(ile.DownMusic()){
            MusicManager.Instance.DownMusic();
        };
    }
    public static void DownMusic2(){
        MusicManager.Instance.DownMusic2();
    }
    public static void PauseGame()
    {
        if (PauseMenuUi.IsOpen)
            return;
        if (PauseMenuUi.CanOpen())
        {
            PauseMenuUi.Show();
            return;
        }
        if (TimerManager.Instance != null)
        {
            TimerManager.Instance.PauseGame();
        }
        UIManager.Instance.ShowOnly("pause");
        StatusContant.UPDATEFLAG = 2;
        MusicManager.Instance.musicMain.PauseGame();
    }
    
    public static void ClearAllFlying()
    {
        foreach (var img in flyingImages)
        {
            if (img != null)
                UnityEngine.Object.Destroy(img.gameObject);
               
        }
        flyingImages.Clear();
        Debug.Log("已清空并销毁所有飞行图片");
    }
    public static void ResumeGame(){
        if (PauseMenuUi.IsOpen)
        {
            PauseMenuUi.Resume();
            return;
        }
        if(TimerManager.Instance!=null){
           TimerManager.Instance.ResumeGame();
        }
        UIManager.Instance.ShowOnly("no");
        StatusContant.UPDATEFLAG=1;
        MusicManager.Instance.musicMain.ResumeGame();
    }
    public static void OverGame(){
        ClearAllFlying();
        StatusContant.UPDATEFLAG=2;
        StatusContant.FLAG=2;
        
        LevelManager.Instance.close();
        if(TimerManager.Instance!=null){
            TimerManager.Instance.StopTimer();
            TimerManager.Instance.ResumeGame();
        }
        
        DOTween.KillAll();
    }
}