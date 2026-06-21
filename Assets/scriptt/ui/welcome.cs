using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;
using UnityEngine.UIElements;
public class welcome : MonoBehaviour
{
    public TextMeshProUGUI welcomeText;
    private CanvasGroup canvasGroup;
    public void MoveRight()
    {
        Debug.Log("S6666666666666666666e");
        
    }
    void Start()
    {
        SaveManager.Load();
        // LocalizationManager.LoadLanguage(Language.English);
//         var uiDoc = GetComponent<UIDocument>();
// var root = uiDoc.rootVisualElement;

//         root.style.display = DisplayStyle.None;   // 隐藏
    //     // 添加CanvasGroup用于控制透明度
    //     canvasGroup = welcomeText.GetComponent<CanvasGroup>();
    //     if (canvasGroup == null)
    //     {
    //         canvasGroup = welcomeText.gameObject.AddComponent<CanvasGroup>();
    //     }

    //     welcomeText.transform.localScale = Vector3.one * 0.8f; // 初始缩小
    //     canvasGroup.alpha = 0f; // 初始透明

    //     // 动画 Sequence
    //     Sequence seq = DOTween.Sequence();

    //     // 1. 淡入
    //     seq.Append(canvasGroup.DOFade(1f, 1f));

    //     // 2. 缩放弹跳效果
    //     seq.Join(welcomeText.transform.DOScale(3f, 1f).SetEase(Ease.OutBack));

    //     // 3. 缓缓回到1倍缩放
    //     seq.Append(welcomeText.transform.DOScale(1f, 0.3f).SetEase(Ease.InOutSine));
    //     seq.OnComplete(() =>{
    //         UIManager.Instance.ShowOnly("main");
    //     });
    }
}
