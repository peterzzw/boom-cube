using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class StarStampAnimator : MonoBehaviour
{
    public List<RectTransform> stars;  // 星星列表（按顺序放入）
    public float delayBetweenStars = 0.3f; // 每颗星星之间的延迟

    void Start()
    {
        // 测试：调用方法播放 3 颗星
        // PlayStampEffect(3);
    }

    public void PlayStampEffect(int starCount)
    {
         for (int i = 0; i < stars.Count; i++)
        {
            stars[i].gameObject.SetActive(false); // 隐藏所有
        }

        Sequence seq = DOTween.Sequence();

        for (int i = 0; i < starCount; i++)
        {
            int index = i;
            seq.AppendCallback(() =>
            {
                Transform star = stars[index];
                star.localScale = Vector3.one * 2f;  // 放大起始
                star.gameObject.SetActive(true);
                star.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack).OnComplete(()=>{
                    
                }); // 缩小回1，盖章感
                MainManager.PlayDownMusic1();
            });
            seq.AppendInterval(0.2f); // 星星间隔
        }
    }
}
