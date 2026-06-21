using UnityEngine;
using TMPro;
using DG.Tweening;

public class FloatingPlusOne : MonoBehaviour
{
    public TextMeshProUGUI plusOneText;   // 绑定显示+1的文本
    public float floatDistance = 50f;     // 向上移动距离
    public float duration = 1f;           // 动画时长

    private Vector3 startPos;
    private Color startColor;

    void Awake()
    {
        if (plusOneText == null) plusOneText = GetComponent<TextMeshProUGUI>();
        startPos = plusOneText.rectTransform.localPosition;
        startColor = plusOneText.color;
        plusOneText.gameObject.SetActive(false);
    }

    /// <summary>
    /// 调用此方法，播放一次+1动画
    /// </summary>
    public void PlayPlusOne(int num)
    {
        plusOneText.gameObject.SetActive(true);
        plusOneText.text = "+"+num.ToString();

        // 还原初始状态
        plusOneText.rectTransform.localPosition = startPos;
        plusOneText.color = startColor;

        // DOTween 动画：往上飘 + 透明消失
        Sequence seq = DOTween.Sequence();
        seq.Append(plusOneText.rectTransform.DOLocalMoveY(startPos.y + floatDistance, duration));
        seq.Join(plusOneText.DOFade(0, duration));
        seq.OnComplete(() =>
        {
            plusOneText.gameObject.SetActive(false); // 播放完隐藏
        });
    }
}
