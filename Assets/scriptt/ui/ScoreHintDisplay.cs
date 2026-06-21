using UnityEngine;
using TMPro;
using DG.Tweening;

public class ScoreHintDisplay : MonoBehaviour
{
    public TextMeshProUGUI hintPrefab;   // 拖一个Text作为预制体
    public Transform hintParent;         // 提示的父物体（通常是Canvas）

    public float displayTime = 5f;
    public float moveUpDistance = 50f;

    public int targetScore = 0;

    public void ShowHint(int scoreToAdd)
    {
        // 克隆一个新的文本对象
        TextMeshProUGUI newHint = Instantiate(hintPrefab, hintParent);
        newHint.gameObject.SetActive(true);
        newHint.text = "+" + scoreToAdd;
        newHint.color = new Color(1f, 1f, 0f, 1f); // 黄色

        Vector3 startPos = newHint.rectTransform.localPosition;
        Vector3 endPos = startPos + new Vector3(0, moveUpDistance, 0);
        Sequence seq = DOTween.Sequence();
        seq.Join(newHint.DOFade(0f, displayTime));
        seq.Join(newHint.rectTransform.DOLocalMoveY(endPos.y, displayTime));
        seq.SetEase(Ease.OutQuad);

        // 播放完后销毁
        seq.OnComplete(() =>
        {
            Destroy(newHint.gameObject);
        });

        // 累加分数
        targetScore += scoreToAdd;
    }
}
