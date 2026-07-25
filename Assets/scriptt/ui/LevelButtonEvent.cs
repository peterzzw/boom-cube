using UnityEngine;
using UnityEngine.EventSystems;

public class LevelButtonEvent : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, ISelectHandler, ISubmitHandler
{
    public int levelIndex;

    public void OnPointerEnter(PointerEventData eventData)
    {
        // LevelData data = SaveManager.GetLevelData();
        DynamicGridLayout.Instance.OnLevelButtonClicked(levelIndex);
        Debug.Log($"鼠标悬停：Level {levelIndex + 1}");
    }               

    public void OnPointerClick(PointerEventData eventData)
    {
        int unlockedLevel = SaveManager.GetMaxUnlockedLevel();
        if(unlockedLevel<levelIndex){
            return;
        }
        StatusContant.levelIndex = levelIndex + 1;
        UIManager.Instance.ShowOnly("ready");
        loadingGame();
        Debug.Log($"Enter 键确认：Level {levelIndex + 1}");
        Debug.Log($"鼠标点击：Level {levelIndex + 1}");
    }
    public void loadingGame()
    {
        LevelConfig config = LevelConfigLoader.Instance.GetLevel(StatusContant.levelIndex);
        StatusContant.levelConfig = config;
        GenerateLevel(StatusContant.levelIndex);
        StatusContant.cubeColor = GameUtils.GetRandomBrightColor();
        FakeLoadingBarManager.Instance.StartLoading();
        ChapterSceneRouter.SwitchForCurrentLevel(StatusContant.levelConfig.scene);
        LevelAtmosphereGate.ApplyForCurrentLevel();
        
        // FourStemMusicController.Instance.ExitIntense();
        AtmosphereProxy.LoadLevelTracks(StatusContant.levelConfig.music);  
    }
    public void GenerateLevel(int levelIndex)
    {   
        if(levelIndex>50){
           
        }else{
            
            int index = GameConfig.GetLevelScriptSlot(StatusContant.levelIndex);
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
    public void OnSelect(BaseEventData eventData)
    {
        Debug.Log($"Tab 选中：Level {levelIndex + 1}");
    }

    public void OnSubmit(BaseEventData eventData)
    {   
        
    }
}
