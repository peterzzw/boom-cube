using UnityEngine;
using TMPro;

public class FloatText : MonoBehaviour
{
    public float moveUpSpeed = 200f;
    public float swayAmplitude = 20f;
    public float swayFrequency = 3f;
    public float lifeTime = 1.2f;
    private float baseFontSize;

    public Transform FloatTextRoot;

    private TextMeshProUGUI tmp;
    private RectTransform rt;

    private Vector2 startPos;
    private float timer;
    private float randomSeed;

    void Awake()
    {
        tmp = GetComponent<TextMeshProUGUI>();
        rt = GetComponent<RectTransform>();
        randomSeed = Random.Range(0f, 100f);
        if (tmp != null)
            baseFontSize = tmp.fontSize;
    }

    public void Init(string text, int score, int combo,Transform worldTarget)
    {
        tmp.text = text;
        timer = 0;

        transform.SetParent(FloatTextRoot, false);

        if (worldTarget != null && TrySetWorldPosition(worldTarget))
        { }
        else
            startPos = rt.anchoredPosition;

        tmp.color = GetComboColor(combo);
        baseFontSize=tmp.fontSize;
        tmp.fontSize = baseFontSize*GetFontSize(score);
    }

    bool TrySetWorldPosition(Transform worldTarget)
    {
        if (FloatTextRoot == null || worldTarget == null) return false;

        Camera cam = Camera.main;
        if (cam == null) return false;

        RectTransform canvasRect = FloatTextRoot as RectTransform;
        Canvas canvas = FloatTextRoot.GetComponentInParent<Canvas>();
        Camera uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;

        Vector3 worldPos = worldTarget.position + Vector3.up * 0.6f;
        Vector3 screenPoint = cam.WorldToScreenPoint(worldPos);
        if (screenPoint.z < 0f) return false;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, screenPoint, uiCam, out Vector2 localPos))
            return false;

        localPos += new Vector2(Random.Range(-12f, 12f), Random.Range(-6f, 6f));
        rt.anchoredPosition = localPos;
        startPos = localPos;
        return true;
    }

    void Update()
    {
        timer += Time.deltaTime;

        float y = timer * moveUpSpeed;
        float x = Mathf.Sin(timer * 1.2f + randomSeed)
          * swayAmplitude
          * (1f - timer / lifeTime);

        rt.anchoredPosition = startPos + new Vector2(x*10, y*100);

        float alpha = Mathf.Lerp(1f, 0f, timer / lifeTime);
        tmp.color = new Color(tmp.color.r, tmp.color.g, tmp.color.b, alpha);

        if (timer >= lifeTime)
            Destroy(gameObject);
    }
     Color GetComboColor(int combo)
    {
        if (combo >= 8)
            return Color.red;
        else if (combo >= 5)
            return new Color(1f, 0.5f, 0f); // orange
        else if (combo >= 3)
            return Color.cyan;
        else if (combo >= 2)
            return Color.green;
        else
            return Color.white;
    }

    // 🔢 Score → 字体大小
    float GetFontSize(int score)
    {
        if (score >= 20)
            return 3f;
        else if (score >= 10)
            return 2f;
        else if (score >= 5)
            return 1.5f;
        else
            return 1f;
    }
}