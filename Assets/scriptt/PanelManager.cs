using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class PanelManager : MonoBehaviour
{
//     public Transform panel;  // 你的面板对象
//     private float originalYPos;  // 面板的原始 Y 位置
//     public float duration = 1f;  // 动画持续时间

//     public void ScaleTo(float height)
//     {
//         // Vector3 targetScale = new Vector3(height, 1f,1f);
//         // transform.DOScale(targetScale, duration)
//         //     .SetEase(Ease.InOutQuad);  // 缓动效果
//         // 记录当前的缩放比例
//         float currentHeight = panel.localScale.y;

//         // 计算面板的偏移量（保持底部位置不变）
//         float heightDifference = targetHeight - currentHeight;
//         Vector3 newPosition = panel.localPosition;
//         newPosition.y -= heightDifference * 0.5f;  // 通过调整 y 坐标来补偿高度变化

//         // 动画：只改变 Y 轴的缩放，底部位置保持不变
//         panel.DOScaleY(targetHeight, 1f).SetEase(Ease.InOutQuad);
//         panel.DOLocalMove(newPosition, 1f).SetEase(Ease.InOutQuad);
//     }
    public Transform panel;  // 你的面板对象
    private float originalYPos;  // 面板的原始 Y 位置

    void Start()
    {
        // 保存面板的原始 Y 坐标
        originalYPos = panel.localPosition.y;

        // 设置初始大小
        // panel.localScale = new Vector3(1, 1, 1);

        // 开始动画时，底部位置不变，缩放高度
        ScaleTo(.0f,1f);
    }

    // 传入高度值进行缩放，底部保持不变
    public void ScaleTo(float targetHeight,float time=.5f)
    {
        // 记录当前的缩放比例
        // float currentHeight = panel.transform.position.y;
        // float currentScalc = panel.transform.localScale.x;

        // // 计算面板的偏移量（保持底部位置不变）
        // float heightDifference = targetHeight - currentHeight;
        // Vector3 newPosition = panel.transform.position;
        // newPosition.y -= heightDifference * 0.5f;  // 通过调整 y 坐标来补偿高度变化

        float t = Mathf.Clamp01(targetHeight); // 归一化高度到 0-1
        Color color = Color.Lerp(Color.white, Color.black, t);
        GetComponent<Renderer>().material.color = Color.black;
        // 动画：只改变 Y 轴的缩放，底部位置保持不变
        panel.DOScaleX(targetHeight, time).SetEase(Ease.InOutQuad);
        float currentScalc = panel.transform.localScale.x;
        Vector3 newPosition = new Vector3((1-targetHeight)*5, originalYPos, 0);
        panel.DOLocalMove(newPosition, time).SetEase(Ease.InOutQuad);
    }
}
