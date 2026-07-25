using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
public class Lianxi : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
     public void OnLoadGame()
    {
        StatusContant.levelIndex = 0;
        // UIManager.Instance.ShowOnly("ready");
        loadingGame();
    }
    public void loadingGame()
    {
        
        SceneSwitcher.Instance.SwitchScene(0);
        StatusContant.cubeColor = GameUtils.GetRandomBrightColor();
        GoButtonClicked();
        // SceneSwitcher.Instance.SwitchScene(StatusContant.levelConfig.scene);
        
        // // FourStemMusicController.Instance.ExitIntense();
        // AtmosphereProxy.LoadLevelTracks(StatusContant.levelConfig.music);  
    }
    public void GoButtonClicked(){
        // 
        // HideAlpha("ready");
        // LevelManager.Instance.LoadLevel(StatusContant.levelIndex);
        // Score2Manager.Instance.lessStartData();
     
                    
        UIManager.Instance.ShowOnly("no");
        LevelManager.Instance.LoadLevel2();
        LevelAtmosphereGate.ApplyForCurrentLevel();
        if (LevelAtmosphereGate.UsesDawnFogAtmosphere)
            MistyForestAmbientBgm.NotifyGameplayStarted();
             
    }
    

}
