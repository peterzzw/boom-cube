using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;
public class ProgressUICombe : MonoBehaviour
{
    public static ProgressUICombe Instance;

    public Image bgBar;
    public Image frontBar;
    public Image animBar;

    public TextMeshProUGUI finshNumText;
    public TextMeshProUGUI finshNumEdText;
    private void Awake()
    {
        Instance = this;
    }

    public void SetProgress(float value,int finshNumEd = 1,int finshNum = 1)
    {
        finshNumText.text = finshNum.ToString();
        finshNumEdText.text = finshNumEd.ToString();
        value = Mathf.Clamp01(value);

        if (frontBar != null)
            frontBar.fillAmount = value;
        float val = animBar.fillAmount;
       
         DOVirtual.Float(
            val,                // 起始值
            value,                // 目标值
            .5f,                // 动画持续时间
            value => {
                animBar.fillAmount = value; // 在回调里使用这个值
            }
        ).SetEase(Ease.Linear); // 设置缓动曲线
    }
}