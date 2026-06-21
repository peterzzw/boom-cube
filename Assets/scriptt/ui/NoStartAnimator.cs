using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using DG.Tweening;
public class NoStartAnimator : MonoBehaviour
{
    private TextMeshProUGUI myText;
    public static NoStartAnimator Instance { get; private set; }

    void Start(){
        Instance = this;
    }
    void Awake()
    {
        // 自动获取绑定的 TMP_Text 组件
        
        
    }
    public void hideOrShowMmp(bool flag){
        transform.gameObject.SetActive(flag);
    }
    public void PlayRedFade()
    {   
        transform.gameObject.SetActive(true);
        transform.localScale = Vector3.one * 2f;

        // 在 1 秒内从 2 倍缩放到 1 倍（缓动效果）
        transform.DOScale(Vector3.one, 1f).SetEase(Ease.OutQuad);
    }
}




