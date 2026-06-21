using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
public class FollowUI : MonoBehaviour
{
    public RectTransform targetUI;
    public Camera uiCamera;
    public GameObject flyingObject;
    private float explosionRadius = 10f;      // 爆炸半径
    public float speed = 1f;

    private float depthZ;
    private int status=0;

    void Start()
    {
        // 记录初始的Z深度（基于摄像机到当前物体的距离）
        depthZ = uiCamera.WorldToScreenPoint(transform.position).z;
        Sequence sequence = DOTween.Sequence();
        Vector3 randomDirection = Random.insideUnitSphere * explosionRadius;
        Vector3 targetPos = transform.position + randomDirection;

        // 1. 方块爆炸时逐渐变大 (爆炸效果)
        // sequence.Append(cube.transform.DOScale(Vector3.one * 2f, explodeDuration).SetEase(Ease.OutBack));

        // 2. 同时飞向随机位置
        sequence.Join(transform.DOMove(targetPos, 1f).SetEase(Ease.OutBack));

        // 3. 旋转动画（可选）
        sequence.Join(transform.DORotate(Vector3.one * 360f, 1f, RotateMode.LocalAxisAdd));

        // 4. 在爆炸动画结束后，飞向 UI 动画
        sequence.AppendCallback(() =>
        {
            status=1;
        });
    }

    void Update()
    {
        if(status==1){
            Vector3 screenPos = RectTransformUtility.WorldToScreenPoint(null, targetUI.position);
            // // 获取飞行对象在屏幕上的 Z 深度
            float objectScreenZ = uiCamera.WorldToScreenPoint(transform.position).z;

            // // 获取 UI 元素在屏幕中的位置（中心点）
            // Vector2 screenPos = RectTransformUtility.CalculateRelativeRectTransformBounds(scoreUI).center;
            Vector3 worldTarget = uiCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, objectScreenZ));
            // 每帧都重新计算 UI 的世界位置
            // Vector3 screenPos = RectTransformUtility.WorldToScreenPoint(uiCamera, targetUI.position);
            // Vector3 worldTarget = uiCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, depthZ));

            // 朝目标插值移动
            transform.position = Vector3.Lerp(transform.position, worldTarget, Time.deltaTime * speed);
        }
        
    }
}