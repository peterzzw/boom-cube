using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// 开场：黑底上播与进关相同的 loading 方块动画，再进主菜单。
/// </summary>
[DefaultExecutionOrder(-50)]
public class TitleAnimation : MonoBehaviour
{
    public RectTransform boomText;
    public RectTransform cubeText;

    void Awake()
    {
        // 一上来就藏掉旧标题字，避免还闪一下下落
        HideTitleTexts();
    }

    void Start()
    {
        StartCoroutine(PlaySplashThenMain());
    }

    void HideTitleTexts()
    {
        if (boomText != null)
        {
            DOTween.Kill(boomText);
            boomText.gameObject.SetActive(false);
        }
        if (cubeText != null)
        {
            DOTween.Kill(cubeText);
            cubeText.gameObject.SetActive(false);
        }

        // 保险：init 下所有 BOOM/CUBE 字都藏掉
        var init = UIManager.Instance != null ? UIManager.Instance.GetPanel("init") : null;
        if (init == null)
            init = transform.root != null ? transform.root.gameObject : null;
        if (init == null) return;

        var tmps = init.GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < tmps.Length; i++)
        {
            var tmp = tmps[i];
            if (tmp == null) continue;
            string t = (tmp.text ?? "").Trim();
            if (t.StartsWith("BOOM") || t.StartsWith("CUBE"))
            {
                DOTween.Kill(tmp.rectTransform);
                tmp.gameObject.SetActive(false);
            }
        }
    }

    IEnumerator PlaySplashThenMain()
    {
        HtmlStyleHomeMenu.Instance?.OnInitStarted();
        HideTitleTexts();

        // 等 UIManager 就绪
        float guard = 0f;
        while (UIManager.Instance == null && guard < 2f)
        {
            guard += Time.unscaledDeltaTime;
            yield return null;
        }

        bool done = false;
        var loader = FakeLoadingBarManager.EnsureInstance();
        if (loader != null)
        {
            loader.PlaySplash(() => done = true);
            float timeout = 0f;
            while (!done && timeout < 5f)
            {
                timeout += Time.unscaledDeltaTime;
                yield return null;
            }
        }
        else
        {
            yield return new WaitForSecondsRealtime(0.5f);
        }

        FinishToMain();
    }

    void FinishToMain()
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.HideAlpha("init");
            UIManager.Instance.ShowAdditive("main");
        }
        HtmlStyleHomeMenu.Instance?.OnMainPanelShown();
    }
}
