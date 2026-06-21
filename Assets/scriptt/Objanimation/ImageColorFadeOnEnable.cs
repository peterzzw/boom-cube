using UnityEngine;
using UnityEngine.UI;

public class ImageColorFadeOnEnable : MonoBehaviour
{
    public Image img;

    public Color startColor = Color.white;
    public Color targetColor = Color.yellow;

    public float duration = 0.5f;

    float timer;
    bool playing;

    void Awake()
    {
        if (img == null)
            img = GetComponent<Image>();
    }

    void OnEnable()
    {
        // 每次激活重新开始
        timer = 0f;
        playing = true;
        img.color = startColor;
    }

    void Update()
    {
        if (!playing) return;

        timer += Time.deltaTime;
        float t = timer / duration;

        img.color = Color.Lerp(startColor, targetColor, t);

        if (t >= 1f)
        {
            img.color = targetColor;
            playing = false;
        }
    }
}