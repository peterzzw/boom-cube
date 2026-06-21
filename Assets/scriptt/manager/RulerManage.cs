using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
public class RulerManage : MonoBehaviour
{
    
    public Material baseMaterial;     // 用来克隆的基础材质
    private int indexTemp=0;
    public GameObject playerController;
    private Image imagebg;
    private Color endColor= new Color(58f/255f, 9f/255f, 26f/255f);
    private float lecveTime = 0; 
    void Start()
    {
        Transform targetbg = FindChildByName("bg");
        imagebg = targetbg.GetComponent<Image>();
        for(int i=1;i<11;i++){
            string ste = "Im" + i; // "Cube5"
            Transform target = FindChildByName(ste);
            Image image = target.GetComponent<Image>();

            // 克隆材质并赋值
            Material newMat = new Material(baseMaterial);
            Color semiTransparentRed = new Color(1f, 1f, 1f, .8f); // 红色，50%透明
            newMat.color = semiTransparentRed;

            // 给 Renderer 单独设置这个材质实例
            // GetComponent<Renderer>().material = newMat;
        }
        
    }
    void Update(){
        
        if(lecveTime==0){
            lecveTime=0;
            // PlayerController p = playerController.GetComponent<PlayerController>();
            // p.yCubeDownFlag=1;
            // p.changeDoomCubeType();
            chengeLeve();
        }else{
            lecveTime--;
        }
        changeHeightTish();
    }
    private void changeHeightTish(){
        Transform targetbg = FindChildByName("bg");
        Transform target = targetbg.Find("reset");
        float height = lecveTime/1000f;
        target.localScale = new Vector3(1f, height, 1f); // 向上放大20%
    }
    public void ChangeCountdown(bool flag){
        if(flag){
            lecveTime=1000f;
        }else{
            lecveTime=0f;
        }
        
    }
    private void chengeLeve(){
        
        
        Color c = Color.red;
       
        imagebg.color = c;  // 将图片的颜色设置为红色
        imagebg.DOColor(endColor, .5f);
        for(int i=1;i<11;i++){
            string ste = "Im" + i; // "Cube5"
            Transform target = FindChildByName(ste);
            Image image = target.GetComponent<Image>();
            
            if (target != null)
            {
                if(indexTemp==i){
                   
                    image.DOColor(c, 1f);

                    // 动画改变尺寸（RectTransform 大小）
                    image.rectTransform.DOSizeDelta(new Vector2(60, 5), 1f);
                    // Vector3 newScale = new Vector3(2f, .1f, .1f);
                    // image.DOScale(newScale, 1f).SetEase(Ease.OutBack); // 放大2倍
                    // mat.color = new Color(1f, 1f,1f, 1f); // 半透明蓝色
                }else{
                    image.DOColor(Color.white, 1f);

                    // 动画改变尺寸（RectTransform 大小）
                    image.rectTransform.DOSizeDelta(new Vector2(30, 2), 1f);
                    // Vector3 newScale = new Vector3(.5f, .05f, .05f);
                    // target.DOScale(newScale, 1f).SetEase(Ease.OutBack); // 放大2倍
                    // mat.color = new Color(1f, 1f, 1f, .8f); // 半透明蓝色
                }
                
            }
            else
            {
                Debug.Log("未找到该子节点！");
            }
        }
    }
    public void ChangeLineVal(int index){
        //if(indexTemp == index){
            return;
        //}
        imagebg.color = Color.red;  // 将图片的颜色设置为红色
        
        Color c = Color.red;
        if(indexTemp > index){
            c = Color.green;
        }
        imagebg.color = c;  // 将图片的颜色设置为红色
        imagebg.DOColor(endColor, .5f);
        for(int i=1;i<11;i++){
            string ste = "Im" + i; // "Cube5"
            Transform target = FindChildByName(ste);
            Image image = target.GetComponent<Image>();
            
            if (target != null)
            {
                if(index==i){
                   
                    image.DOColor(c, 1f);

                    // 动画改变尺寸（RectTransform 大小）
                    image.rectTransform.DOSizeDelta(new Vector2(60, 5), 1f);
                    // Vector3 newScale = new Vector3(2f, .1f, .1f);
                    // image.DOScale(newScale, 1f).SetEase(Ease.OutBack); // 放大2倍
                    // mat.color = new Color(1f, 1f,1f, 1f); // 半透明蓝色
                }else{
                    image.DOColor(Color.white, 1f);

                    // 动画改变尺寸（RectTransform 大小）
                    image.rectTransform.DOSizeDelta(new Vector2(30, 2), 1f);
                    // Vector3 newScale = new Vector3(.5f, .05f, .05f);
                    // target.DOScale(newScale, 1f).SetEase(Ease.OutBack); // 放大2倍
                    // mat.color = new Color(1f, 1f, 1f, .8f); // 半透明蓝色
                }
                
            }
            else
            {
                Debug.Log("未找到该子节点！");
            }
        }
        indexTemp = index;
    }
    Transform FindChildByName(string childName)
    {
        return transform.Find(childName);
        // foreach (Transform child in transform)
        // {
        //     if (child.name == childName)
        //     {
        //         return child;
        //     }
        // }
        // return null; // 没找到
    }
}
