using UnityEngine;
using DG.Tweening;
using System.Collections.Generic;

public class FlyingBlockManager : MonoBehaviour
{
    public static FlyingBlockManager Instance;

    [Header("方块预制体")]
    public GameObject blockPrefab;

    [Header("动画参数")]
    public float flyDuration = 0.5f;
    public float scaleDuration = 0.5f;
    public Ease flyEase = Ease.OutQuad;
    public Ease scaleEase = Ease.OutBack;

    private void Awake()
    {
        // 单例
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>
    /// 创建方块并飞向目标位置
    /// </summary>
    public GameObject SpawnAndFly( Vector3 targetPos, Vector3 targetScale)
    {
        Vector3 startPos = new Vector3(5f, 0f, 5f);
        if (blockPrefab == null) return null;

        // 复制方块
        GameObject block = Instantiate(blockPrefab, startPos, Quaternion.identity, transform);

        block.SetActive(true);
        // 动画位置
        block.transform.DOMove(targetPos, flyDuration).SetEase(flyEase);

        // 动画缩放
        block.transform.DOScale(targetScale, scaleDuration).SetEase(scaleEase).OnComplete(() =>
        {
            // 动画结束后可以做替换或者销毁
            // Destroy(block);
        });
        return block;
    }

    /// <summary>
    /// 批量生成方块并飞向目标位置列表
    /// </summary>
    public void SpawnAndFlyBatch(List<Vector3> startPositions, List<Vector3> targetPositions, Vector3 targetScale)
    {
        int count = Mathf.Min(startPositions.Count, targetPositions.Count);
        for (int i = 0; i < count; i++)
        {
            SpawnAndFly( targetPositions[i], targetScale);
        }
    }
}
