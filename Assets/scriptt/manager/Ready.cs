using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Linq;
public class Ready : MonoBehaviour
{                       
    public TextMeshProUGUI myText; // 目标文本
    public TextMeshProUGUI fixText; // 目标文本
    public GameObject lessObj;
    public GameObject UIprogess;
    public GameObject scoreObject;
    public GameObject remarkeFail;
    public GameObject speedSwitch;
    
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log(656);
    }
   
    public void GenerateLevel(int levelIndex)
    {   
        if(levelIndex>50){
           
        }else{
            
            int index = GameConfig.LEVEL_STAR_LEVEL[StatusContant.levelIndex-1];
            if (index >= 0 && index < LevelDataGenerator.LevelGenerators.Length)
            {
                LevelDataGenerator.LevelGenerators[index]();  // 动态调用
            }
            else
            {
                Debug.LogError("关卡索引超出范围！");
            }
        }
        
    }
    // public void Onloading()
    // {
        
    //     PowerUI.Instance.reset();
    //     LevelConfig config = LevelConfigLoader.Instance.GetLevel(StatusContant.levelIndex);
    //     StatusContant.levelConfig = config;
    //     FakeLoadingBarManager.Instance.StartLoading();
    //     SceneSwitcher.Instance.SwitchScene(StatusContant.levelConfig.scene);
        
    //     // FourStemMusicController.Instance.ExitIntense();
    //     AtmosphereProxy.LoadLevelTracks(StatusContant.levelConfig.music);
       
        
    //     // FakeLoadingBarManager.Instance.OnLoadingComplete();
    //     Debug.Log(6666666666);
        
    // }
    void OnEnable(){
    //     if (ProgressUI.Instance != null){
    //         ProgressUI.Instance.SetProgress(0);
    //     }
        
        // GenerateLevel(StatusContant.levelIndex);
        
    //     UIprogessHideOr();
    //     int index = 0;
    //     index = GameConfig.LEVEL_STAR_LEVEL[StatusContant.levelIndex-1]; 
        
    //     int unlockedLevel = SaveManager.GetMaxUnlockedLevel();
    //     StatusContant.cubeColor = GameUtils.GetRandomBrightColor();
    //     string key = "Info_LevelRemark_" + index.ToString();  // "LEVEL 23"
    //     if(myText!=null){
    //         myText.text = LocalizationManager.GetText(key,StatusContant.levelInfoDatas.Cast<object>().ToArray()).ToString();
    //     }
    //     if(fixText!=null){
    //         fixText.text = LocalizationManager.GetText("Info_LevelGetStart",StatusContant.payLevel);
    //     }
    //    if (NoStartAnimator.Instance != null){
    //        NoStartAnimator.Instance.hideOrShowMmp(false);
    //     }
        
    //     if(StatusContant.levelIndex>StatusContant.payLevel){
    //         if(unlockedLevel+1==StatusContant.levelIndex){
    //             lessObj.SetActive(true);
    //         }else{
    //             lessObj.SetActive(false);
    //         }
            
            
    //     }else{
    //         if(lessObj!=null){
    //             lessObj.SetActive(false);
    //         }
    //     }   
    //     if(StatusContant.levelIndex>50){
    //          if(lessObj!=null){
    //             lessObj.SetActive(false);
    //         }
    //     } 
    //     scoreObject.SetActive(false);
    //     remarkeFail.SetActive(false);
    //     if(StatusContant.payLevel>StatusContant.levelIndex){
    //         scoreObject.SetActive(false);
    //         speedSwitch.SetActive(false);
    //     }
    //     Debug.Log(777);
        // StartCoroutine(StartCountdown());
    }
    public void StartNextGame(){
        //  StartCoroutine(StartCountdown());
    }
    
    void Update()
    {
        
    }
}
