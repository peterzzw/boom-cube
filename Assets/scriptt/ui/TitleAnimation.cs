using UnityEngine;
using DG.Tweening;
using TMPro;

public class TitleAnimation : MonoBehaviour
{
    public RectTransform boomText;
    public RectTransform cubeText;
    public float dropHeight = 800f;
    public float dropDuration = 0.8f;
    public float bounceStrength = 0.3f;

    void Start()
    {
        StyleTitleTexts();
        HtmlStyleHomeMenu.Instance?.OnInitStarted();

        Vector2 boomStartPos = boomText.anchoredPosition + Vector2.up * dropHeight;
        Vector2 cubeStartPos = cubeText.anchoredPosition + Vector2.up * dropHeight;

        boomText.anchoredPosition = boomStartPos;
        cubeText.anchoredPosition = cubeStartPos;

        boomText.DOAnchorPosY(0, dropDuration)
            .SetEase(Ease.OutBounce);

        cubeText.DOAnchorPosY(0, dropDuration)
            .SetDelay(0.2f)
            .SetEase(Ease.OutBounce)
            .OnComplete(() =>
            {
                UIManager.Instance.HideAlpha("init");
                UIManager.Instance.ShowAdditive("main");
                HtmlStyleHomeMenu.Instance?.OnMainPanelShown();
            });
    }

    void StyleTitleTexts()
    {
        var boomTmp = boomText != null ? boomText.GetComponent<TextMeshProUGUI>() : null;
        var cubeTmp = cubeText != null ? cubeText.GetComponent<TextMeshProUGUI>() : null;

        if (boomTmp != null)
        {
            boomTmp.color = new Color(0f, 0.941f, 1f, 1f);
            boomTmp.fontSize = Mathf.Max(boomTmp.fontSize, 120f);
            boomTmp.fontStyle = FontStyles.Bold;
            boomTmp.characterSpacing = 8f;
            boomTmp.enableWordWrapping = false;
        }

        if (cubeTmp != null)
        {
            cubeTmp.color = new Color(0f, 0.867f, 0.093f, 1f);
            cubeTmp.fontSize = Mathf.Max(cubeTmp.fontSize, 120f);
            cubeTmp.fontStyle = FontStyles.Bold;
            cubeTmp.characterSpacing = 8f;
            cubeTmp.enableWordWrapping = false;
        }
    }
}
