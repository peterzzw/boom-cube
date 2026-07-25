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
    public static void PlayBoom(List<GameObject> list, int combo = 1, int lineCount = 1){
        if (!Level1.IsClearTutorialRunning)
        {
            GameUtils.ShowBlockClearScore(list.Count, 1, combo, lineCount);
            if (list.Count > 0 && Score2Manager.Instance != null)
                Score2Manager.Instance.AddScore(list.Count);
        }
        PowerUI.Instance?.OnBlocksEliminated(list.Count);
        ile.PlayBoom(list);
        AchievementManager.Instance.AddProgress(AchievementType.ClearCount,list.Count/10);
    }
    public static void PlayDownMusic1(){
        if (PlayerController.Instance != null && PlayerController.Instance.IsInClearFallChain)
            return;
        ile.PlayDownMusic1();
        // MusicManager.Instance.PlayDownMusic1();
    }
    public static void ShakeMusic(){
        MusicManager.Instance.ShakeMusic();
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
        MusicManager.Instance.donotMusic();
    }
    public static void xiyinEndMusic(){
        // 消除/下落链不再播放吸引音效（clipXiyin）
    }
    public static void CountdownMusic(){
        MusicManager.Instance.CountdownMusic();
    }
    public static void StopAll(){
        MusicManager.Instance.StopAll();
        MistyForestAmbientBgm.NotifyGameplayEnded();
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