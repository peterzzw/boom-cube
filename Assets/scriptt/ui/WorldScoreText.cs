using UnityEngine;
using TMPro;
using DG.Tweening;

public class WorldScoreText : MonoBehaviour
{
    public TextMeshPro text;

    float lifeTime = 0.6f;

    void Awake()
    {
        if (text == null)
            text = GetComponent<TextMeshPro>();
    }

    public void Init(int score, Color color)
    {
        text.text = "+" + score;
        text.color = color;

        // 🔥 上浮
        transform.DOMoveY(transform.position.y , lifeTime);

        // 🔥 淡出
        text.DOFade(0f, lifeTime);

        // 🔥 稍微放大一下更爽
        transform.DOScale(transform.localScale * 1.2f, 0.2f)
            .SetLoops(2, LoopType.Yoyo);

        // 🔥 自动销毁
        Destroy(gameObject, lifeTime);
    }

    void LateUpdate()
    {
        // ✅ 始终朝向相机
        if (Camera.main != null)
        {
            transform.forward = Camera.main.transform.forward;
        }
    }
}