using UnityEngine;
using System.Collections.Generic;
public class ProgressTicksDrawer : MonoBehaviour
{
    public static ProgressTicksDrawer Instance { get; private set; }

    [Header("UI")]
    public RectTransform barRect;     // 进度条Rect
    public RectTransform tickRoot;    // 刻度父节点
    public GameObject tickPrefab;     // 刻度预制体

    public int[] segmentCounts = {2,1,2,1};  // 每段消除次数
    private List<float> ticks = new List<float>();
    private int currentStep = -1; // 初始未消除
    private void Awake()
    {
        // 单例检查
        if (Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
            return;
        }

        Instance = this;
    }
    void Start()
    {
        // GenerateTicks();
        // DrawTicks();
    }
    /// <summary>
    /// 绘制刻度
    /// </summary>
    /// <param name="growth">每段每次增长量数组，例如 new float[]{0.08f,0.3f,0.2f,0.2f}</param>
    public void GenerateTicks()
    {
        ticks.Clear();
        float start = 0f;

        for (int i = 0; i < segmentCounts.Length; i++)
        {
            int count = segmentCounts[i];
            float segmentLength = 0.25f;
            float step = segmentLength / count;

            for (int j = 1; j <= count; j++)
            {
                float t = start + step * j;
                ticks.Add(t);
            }

            start += segmentLength;
        }
    }
    public void DrawTicks()
    {
        for (int i = tickRoot.childCount - 1; i >= 0; i--)
        {
            Destroy(tickRoot.GetChild(i).gameObject);
        }
        float width = barRect.rect.width;

        float[] bigTicks = {0,0.25f, 0.5f, 0.75f, 1f};

        foreach (float t in ticks)
        {
            bool nearBigTick = false;

            foreach (float b in bigTicks)
            {
                if (Mathf.Abs(t - b) < 0.02f) // 接近大刻度
                {
                    nearBigTick = true;
                    break;
                }
            }

            if (nearBigTick)
                continue;

            GameObject tick = Instantiate(tickPrefab, tickRoot);
            tick.SetActive(true);
            RectTransform rt = tick.GetComponent<RectTransform>();

            rt.anchorMin = rt.anchorMax = new Vector2(0, 0.5f);
            rt.anchoredPosition = new Vector2(width * t - 5, 0);
        }
    }
    public void SetProgressDirect(float targetProgress)
    {
        
        // 找最近的刻度
        float minDiff = Mathf.Abs(ticks[0] - targetProgress);
        int nearestIndex = 0;

        for (int i = 1; i < ticks.Count; i++)
        {
            float diff = Mathf.Abs(ticks[i] - targetProgress);

            if (diff < minDiff)
            {
                minDiff = diff;
                nearestIndex = i;
            }
        }

        currentStep = nearestIndex;
    }
}