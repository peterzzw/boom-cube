using System.Collections;
using System.Collections.Generic;
using UnityEngine;
 using TMPro;

public class PowerManage : MonoBehaviour
{
    public float duration = 5f;
    public float maxWidth = 300f;

    private float elapsedTime = 0f;
    private RectTransform rectTransform;
    public bool isRunning = false;
    public TextMeshProUGUI powerText; // 拖到 Inspector 中
   

    void Start()
    {
        rectTransform = GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            rectTransform.sizeDelta = new Vector2(0, rectTransform.sizeDelta.y);
            isRunning = true;
        }
    }
    public void reStart(){
        elapsedTime = 0f;
        isRunning = true;
    }
     void UpdatePowerText()
    {
        if (powerText != null)
        {
            powerText.text = "" + StatusContant.CREATECUBENUM.ToString();
        }
    }
    public void lessNum(){
        elapsedTime=0;
        StatusContant.CREATECUBENUM-=2;
        if(StatusContant.CREATECUBENUM<0){
            StatusContant.CREATECUBENUM=0;
        }
        UpdatePowerText();
    }
    void Update()
    {
        if (!isRunning || rectTransform == null)
            return;

        elapsedTime += Time.deltaTime;
        float percent = Mathf.Clamp01(elapsedTime / duration);
        float currentWidth = maxWidth * percent;

        rectTransform.sizeDelta = new Vector2(currentWidth, rectTransform.sizeDelta.y);

        if (percent >= 1f)
        {
            isRunning = false;
            StatusContant.CREATECUBENUM+=2;
            UpdatePowerText();
            Debug.Log("进度完成");
        }
    }
}
