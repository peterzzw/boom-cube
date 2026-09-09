using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 启动白屏：盖住首页卡顿，中间「828 Game」，停 5 秒后淡出 3 秒再隐藏。
/// </summary>
public class HomeLaunchCover : MonoBehaviour
{
    const float HoldSeconds = 5f;
    const float FadeSeconds = 3f;

    static bool started;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (started) return;
        started = true;
        var go = new GameObject("HomeLaunchCover");
        Object.DontDestroyOnLoad(go);
        go.AddComponent<HomeLaunchCover>();
    }

    void Awake()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32767;
        canvas.pixelPerfect = false;

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        var cg = gameObject.AddComponent<CanvasGroup>();
        cg.alpha = 1f;
        cg.blocksRaycasts = true;
        cg.interactable = false;

        var bgGo = new GameObject("White", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bgGo.transform.SetParent(transform, false);
        var bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;
        var bg = bgGo.GetComponent<Image>();
        bg.color = Color.white;
        bg.raycastTarget = true;

        var textGo = new GameObject("Logo", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(transform, false);
        var textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = textRt.anchorMax = new Vector2(0.5f, 0.5f);
        textRt.pivot = new Vector2(0.5f, 0.5f);
        textRt.sizeDelta = new Vector2(900f, 160f);
        textRt.anchoredPosition = Vector2.zero;

        var tmp = textGo.GetComponent<TextMeshProUGUI>();
        tmp.text = "828 Game";
        tmp.fontSize = 64f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.08f, 0.08f, 0.1f, 1f);
        tmp.raycastTarget = false;
        var font = ResolveFont();
        if (font != null)
            tmp.font = font;

        StartCoroutine(HoldThenFade(cg));
    }

    static TMP_FontAsset ResolveFont()
    {
        var font = Resources.Load<TMP_FontAsset>("Fonts/Orbitron SDF");
        if (font != null) return font;
        font = Resources.Load<TMP_FontAsset>("Fonts/Roboto_Condensed-Medium SDF");
        if (font != null) return font;
        return Resources.Load<TMP_FontAsset>("Fonts/AlibabaPuHuiTi-3-55-Regular SDF");
    }

    IEnumerator HoldThenFade(CanvasGroup cg)
    {
        float hold = 0f;
        IEnumerator boot = LevelStartCountdown.CoBootPrewarm();
        while (hold < HoldSeconds)
        {
            hold += Time.unscaledDeltaTime;
            if (boot != null && !boot.MoveNext())
                boot = null;
            yield return null;
        }
        while (boot != null && boot.MoveNext())
            yield return null;

        float t = 0f;
        while (t < FadeSeconds)
        {
            t += Time.unscaledDeltaTime;
            if (cg != null)
                cg.alpha = 1f - Mathf.Clamp01(t / FadeSeconds);
            yield return null;
        }
        if (cg != null)
        {
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
        }
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
