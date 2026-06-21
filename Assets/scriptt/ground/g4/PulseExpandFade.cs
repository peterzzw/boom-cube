using UnityEngine;

public class PulseExpandFade : MonoBehaviour
{
    [Header("初始缩放")]
    public float startScaleX = .1f;
    public float startScaleZ = .1f;

    [Header("最大缩放")]
    public float endScaleX = 5f;
    public float endScaleZ = 5f;

    [Header("持续时间")]
    public float duration = 10f;

    [Header("材质")]
    public Material targetMaterial;

    private float timer = 0f;
    private bool playing = false;

    private Color startColor;
    private float startY;

    void Start()
    {
        startY = transform.localScale.y;

        if (targetMaterial != null)
            startColor = targetMaterial.GetColor("_BaseColor");

        // 初始化缩放
        transform.localScale = new Vector3(startScaleX, startY, startScaleZ);
    }

    void Update()
    {
        // 按 U 开始
        if (Input.GetKeyDown(KeyCode.U))
        {
            StartPulse();
        }

        if (!playing) return;

        timer += Time.deltaTime;
        float t = timer / duration;

        if (t > 1f)
        {
            playing = false;
            timer = 0f;

            transform.localScale = new Vector3(startScaleX, startY, startScaleZ);

            if (targetMaterial != null)
                targetMaterial.SetColor("_BaseColor", startColor);

            return;
        }

        // XZ 放大
        float scaleX = Mathf.Lerp(startScaleX, endScaleX, t);
        float scaleZ = Mathf.Lerp(startScaleZ, endScaleZ, t);

        transform.localScale = new Vector3(scaleX, startY, scaleZ);

        // 透明渐变
        if (targetMaterial != null)
        {
            Color c = startColor;
            c.a = Mathf.Lerp(startColor.a, 0f, t);
            targetMaterial.SetColor("_BaseColor", c);
        }
    }

    void StartPulse()
    {
        timer = 0f;
        playing = true;
    }
}