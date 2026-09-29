using System;
using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 关卡真正开始前：全屏 UI 倒计时 3 → 2 → 1（可选 GO），再执行回调。
/// </summary>
public class LevelStartCountdown : MonoBehaviour
{
    public static LevelStartCountdown Instance { get; private set; }

    const float StepSeconds = 0.85f;
    const float GoSeconds = 0.45f;
    const string AlibabaFontResourcePath = "Fonts/AlibabaPuHuiTi-3-55-Regular SDF";

    Canvas canvas;
    Image dim;
    TextMeshProUGUI numberText;
    Coroutine running;
    bool busy;
    bool aborted;
    static bool gameplayWarmed;

    public static bool GameplayWarmed => gameplayWarmed;
    public static bool IsBusy => Instance != null && Instance.busy;

    public static void ResetWarm()
    {
        gameplayWarmed = false;
    }

    /// <summary>启动白屏期间预热：首页、选关、倒计时字形、音效、视频 RT、第三章画布、房子贴图。</summary>
    public static IEnumerator CoBootPrewarm()
    {
        Prewarm();
        yield return null;

        for (int i = 0; i < 30 && HtmlStyleHomeMenu.Instance == null; i++)
            yield return null;
        if (HtmlStyleHomeMenu.Instance != null)
        {
            var home = HtmlStyleHomeMenu.Instance.CoPrewarmHome();
            while (home.MoveNext())
                yield return null;
        }

        for (int i = 0; i < 30 && HtmlStyleLevelSelect.Instance == null; i++)
            yield return null;
        if (HtmlStyleLevelSelect.Instance != null)
        {
            var select = HtmlStyleLevelSelect.Instance.CoPrewarmUi();
            while (select.MoveNext())
                yield return null;
        }

        ClearFogScatterVideo.PrewarmHardware();
        yield return null;
        Chapter3CurveBackdrop.PrewarmCanvas();
        yield return null;
        var house = HouseSupplyPad.CoPrewarm();
        while (house.MoveNext())
            yield return null;
        MitBitSfxRuntime.EnsureCountdownClips();
        yield return null;
        Level5PhotoBackdrop.PreloadForGameplay();
        QuadRainGlassBackdrop.PreloadForGameplay();
        yield return null;
    }

    /// <summary>加载遮罩下切气氛、载音轨；启动期已预热的不再等。</summary>
    public static IEnumerator CoWarmGameplay()
    {
        if (gameplayWarmed)
            yield break;
        if (Instance == null) Bootstrap();
        Instance.EnsureUi();
        Instance.PrewarmGlyphs();
        MitBitSfxRuntime.EnsureCountdownClips();

        yield return LevelAtmosphereGate.CoApplyForCurrentLevel();
        LevelAtmosphereGate.StartLevelAudioIfNeeded();
        yield return null;
        yield return AtmosphereProxy.CoWaitTracksIdle();
        gameplayWarmed = true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("LevelStartCountdown");
        DontDestroyOnLoad(go);
        go.AddComponent<LevelStartCountdown>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        EnsureUi();
        HideImmediate();
    }

    /// <summary>播放倒计时，结束后调用 onDone。</summary>
    public static void PlayThen(Action onDone)
    {
        if (Instance == null) Bootstrap();
        Instance.PlayInternal(onDone, forceRestart: false);
    }

    /// <summary>若已有倒计时在跑，打断并改播新的（引导进挑战不能丢回调）。</summary>
    public static void PlayThenForced(Action onDone)
    {
        if (Instance == null) Bootstrap();
        Instance.PlayInternal(onDone, forceRestart: true);
    }

    void PlayInternal(Action onDone, bool forceRestart)
    {
        if (busy && !forceRestart)
            return;

        EnsureUi();
        if (running != null)
        {
            StopCoroutine(running);
            running = null;
        }
        busy = false;
        aborted = false;
        running = StartCoroutine(CountdownRoutine(onDone));
    }

    IEnumerator CountdownRoutine(Action onDone)
    {
        busy = true;
        EnsureUi();
        HideImmediate();
        PrewarmGlyphs();
        MitBitSfxRuntime.EnsureCountdownClips();

        if (!gameplayWarmed)
            yield return CoWarmGameplay();
        else
            yield return LevelAtmosphereGate.CoApplyForCurrentLevel();

        while (PauseMenuUi.IsHeld && !aborted)
            yield return null;
        if (aborted) yield break;

        canvas.gameObject.SetActive(true);
        dim.color = new Color(0f, 0f, 0f, 0.55f);
        numberText.gameObject.SetActive(true);
        string[] steps = { "3", "2", "1" };
        float[] tickPitches = { 0.92f, 1f, 1.08f };
        for (int i = 0; i < steps.Length; i++)
        {
            ShowStep(steps[i], BoomCyan());
            PlayTickSfx(tickPitches[i]);
            yield return WaitStep(StepSeconds);
            if (aborted) yield break;
        }

        ShowStep("GO", CubeGreen());
        PlayGoSfx();
        yield return WaitStep(GoSeconds);
        if (aborted) yield break;

        while (PauseMenuUi.IsHeld && !aborted)
            yield return null;
        if (aborted) yield break;

        HideImmediate();
        busy = false;
        running = null;
        onDone?.Invoke();
    }

    IEnumerator WaitStep(float seconds)
    {
        float t = 0f;
        while (t < seconds)
        {
            if (aborted) yield break;
            if (!PauseMenuUi.IsHeld)
                t += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    public static void SetMenuPaused(bool paused)
    {
        if (Instance == null || Instance.numberText == null) return;
        if (paused)
            Instance.numberText.DOPause();
        else
            Instance.numberText.DOPlay();
    }

    public static void Abort()
    {
        if (Instance == null) return;
        Instance.aborted = true;
        if (Instance.running != null)
        {
            Instance.StopCoroutine(Instance.running);
            Instance.running = null;
        }
        Instance.busy = false;
        Instance.HideImmediate();
    }

    /// <summary>加载动画期间预热 Canvas / 字形，避免第一个「3」卡顿。</summary>
    public static void Prewarm()
    {
        if (Instance == null) Bootstrap();
        Instance.EnsureUi();
        Instance.PrewarmGlyphs();
        MitBitSfxRuntime.EnsureCountdownClips();
    }

    void PrewarmGlyphs()
    {
        if (numberText == null) return;
        bool wasOn = numberText.gameObject.activeSelf;
        Color c = numberText.color;
        numberText.gameObject.SetActive(true);
        numberText.color = new Color(c.r, c.g, c.b, 0f);
        string[] glyphs = { "3", "2", "1", "GO" };
        for (int i = 0; i < glyphs.Length; i++)
        {
            numberText.text = glyphs[i];
            numberText.ForceMeshUpdate(true);
        }
        numberText.text = "";
        numberText.color = c;
        numberText.gameObject.SetActive(wasOn);
    }

    void ShowStep(string label, Color color)
    {
        numberText.DOKill();
        numberText.text = label;
        numberText.color = color;
        numberText.rectTransform.localScale = Vector3.one * 1.35f;
        numberText.rectTransform
            .DOScale(1f, 0.28f)
            .SetEase(Ease.OutBack)
            .SetUpdate(true);
    }

    void PlayTickSfx(float pitch = 1f)
    {
        try
        {
            if (MusicManager.Instance != null)
                MusicManager.Instance.CountdownTickMusic(pitch);
            else
                MainManager.CountdownMusic();
        }
        catch
        {
            // 音效缺失时不阻断倒计时
        }
    }

    void PlayGoSfx()
    {
        try
        {
            if (MusicManager.Instance != null)
                MusicManager.Instance.CountdownGoMusic();
            else
                MainManager.CountdownMusic();
        }
        catch
        {
            // 音效缺失时不阻断倒计时
        }
    }

    void EnsureUi()
    {
        if (canvas != null) return;

        var root = new GameObject("LevelStartCountdownCanvas");
        root.transform.SetParent(transform, false);

        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5000;
        root.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        root.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920, 1080);
        root.AddComponent<GraphicRaycaster>();

        var dimGo = new GameObject("Dim");
        dimGo.transform.SetParent(root.transform, false);
        dim = dimGo.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.55f);
        dim.raycastTarget = true;
        var dimRt = dim.rectTransform;
        dimRt.anchorMin = Vector2.zero;
        dimRt.anchorMax = Vector2.one;
        dimRt.offsetMin = Vector2.zero;
        dimRt.offsetMax = Vector2.zero;

        var textGo = new GameObject("Number");
        textGo.transform.SetParent(root.transform, false);
        numberText = textGo.AddComponent<TextMeshProUGUI>();
        numberText.font = ResolveFont();
        numberText.fontSize = 220;
        numberText.alignment = TextAlignmentOptions.Center;
        numberText.fontStyle = FontStyles.Bold;
        numberText.raycastTarget = false;
        numberText.enableWordWrapping = false;
        var textRt = numberText.rectTransform;
        textRt.anchorMin = new Vector2(0.5f, 0.5f);
        textRt.anchorMax = new Vector2(0.5f, 0.5f);
        textRt.pivot = new Vector2(0.5f, 0.5f);
        textRt.sizeDelta = new Vector2(800f, 400f);
        textRt.anchoredPosition = Vector2.zero;
    }

    static TMP_FontAsset ResolveFont()
    {
        var font = Resources.Load<TMP_FontAsset>(AlibabaFontResourcePath);
        if (font == null)
            font = Resources.Load<TMP_FontAsset>("Fonts/NotoSansSC-Medium SDF");
        if (font == null)
            font = TMP_Settings.defaultFontAsset;
        return font;
    }

    void HideImmediate()
    {
        if (numberText != null)
        {
            numberText.DOKill();
            numberText.text = "";
        }
        if (canvas != null)
            canvas.gameObject.SetActive(false);
    }

    static Color BoomCyan() => new Color(0f, 0.941f, 1f, 1f);
    static Color CubeGreen() => new Color(0f, 0.867f, 0.093f, 1f);
}
