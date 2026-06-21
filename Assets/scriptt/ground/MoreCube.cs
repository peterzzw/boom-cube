using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class  MoreCube : MonoBehaviour
{
    public GameObject c1; 
    public List<int> bleeds = new List<int> { 0, 0, 0, 0 };
    public int bleedLength = 1;
    public List<GameObject> cutCubes = new List<GameObject>();
    private int frameCounter = 0;
    public static MoreCube Instance { get; private set; }
    // Start is called before the first frame update
    void Start()
    {
        cutCubes.Add(c1);
    }
    private void Awake()
    {
        Instance = this;
    }    
    public List<GameObject>  getCutCubes(){
        // List<GameObject> list = new List<GameObject>();
        // for (int j = 0; j < cutCubes.Count;j++)
        // {
        //     if(StatusContant.bleedLength>j){
        //         list.Add(cutCubes[j]);
        //     }
        // }
        return cutCubes;
    }
    public void LessBleed(){
        // bleedLength=0;
        // if(StatusContant.bleedLength>1){
        //     StatusContant.bleedLength--;
        // }        
        // for (int j = 0; j < cutCubes.Count;j++)
        // {
        //     if(StatusContant.bleedLength>j){
        //         cutCubes[j].transform.parent.gameObject.SetActive(true);
        //     }else{
        //         cutCubes[j].transform.parent.gameObject.SetActive(false);
        //     }
            
        // }
        // transform.parent.gameObject.SetActive(false);
        // if(code==1){
        //     c1.transform.DOScale(Vector3.zero, 1f);
        // }
        
    }
    public void reStart(){
        // isRunning = true;
        // bleedLength=0;
        // if(StatusContant.bleedLength<4){
        //     StatusContant.bleedLength++;
        //         for (int j = 0; j < bleeds.Count;j++)
        //         {
        //             if(j<StatusContant.bleedLength){
        //                 cutCubes[j].transform.parent.gameObject.SetActive(true);
        //             }else{
        //                 cutCubes[j].transform.parent.gameObject.SetActive(false);
        //             }
        //         }
        // }
        // if(StatusContant.bleedLength>3){
        //     StatusContant.bleedLength=3;
        // }
    }
    void AddBleed(){
        // if(!isRunning){
        //     return;
        // }
        // if(bleedLength<100){
        //     bleedLength++;
        // }else{
        //     isRunning = false;
        // }
        
        // for (int i = 0; i < bleeds.Count; i++)
        // {
        //     if(i<=StatusContant.bleedLength){    
        //         // if(bleeds[i]<100){
        //         //     bleeds[i] += 1;
        //         // }else{
        //         //     bleedLength=i+2;
        //         // }
                
        //         cutCubes[i].transform.localScale = new Vector3(bleedLength/100f, bleedLength/100f, bleedLength/100f);
        //     }
            
        // }
    }
    // Update is called once per frame
    void Update()
    {
        // frameCounter++;
        // // StatusContant.bleedLength = bleedLength-1;
        // if (frameCounter >= 10)
        // {
        //     AddBleed();
        //     frameCounter = 0; // 重置计数器
        // }
    }
}
