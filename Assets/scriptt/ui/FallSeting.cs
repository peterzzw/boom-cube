using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FallSeting : MonoBehaviour
{
    public GameObject b1;
    public GameObject b11;
    public GameObject b2;
    public GameObject b22;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    public void chengeFailType(int type){
        int unlockedLevel = SaveManager.GetMaxUnlockedLevel();
        // int unlockedLevel = SaveManager.GetMaxUnlockedLevel();
        if(unlockedLevel>=StatusContant.FailTypeLevel){
            StatusContant.FILDTYPE = type;
            if(type==1){
                b1.SetActive(false);
                b11.SetActive(true);
                b2.SetActive(true);
                b22.SetActive(false);
            }
            if(type==2){
                b1.SetActive(true);
                b11.SetActive(false);
                b2.SetActive(false);
                b22.SetActive(true);
                
            }
        }else{
            string info =  LocalizationManager.GetText("Dialog_NoChengeFail",StatusContant.FailTypeLevel).ToString();
            MusicManager.Instance.NoWayMusic();
            GameMessageManager.Instance.ShowMessage(info);
        }
        
    }
}
