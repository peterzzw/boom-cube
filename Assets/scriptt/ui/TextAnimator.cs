using UnityEngine;
using TMPro;
using DG.Tweening;

public class TextAnimator : MonoBehaviour
{
    private TextMeshProUGUI myText;
    public static TextAnimator Instance { get; private set; }
    void Awake()
    {
        // 自动获取绑定的 TMP_Text 组件
        Instance = this;
        myText = GetComponent<TextMeshProUGUI>();
        Color c = myText.color;
        c.a = 0f;
        myText.color = c;
    }

    public void PlayRedFade(string text)
    {
        myText.text = text;
        if (myText == null) return;

        // 先变红
        myText.color = Color.red;

        // 再淡出到透明
        myText.DOFade(0f, .5f)
                .SetDelay(.5f) // 延迟 1 秒再开始渐隐
                .SetEase(Ease.Linear)
                .OnComplete(() =>
                {
                    // 恢复为白色并显示（可选）
                    //   myText.color = Color.white;
                });
    }
}
