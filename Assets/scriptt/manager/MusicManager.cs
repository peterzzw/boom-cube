using System.Collections.Generic;
// using OpenCover.Framework.Model;
using UnityEngine;

public class MusicManager : MonoBehaviour
{
    public AudioSource audioSource;          // 负责播放的音源
    public AudioClip[] musicClips;           // 拖入多个音乐
    private int currentIndex = 0;
    // public PlayerController playerController;
    public Transform parentTransform;
    MusicAnalyzer21 musicAnalyzer11;
    MusicAnalyzer12 musicAnalyzer12;
    public MusicMain musicMain;
    List<GameObject> list = new List<GameObject>();
    Dictionary<int, GameObject> cubeMap = new Dictionary<int, GameObject>();
    // Dictionary<int, Class> classMap = new Dictionary<int, Class>();
    GameObject musics;
    public static MusicManager Instance;

    void Awake()
    {
        Instance = this;
    }
    void Start()
    {
        // GameObject playerObj2 = GameObject.FindWithTag("Player");
        
        // if (playerObj2 != null)
        // {
        //     playerController = playerObj2.GetComponent<PlayerController>();
        // }
        // else
        // {
        //     Debug.LogError("找不到名为 'Player2' 的物体！");
        // }
        musics = GameObject.FindWithTag("musics");
        // musicAnalyzer11 = music11.GetComponent<MusicAnalyzer11>();
        
        
    }
    public void PlayDownMusic1(){
        musicMain.PlayDownMusic1();
    }
    public void donotMusic(){
        if (musicMain != null)
            musicMain.donotMusic();
    }
    public void PlayDownBoom(){
        musicMain.PlayDownBoom();
    }
    public void changeCubeMusic(){
        musicMain.changeCubeMusic();
    }
    public void vectoryRedeyMusic()
    {
        musicMain.vectoryRedeyMusic();
    }
    public void speedDownMusic(){
        musicMain.speedDownMusic();
    }
    public void PlayDownMusic2(int key){
        // 落地统一走赛博音效；旧分轨 MusicInterface 仅作兜底
        if (musicMain != null)
        {
            musicMain.PlayDownMusic1();
            return;
        }
        if (musics == null) return;
        foreach (Transform  child in musics.transform)
        {
            MusicInterface[] playables = child.GetComponents<MusicInterface>();
            foreach (var p in playables)
            {
                if(key==p.id){
                    p.PlayDownMusic2();
                }
            }
        }
    }
    public void KillflyMusic(int key){
        if (PlayerController.Instance != null && PlayerController.Instance.IsInClearFallChain)
            return;
        // musicMain.KillflyMusic();
    }
    public void DefeatMusic(){
        musicMain.DefeatMusic();
    }
    public void VectoryBoomMusic(){
        musicMain.vectoryBoomMusic();
    }
    
    public void VctoryMusic(){
        // 成功配音改由胜利面板动画驱动；保留空实现以免旧调用报错
        if (musicMain != null)
            musicMain.VctoryMusic();
    }

    public void VictoryUiFall()
    {
        if (musicMain != null) musicMain.VictoryUiFall();
    }

    public void GuidePopupAppear()
    {
        if (musicMain != null) musicMain.GuidePopupAppear();
    }

    public void GuidePopupFly()
    {
        if (musicMain != null) musicMain.GuidePopupFly();
    }

    public void WallUnlockPulse(int index)
    {
        if (musicMain != null) musicMain.WallUnlockPulse(index);
    }

    public void WallUnlockVanish()
    {
        if (musicMain != null) musicMain.WallUnlockVanish();
    }

    public void VictoryUiLand()
    {
        if (musicMain != null) musicMain.VictoryUiLand();
    }

    public void ScoreFlyWhoosh(bool gold = false)
    {
        if (musicMain != null) musicMain.ScoreFlyWhoosh(gold);
    }

    public void ScoreFlyPlus(bool gold = false)
    {
        if (musicMain != null) musicMain.ScoreFlyPlus(gold);
    }

    public void ScoreFlyRoll(bool gold = false)
    {
        if (musicMain != null) musicMain.ScoreFlyRoll(gold);
    }

    public void ScoreFlyPunch(bool gold = false)
    {
        if (musicMain != null) musicMain.ScoreFlyPunch(gold);
    }

    public void ScoreFlyDrop()
    {
        if (musicMain != null) musicMain.ScoreFlyDrop();
    }

    public void AchievementStamp(int index = 0)
    {
        if (musicMain != null) musicMain.AchievementStamp(index);
    }

    public void VictoryUiJoyTheme()
    {
        if (musicMain != null) musicMain.VictoryUiJoyTheme();
    }
    public void NoWayMusic(){
        musicMain.NoWayMusic();
    }
    public void ButtonChioseMusic(){
        ButtonHoverMusic();
    }

    public void ButtonHoverMusic()
    {
        if (musicMain != null) musicMain.ButtonHoverMusic();
    }

    public void ButtonClickMusic()
    {
        if (musicMain != null) musicMain.ButtonClickMusic();
    }

    public void ButtonClickTapMusic()
    {
        if (musicMain != null) musicMain.ButtonClickTapMusic();
    }

    public void ShakeMusic(){
        musicMain.ShakeMusic();
    }
    public void CollapseFallMusic(){
        musicMain.CollapseFallMusic();
    }
    public void MergeFallMusic(){
        if (musicMain != null)
            musicMain.MergeFallMusic();
    }
    public  void xiyinEndMusic(){
        musicMain.xiyinEndMusic();
    }
    public  void newCombeMusic(int index){
        if (PlayerController.Instance != null && PlayerController.Instance.IsInClearFallChain)
            return;
        musicMain.newCombeMusic(index);
    }
    
    public void CountdownMusic(){
        musicMain.CountdownMusic();
    }
    public void CountdownTickMusic(float pitch = 1f){
        musicMain.CountdownTickMusic(pitch);
    }
    public void CountdownGoMusic(){
        musicMain.CountdownGoMusic();
    }
    public void FlyMusic(){
        musicMain.FlyMusic();
    }
    public void GetScoreMusic(){
        musicMain.GetScoreMusic();
    }
    public void BlockbreakingMusic(){
        if (PlayerController.Instance != null && PlayerController.Instance.IsInClearFallChain)
            return;
        musicMain.BlockbreakingMusic();
    }
    public  void DownMusic(){
        musicMain.DownMusic();
    }
    public void StopAll(){
        musicMain.stopAllAudio();
    }
    public  void DownMusic2(){
        musicMain.PlayDownMusic2();
    }
    public void KillMusic(int index){
        // foreach (Transform  child in musics.transform)
        // {
        //     MusicInterface[] playables = child.GetComponents<MusicInterface>();
        //     foreach (var p in playables)
        //     {
        //         if(key==p.id){
        //             p.KillMusic();
        //         }
        //     }
        // }
        musicMain.KillMusic(index);
    }
    public void KillMusicFinale(int combo = -1)
    {
        if (musicMain != null)
            musicMain.KillMusicFinale(combo);
    }
    public void PlayBoomMusic(int key){
        foreach (Transform  child in musics.transform)
        {
            MusicInterface[] playables = child.GetComponents<MusicInterface>();
            foreach (var p in playables)
            {
                if(key==p.id){
                    p.PlayBoomMusic();
                }
            }
        }
    }
    public void PlayMoveMusic(int key){
        foreach (Transform  child in musics.transform)
        {
            MusicInterface[] playables = child.GetComponents<MusicInterface>();
            foreach (var p in playables)
            {
                if(key==p.id){
                    p.PlayMoveMusic();
                }
            }
        }
    }
    public void nextPlay(int key){
        foreach (Transform  child in musics.transform)
        {
            MusicInterface[] playables = child.GetComponents<MusicInterface>();
            foreach (var p in playables)
            {
                if(key==p.id){
                    p.PlayAllAudio();
                }else{
                    p.stopAllAudio();
                }
                
            }
        }
    }
    
  
}
