using UnityEngine;

public class DrumMaterialResponder : MonoBehaviour
{
    public Renderer targetRenderer;

    [Header("鼓点位移高度")]
    public float beatMoveHeight = 0.35f;

    [Header("衰减速度")]
    public float fadeSpeed = 8f;

    private Vector3 baseLocalPos;
    private float currentBoost = 0f;

    void Start()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponent<Renderer>();

        // 记录初始本地位置
        baseLocalPos = transform.localPosition;
    }

    public void OnBeat()
    {
        // 鼓点瞬间给一个位移脉冲
        currentBoost = beatMoveHeight;
    }

    void Update()
    {
        // 衰减
        currentBoost = Mathf.Lerp(currentBoost, 0f, Time.deltaTime * fadeSpeed);

        // 只在 Y 轴起伏
        Vector3 pos = baseLocalPos;
        pos.z -= currentBoost;

        transform.localPosition = pos;
    }
}
