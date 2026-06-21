using UnityEngine;

public class FloatingBlocks : MonoBehaviour
{
    [Header("浮动参数")]
    public float floatAmplitude = 0.5f; // 浮动幅度
    public float floatFrequency = 1f;   // 浮动频率
    public bool randomPhase = true;     // 是否随机相位

    // 每个子方块的初始位置
    private Vector3[] initialPositions;
    // 每个子方块的相位偏移
    private float[] phaseOffsets;

    void Start()
    {
        int childCount = transform.childCount;
        initialPositions = new Vector3[childCount];
        phaseOffsets = new float[childCount];

        for (int i = 0; i < childCount; i++)
        {
            initialPositions[i] = transform.GetChild(i).localPosition;
            phaseOffsets[i] = randomPhase ? Random.Range(0f, Mathf.PI * 2f) : 0f;
        }
    }

    void Update()
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            float yOffset = Mathf.Sin(Time.time * floatFrequency + phaseOffsets[i]) * floatAmplitude;
            Vector3 newPos = initialPositions[i] + new Vector3(0, yOffset, 0);
            child.localPosition = newPos;
        }
    }
}
