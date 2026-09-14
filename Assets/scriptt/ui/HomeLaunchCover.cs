using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 启动白屏：盖住首页卡顿，中间「828 Game」。
/// 底下用时间驱动的循环动效（不是逐帧切图），卡住几帧时指针会跳到正确位置，看起来仍在转。
/// </summary>
public class HomeLaunchCover : MonoBehaviour
{
    const float HoldSeconds = 4f;
    const float FadeSeconds = 1.6f;
    const float CalmWaitMax = 2.5f;
    const float CalmDelta = 0.05f;
    const int CalmNeed = 6;

    static bool started;

    RectTransform spinRt;
    RectTransform spinInnerRt;
    RectTransform shineRt;
    Sprite arcSprite;
    Sprite shineSprite;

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
        textRt.anchoredPosition = new Vector2(0f, 22f);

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

        BuildWaitMotion();
        StartCoroutine(HoldThenFade(cg));
    }

    void LateUpdate()
    {
        // 用绝对时间，不用累加 delta：主线程顿住后下一帧直接转到「现在该在的角度」，
        // 看起来是连续在转，而不是逐帧动画漏帧后一顿一顿往前蹦。
        float t = Time.unscaledTime;
        if (spinRt != null)
            spinRt.localEulerAngles = new Vector3(0f, 0f, -t * 210f);
        if (spinInnerRt != null)
            spinInnerRt.localEulerAngles = new Vector3(0f, 0f, t * 140f);
        if (shineRt != null)
        {
            float x = Mathf.Sin(t * 1.15f) * 130f;
            shineRt.anchoredPosition = new Vector2(x, 0f);
            float a = 0.05f + 0.08f * (0.5f + 0.5f * Mathf.Sin(t * 1.15f + 1.2f));
            var img = shineRt.GetComponent<Image>();
            if (img != null)
            {
                Color c = img.color;
                c.a = a;
                img.color = c;
            }
        }
    }

    void BuildWaitMotion()
    {
        arcSprite = MakeArcSprite(256);
        shineSprite = MakeShineSprite(128, 16);

        var ink = new Color(0.14f, 0.16f, 0.18f, 1f);

        spinRt = MakeImage("Spin", transform, arcSprite, ink, new Vector2(88f, 88f), new Vector2(0f, -78f));
        spinInnerRt = MakeImage("SpinInner", transform, arcSprite, new Color(ink.r, ink.g, ink.b, 0.38f), new Vector2(58f, 58f), new Vector2(0f, -78f));

        var shine = MakeImage("Shine", transform, shineSprite, new Color(0.08f, 0.08f, 0.1f, 0.12f), new Vector2(170f, 20f), new Vector2(0f, 22f));
        shineRt = shine;
    }

    static RectTransform MakeImage(string name, Transform parent, Sprite sprite, Color color, Vector2 size, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        img.preserveAspect = true;
        return rt;
    }

    static Sprite MakeArcSprite(int s)
    {
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        var px = new Color32[s * s];
        float cx = (s - 1) * 0.5f;
        float mid = s * 0.40f;
        float half = s * 0.055f;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float dx = x - cx;
                float dy = y - cx;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ring = 1f - Mathf.Abs(r - mid) / half;
                if (ring <= 0f)
                {
                    px[y * s + x] = new Color32(0, 0, 0, 0);
                    continue;
                }
                ring = ring * ring * (3f - 2f * ring);
                float ang = Mathf.Atan2(dy, dx);
                float u = ang / (Mathf.PI * 2f) + 0.5f;
                float tail = u * u * (3f - 2f * u);
                tail = Mathf.Pow(Mathf.Clamp01(tail), 1.15f);
                float a = ring * tail;
                byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255);
                px[y * s + x] = new Color32(255, 255, 255, b);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        var sp = Sprite.Create(tex, new Rect(0f, 0f, s, s), new Vector2(0.5f, 0.5f), 100f);
        sp.hideFlags = HideFlags.HideAndDontSave;
        return sp;
    }

    static Sprite MakeShineSprite(int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                float v = y / (float)(h - 1);
                float hx = 1f - Mathf.Abs(u - 0.5f) * 2f;
                float hy = 1f - Mathf.Abs(v - 0.5f) * 2f;
                float a = Mathf.Pow(Mathf.Clamp01(hx), 1.6f) * Mathf.Pow(Mathf.Clamp01(hy), 1.2f);
                byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255);
                px[y * w + x] = new Color32(255, 255, 255, b);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        var sp = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
        sp.hideFlags = HideFlags.HideAndDontSave;
        return sp;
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

        float wait = 0f;
        int calm = 0;
        while (wait < CalmWaitMax && calm < CalmNeed)
        {
            wait += Time.unscaledDeltaTime;
            float dt = Time.unscaledDeltaTime;
            if (dt > 0.0001f && dt < CalmDelta)
                calm++;
            else
                calm = 0;
            yield return null;
        }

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
        yield return null;
        yield return null;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        DestroySprite(ref arcSprite);
        DestroySprite(ref shineSprite);
    }

    static void DestroySprite(ref Sprite sp)
    {
        if (sp == null) return;
        Texture tex = sp.texture;
        Destroy(sp);
        if (tex != null)
            Destroy(tex);
        sp = null;
    }
}
