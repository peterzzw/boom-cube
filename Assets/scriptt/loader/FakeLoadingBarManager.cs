// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 进关假加载：三个 3D 方块依次放大旋转再缩小。
/// 相机只渲到 RT；材质对齐局内方块（Lit + 低 rim），靠光照分面出层次。
/// </summary>
public class FakeLoadingBarManager : MonoBehaviour
{
    public static FakeLoadingBarManager Instance;

    [Header("UI设置")]
    public Image fillImage;
    // Update 兜底须 ≥ 方块脉冲总时长，否则会提前掐掉动画直接倒计时
    public float loadDuration = 2f;
    public GameObject redme;

    // 放大 + 缩小，三块依次接上，总时长约 1.7 秒
    const float PulseUp = 0.38f;
    const float PulseDown = 0.32f;
    const float Stagger = 0.5f;
    static float LoadingAnimSeconds => (CubeCount - 1) * Stagger + PulseUp + PulseDown;
    const float Gap = 1.2f;
    const int LoadingLayer = 31;
    const int CubeCount = 3;
    // 固定尺寸（参考分辨率 1920x1080 下）
    const float UiWidth = 560f;
    const float UiHeight = 252f;

    static readonly Color[] CubePalette =
    {
        new Color(0.05f, 0.92f, 1f),
        new Color(0.15f, 0.9f, 0.25f),
        new Color(1f, 0.88f, 0.12f)
    };

    static readonly float[] DepthZ = { 0.45f, -0.2f, 0.35f };
    static readonly float[] HeightY = { 0.1f, -0.06f, 0.14f };
    static readonly float[] PeakScale = { 0.82f, 0.92f, 0.78f };

    static readonly Vector3[] SpinUp =
    {
        new Vector3(0f, 220f, 45f),
        new Vector3(90f, -180f, 0f),
        new Vector3(-60f, 200f, 90f)
    };
    static readonly Vector3[] SpinDown =
    {
        new Vector3(40f, 90f, -20f),
        new Vector3(-50f, -70f, 40f),
        new Vector3(30f, 110f, -60f)
    };

    float elapsed;
    bool isLoading;
    bool splashMode;
    System.Action splashComplete;
    bool fillWasEnabled = true;

    bool tipAdvanceStarted;
    readonly Dictionary<LocalizedText, string> tipKeySnapshot = new Dictionary<LocalizedText, string>();
    readonly Dictionary<GameObject, bool> tipActiveSnapshot = new Dictionary<GameObject, bool>();
    readonly Dictionary<RectTransform, Vector2> tipPosSnapshot = new Dictionary<RectTransform, Vector2>();
    readonly Dictionary<RectTransform, Vector2> tipSizeSnapshot = new Dictionary<RectTransform, Vector2>();
    Image tipPreviewImage;
    Sprite tipPreviewSprite;

    const string TipPreviewName = "IndestructibleTipPreview";
    const string TipPreviewResource = "Blocks/indestructible_block";
    // redme 根节点 scale=0.5，坐标按未缩放本地值写
    const float TipPreviewSize = 320f;
    const float TipPreviewTopY = -70f;
    const float TipLineExtraDown = 280f;

    Transform stageRoot;
    Camera cubeCam;
    RenderTexture cubeRt;
    RawImage cubeLayer;
    Canvas overlayCanvas;
    Transform[] cubes;
    Material[] cubeMats;
    Sequence pulseSeq;
    Shader cubeShader;
    bool poolBuilt;

    /// <summary>开场 / 进关共用；场景里还没有可用实例时自动建一个 DDOL。</summary>
    public static FakeLoadingBarManager EnsureInstance()
    {
        if (Instance != null) return Instance;

        var found = Object.FindObjectOfType<FakeLoadingBarManager>(true);
        // 挂在未激活 ready 上时不要 SetActive(true)，否则会闪加载页
        if (found != null && found.isActiveAndEnabled)
        {
            Instance = found;
            return found;
        }

        var go = new GameObject("FakeLoadingBarManager");
        Object.DontDestroyOnLoad(go);
        return go.AddComponent<FakeLoadingBarManager>();
    }

    void Awake()
    {
        // 场景序列化若还是旧的短时长，拉回能播完一轮脉冲
        if (loadDuration < LoadingAnimSeconds)
            loadDuration = LoadingAnimSeconds;

        if (Instance != null && Instance != this)
        {
            // 把场景上挂的 fill / redme 交给运行中实例
            if (fillImage != null) Instance.fillImage = fillImage;
            if (redme != null) Instance.redme = redme;
            // 不要 Destroy(this)：tip「下一步」OnClick 绑的是场景组件
            PrepareTipPanel();
            return;
        }

        Instance = this;
        if (redme != null)
        {
            redme.SetActive(true);
            redme.SetActive(false);
        }
        DontDestroyOnLoad(gameObject);
        EnsurePoolBuilt();
        PrepareTipPanel();
    }

    void OnDestroy()
    {
        KillPulse();
        if (Instance == this)
        {
            ReleasePool();
            Instance = null;
        }
    }

    void LateUpdate()
    {
        // 仅真正持有池的实例负责关相机 / overlay
        if (Instance != this) return;
        if (isLoading) return;
        if (cubeCam != null && cubeCam.enabled)
            cubeCam.enabled = false;
        if (overlayCanvas != null && overlayCanvas.gameObject.activeSelf)
            overlayCanvas.gameObject.SetActive(false);
    }

    /// <summary>第 1 / 第 3 关：进关前全屏说明页（场景 redme，非弹窗）。</summary>
    static bool NeedsPreLoadingTipPage()
    {
        if (EndlessMode.Active) return false;
        int lv = StatusContant.levelIndex;
        return lv == 1 || lv == 3;
    }

    /// <summary>
    /// tip 面板：关掉 TMP 射线阻挡、按钮置顶，并绑到 Instance.goon。
    /// </summary>
    void PrepareTipPanel()
    {
        GameObject tip = redme != null ? redme : (Instance != null ? Instance.redme : null);
        if (tip == null) return;

        ApplyTipContentForCurrentLevel();

        var graphics = tip.GetComponentsInChildren<UnityEngine.UI.Graphic>(true);
        for (int i = 0; i < graphics.Length; i++)
        {
            var g = graphics[i];
            if (g == null) continue;
            // 按钮自身及其子 Graphic 保留射线；其它文字/图不挡点击
            bool underButton = g.GetComponentInParent<Button>() != null;
            if (!underButton)
                g.raycastTarget = false;
        }

        var buttons = tip.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button btn = buttons[i];
            if (btn == null) continue;
            btn.transform.SetAsLastSibling();
            btn.interactable = true;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(OnTipNextClicked);
        }
    }

    /// <summary>
    /// 复用第 1 关全屏 tip：按关卡切换 LocalizedText 文案（第 3 关介绍不可消除块）。
    /// </summary>
    void ApplyTipContentForCurrentLevel()
    {
        GameObject tip = redme != null ? redme : (Instance != null ? Instance.redme : null);
        if (tip == null) return;

        bool level3 = StatusContant.levelIndex == 3 && !EndlessMode.Active;
        var locals = tip.GetComponentsInChildren<LocalizedText>(true);
        for (int i = 0; i < locals.Length; i++)
        {
            LocalizedText lt = locals[i];
            if (lt == null) continue;

            if (!tipKeySnapshot.ContainsKey(lt))
                tipKeySnapshot[lt] = lt.localizationKey ?? "";
            if (!tipActiveSnapshot.ContainsKey(lt.gameObject))
                tipActiveSnapshot[lt.gameObject] = lt.gameObject.activeSelf;

            string original = tipKeySnapshot[lt];
            if (level3)
            {
                switch (original)
                {
                    case "Info_Newbie_2":
                        lt.localizationKey = "Info_Indestructible_2";
                        break;
                    case "Info_Newbie_3":
                        lt.localizationKey = "Info_Indestructible_3";
                        break;
                    case "Info_Newbie_4":
                        lt.localizationKey = "Info_Indestructible_4";
                        break;
                    case "Info_Newbie_5":
                        lt.gameObject.SetActive(false);
                        continue;
                    case "Button_Nextup":
                        lt.localizationKey = "Intro_Indestructible_Confirm";
                        break;
                    default:
                        lt.localizationKey = original;
                        break;
                }
            }
            else
            {
                lt.localizationKey = original;
                if (tipActiveSnapshot.TryGetValue(lt.gameObject, out bool wasActive))
                    lt.gameObject.SetActive(wasActive);
            }

            lt.RefreshText();
            ApplyTipLineLayout(lt, original, level3);
        }

        ApplyIndestructibleTipPreview(tip, level3);
    }

    void ApplyTipLineLayout(LocalizedText lt, string originalKey, bool level3)
    {
        if (lt == null) return;
        var rt = lt.GetComponent<RectTransform>();
        if (rt == null) return;

        if (!tipPosSnapshot.ContainsKey(rt))
            tipPosSnapshot[rt] = rt.anchoredPosition;
        if (!tipSizeSnapshot.ContainsKey(rt))
            tipSizeSnapshot[rt] = rt.sizeDelta;

        bool tipLine = originalKey == "Info_Newbie_2"
            || originalKey == "Info_Newbie_3"
            || originalKey == "Info_Newbie_4";

        if (level3 && tipLine)
        {
            Vector2 pos = tipPosSnapshot[rt];
            pos.y -= TipLineExtraDown;
            rt.anchoredPosition = pos;
            // 英文稍长，加宽以免挤成一团
            Vector2 size = tipSizeSnapshot[rt];
            size.x = Mathf.Max(size.x, 900f);
            size.y = Mathf.Max(size.y, 80f);
            rt.sizeDelta = size;
        }
        else
        {
            rt.anchoredPosition = tipPosSnapshot[rt];
            rt.sizeDelta = tipSizeSnapshot[rt];
        }
    }

    void ApplyIndestructibleTipPreview(GameObject tipRoot, bool show)
    {
        if (tipRoot == null) return;

        if (!show)
        {
            if (tipPreviewImage != null)
                tipPreviewImage.gameObject.SetActive(false);
            Transform leftover = tipRoot.transform.Find(TipPreviewName);
            if (leftover != null)
                leftover.gameObject.SetActive(false);
            return;
        }

        if (tipPreviewImage == null)
        {
            Transform existing = tipRoot.transform.Find(TipPreviewName);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject(TipPreviewName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(tipRoot.transform, false);
            }

            tipPreviewImage = go.GetComponent<Image>();
            tipPreviewImage.raycastTarget = false;
            tipPreviewImage.preserveAspect = true;
            tipPreviewImage.color = Color.white;

            var rt = tipPreviewImage.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, TipPreviewTopY);
            rt.sizeDelta = new Vector2(TipPreviewSize, TipPreviewSize);
            rt.localScale = Vector3.one;

            // 外圈亮边，黑底说明页上不 dig 进背景
            var outline = go.GetComponent<Outline>();
            if (outline == null)
                outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.92f, 0.2f, 0.85f);
            outline.effectDistance = new Vector2(3f, -3f);
            outline.useGraphicAlpha = true;
        }

        tipPreviewImage.gameObject.SetActive(true);
        tipPreviewImage.transform.SetAsFirstSibling();

        if (tipPreviewImage.sprite == null)
            tipPreviewImage.sprite = LoadIndestructibleTipSprite();
    }

    Sprite LoadIndestructibleTipSprite()
    {
        if (tipPreviewSprite != null)
            return tipPreviewSprite;

        var tex = Resources.Load<Texture2D>(TipPreviewResource);
        if (tex != null)
        {
            tipPreviewSprite = CreateBrightenedTipSprite(tex);
            if (tipPreviewSprite != null)
                return tipPreviewSprite;
        }

        var asSprite = Resources.Load<Sprite>(TipPreviewResource);
        if (asSprite != null && asSprite.texture != null)
        {
            tipPreviewSprite = CreateBrightenedTipSprite(asSprite.texture);
            if (tipPreviewSprite != null)
                return tipPreviewSprite;
            tipPreviewSprite = asSprite;
            return tipPreviewSprite;
        }

        tipPreviewSprite = CreateProceduralBrightTipSprite(256);
        if (tipPreviewSprite == null)
            Debug.LogWarning($"[FakeLoadingBarManager] 找不到不可消除预览图 Resources/{TipPreviewResource}");
        return tipPreviewSprite;
    }

    /// <summary>深灰底+黑禁止符对比太低；提亮底板、禁止符改亮黄。</summary>
    static Sprite CreateBrightenedTipSprite(Texture2D src)
    {
        if (src == null) return null;

        Texture2D readable = src;
        if (!src.isReadable)
        {
            try
            {
                var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(src, rt);
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                readable = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
                readable.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
                readable.Apply(false, false);
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
            }
            catch
            {
                return CreateProceduralBrightTipSprite(256);
            }
        }

        int w = readable.width;
        int h = readable.height;
        var pixels = readable.GetPixels32();
        var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        outTex.filterMode = FilterMode.Bilinear;
        outTex.wrapMode = TextureWrapMode.Clamp;

        // 亮灰底板 + 亮黄禁止符，黑底 tip 页上可读
        var brightBg = new Color32(168, 174, 186, 255);
        var brightFg = new Color32(255, 230, 40, 255);

        for (int i = 0; i < pixels.Length; i++)
        {
            Color32 c = pixels[i];
            if (c.a < 8)
            {
                pixels[i] = new Color32(0, 0, 0, 0);
                continue;
            }

            float lum = (c.r * 0.299f + c.g * 0.587f + c.b * 0.114f) / 255f;
            // 原图：符号更黑，底板略亮
            pixels[i] = lum < 0.22f ? brightFg : brightBg;
        }

        outTex.SetPixels32(pixels);
        outTex.Apply(false, true);
        if (readable != src)
            Object.Destroy(readable);

        return Sprite.Create(outTex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite CreateProceduralBrightTipSprite(int size)
    {
        size = Mathf.Clamp(size, 64, 512);
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color32[size * size];

        var bg = new Color32(168, 174, 186, 255);
        var fg = new Color32(255, 230, 40, 255);
        var clear = new Color32(0, 0, 0, 0);

        float cx = (size - 1) * 0.5f;
        float cy = (size - 1) * 0.5f;
        float half = size * 0.5f - 1f;
        float corner = size * 0.14f;
        float ringOuter = size * 0.34f;
        float ringInner = size * 0.24f;
        float slashHalfW = size * 0.055f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - cx;
                float dy = y - cy;

                float qx = Mathf.Abs(dx) - (half - corner);
                float qy = Mathf.Abs(dy) - (half - corner);
                float sdf;
                if (qx > 0f && qy > 0f)
                    sdf = Mathf.Sqrt(qx * qx + qy * qy) - corner;
                else
                    sdf = Mathf.Max(qx, qy);

                if (sdf > 0f)
                {
                    pixels[y * size + x] = clear;
                    continue;
                }

                float r = Mathf.Sqrt(dx * dx + dy * dy);
                bool onRing = r <= ringOuter && r >= ringInner;
                float proj = (dx + dy) * 0.70710678f;
                float along = (-dx + dy) * 0.70710678f;
                bool onSlash = Mathf.Abs(proj) <= slashHalfW && Mathf.Abs(along) <= ringOuter * 0.92f;

                pixels[y * size + x] = (onRing || onSlash) ? fg : bg;
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    void OnTipNextClicked()
    {
        Debug.Log("[FakeLoadingBarManager] tip 下一步 clicked");
        if (Instance != null)
            Instance.goon();
        else
            goon();
    }

    /// <summary>游戏刚打开：只播方块动画，结束后回调（进主菜单）。</summary>
    public void PlaySplash(System.Action onComplete)
    {
        if (Instance != null && Instance != this)
        {
            Instance.PlaySplash(onComplete);
            return;
        }

        StopAllCoroutines();
        KillPulse();
        splashMode = true;
        splashComplete = onComplete;
        StartCoroutine(SplashRoutine());
    }

    IEnumerator SplashRoutine()
    {
        EnsurePoolBuilt();
        elapsed = 0f;
        isLoading = true;

        ShowLoadingCubes();
        // 开场必须盖过 init 画布
        if (overlayCanvas != null)
        {
            overlayCanvas.sortingOrder = 32760;
            EnsureOverlayDoesNotBlockClicks();
        }
        PlayCubePulse();

        float wait = Mathf.Max(0.8f, loadDuration);
        yield return new WaitForSecondsRealtime(wait);

        isLoading = false;
        HideLoadingCubes();
        if (overlayCanvas != null)
            overlayCanvas.sortingOrder = 4500;

        splashMode = false;
        var cb = splashComplete;
        splashComplete = null;
        cb?.Invoke();
    }

    public void StartLoading()
    {
        if (Instance != null && Instance != this)
        {
            Instance.StartLoading();
            return;
        }

        tipAdvanceStarted = false;
        // 贴图预读挪进 goonRoutine（方块动画出现之后），避免点按钮当帧卡

        // 第 1 / 第 3 关：先全屏说明页（与第 1 关同一套 redme），点按钮后再进关 / loading
        if (NeedsPreLoadingTipPage())
        {
            splashMode = false;
            splashComplete = null;
            if (redme != null)
                redme.SetActive(true);
            PrepareTipPanel();
            return;
        }

        splashMode = false;
        splashComplete = null;
        goon();
    }

    public void goon()
    {
        if (Instance != null && Instance != this)
        {
            Instance.goon();
            return;
        }

        // 第一关 tip「下一步」：立刻进关，不要再播假加载（无限模式跳过 tip）
        if (StatusContant.levelIndex == 1 && !EndlessMode.Active)
        {
            if (tipAdvanceStarted) return;
            tipAdvanceStarted = true;

            StopAllCoroutines();
            KillPulse();
            isLoading = false;
            splashMode = false;
            if (redme != null)
                redme.SetActive(false);
            HideLoadingCubes();

            PrepareLevelDataForStart();
            LevelAtmosphereGate.ApplyForCurrentLevel();
            if (StatusContant.levelConfig != null)
                AtmosphereProxy.LoadLevelTracks(StatusContant.levelConfig.music);

            if (UIManager.Instance != null)
                UIManager.Instance.GoButtonClicked();
            return;
        }

        StopAllCoroutines();
        splashMode = false;
        splashComplete = null;
        StartCoroutine(goonRoutine());
    }

    /// <summary>生成关卡数据 + 开局颜色；在加载动画出现后再做。</summary>
    static void PrepareLevelDataForStart()
    {
        int levelIndex = StatusContant.levelIndex;
        if (levelIndex <= 50)
        {
            int slot = GameConfig.GetLevelScriptSlot(levelIndex);
            if (slot >= 0 && slot < LevelDataGenerator.LevelGenerators.Length)
                LevelDataGenerator.LevelGenerators[slot]();
            else
                Debug.LogError($"[FakeLoading] 关卡脚本槽位越界 level={levelIndex} slot={slot}");
        }

        GameUtils.ResetPlayColorsForNewGame(
            LevelManager.Instance != null ? LevelManager.Instance.playerController : null);
        GameUtils.ApplyLevelDownSpeed(0f,
            LevelManager.Instance != null ? LevelManager.Instance.playerController : null);
        PowerUI.Instance?.setDownSpeed();
    }

    IEnumerator goonRoutine()
    {
        if (redme != null)
            redme.SetActive(false);

        yield return null;

        elapsed = 0f;
        isLoading = true;

        if (fillImage != null)
        {
            fillWasEnabled = fillImage.enabled;
            fillImage.fillAmount = 0f;
            fillImage.enabled = false;
        }

        ShowLoadingCubes();
        if (overlayCanvas != null)
            overlayCanvas.sortingOrder = 4500;
        PlayCubePulse();

        float animStart = Time.unscaledTime;
        bool photoLevel = LevelAtmosphereGate.UsesLevel5PhotoAtmosphere;

        // 动画播放期间做轻量准备（分帧），绝不在此调用 Apply 气氛
        Level5PhotoBackdrop.PreloadForGameplay();
        QuadRainGlassBackdrop.PreloadForGameplay();
        yield return null;

        PrepareLevelDataForStart();
        yield return null;

        if (photoLevel)
            yield return Level5PhotoBackdrop.CoWarmDuringLoading();

        // 至少播完一整轮方块脉冲，再进 3-2-1
        float remain = LoadingAnimSeconds - (Time.unscaledTime - animStart);
        if (remain > 0f)
            yield return new WaitForSecondsRealtime(remain);

        FinishLoadingNow();
    }

    void FinishLoadingNow()
    {
        if (!isLoading || splashMode) return;
        isLoading = false;
        elapsed = loadDuration;
        HideLoadingCubes();
        RestoreFillImage();
        if (UIManager.Instance != null)
            UIManager.Instance.GoButtonClicked();
    }

    void Update()
    {
        // 开场 splash 由 SplashRoutine 计时；进关 loading 已由 goonRoutine 主动结束
        if (!isLoading || splashMode) return;

        elapsed += Time.unscaledDeltaTime;
        // 兜底：万一 goonRoutine 没走到 Finish，仍按原时长结束
        if (elapsed < loadDuration) return;
        FinishLoadingNow();
    }

    void RestoreFillImage()
    {
        if (fillImage == null) return;
        fillImage.fillAmount = 0f;
        fillImage.enabled = fillWasEnabled;
    }

    void EnsureOverlayCanvas()
    {
        if (overlayCanvas != null)
        {
            EnsureOverlayDoesNotBlockClicks();
            return;
        }

        var go = new GameObject("LoadingCubeOverlayCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Object.DontDestroyOnLoad(go);
        overlayCanvas = go.GetComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        overlayCanvas.sortingOrder = 4500;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        EnsureOverlayDoesNotBlockClicks();
        go.SetActive(false);
    }

    void EnsureOverlayDoesNotBlockClicks()
    {
        if (overlayCanvas == null) return;
        var cg = overlayCanvas.GetComponent<CanvasGroup>();
        if (cg == null)
            cg = overlayCanvas.gameObject.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        cg.interactable = false;
        var raycaster = overlayCanvas.GetComponent<GraphicRaycaster>();
        if (raycaster != null)
            Destroy(raycaster);
    }

    void EnsurePoolBuilt()
    {
        if (poolBuilt) return;

        cubeShader = Shader.Find("Universal Render Pipeline/Lit")
            ?? Shader.Find("Universal Render Pipeline/Simple Lit")
            ?? Shader.Find("Standard");

        var stageGo = new GameObject("LoadingCubeStage");
        stageGo.transform.SetParent(transform, false);
        stageRoot = stageGo.transform;
        stageRoot.localPosition = new Vector3(0f, 9000f, 0f);
        stageRoot.localRotation = Quaternion.identity;
        stageRoot.localScale = Vector3.one;

        var camGo = new GameObject("LoadingCubeCam");
        camGo.transform.SetParent(stageRoot, false);
        camGo.transform.localPosition = new Vector3(0f, 0.15f, -5.2f);
        camGo.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
        cubeCam = camGo.AddComponent<Camera>();
        cubeCam.clearFlags = CameraClearFlags.SolidColor;
        cubeCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        // 透视：前后错落才有远近层次
        cubeCam.orthographic = false;
        cubeCam.fieldOfView = 36f;
        cubeCam.nearClipPlane = 0.1f;
        cubeCam.farClipPlane = 30f;
        cubeCam.cullingMask = 1 << LoadingLayer;
        cubeCam.depth = -80f;
        cubeCam.allowHDR = false;
        cubeCam.allowMSAA = true;
        cubeCam.enabled = false;

        var keyGo = new GameObject("LoadingCubeKey");
        keyGo.transform.SetParent(stageRoot, false);
        keyGo.transform.localRotation = Quaternion.Euler(40f, -35f, 0f);
        var key = keyGo.AddComponent<Light>();
        key.type = LightType.Directional;
        key.intensity = 1.35f;
        key.color = new Color(1f, 0.98f, 0.94f);
        key.cullingMask = 1 << LoadingLayer;

        var fillGo = new GameObject("LoadingCubeFill");
        fillGo.transform.SetParent(stageRoot, false);
        fillGo.transform.localRotation = Quaternion.Euler(15f, 140f, 0f);
        var fill = fillGo.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.45f;
        fill.color = new Color(0.55f, 0.75f, 1f);
        fill.cullingMask = 1 << LoadingLayer;

        EnsureRenderTexture();
        cubeCam.targetTexture = cubeRt;

        cubes = new Transform[CubeCount];
        cubeMats = new Material[CubeCount];
        float startX = -0.5f * (CubeCount - 1) * Gap;
        for (int i = 0; i < CubeCount; i++)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "LoadCube_" + i;
            cube.transform.SetParent(stageRoot, false);
            cube.transform.localPosition = new Vector3(startX + i * Gap, HeightY[i], DepthZ[i]);
            cube.transform.localRotation = CubeBaseEuler(i);
            cube.transform.localScale = Vector3.zero;
            SetLayerRecursive(cube, LoadingLayer);
            cube.SetActive(false);

            var col = cube.GetComponent<Collider>();
            if (col != null)
                Object.Destroy(col);

            var rend = cube.GetComponent<Renderer>();
            if (rend != null && cubeShader != null)
            {
                var mat = new Material(cubeShader);
                ApplyCubeMaterial(mat, CubePalette[i]);
                rend.sharedMaterial = mat;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
                cubeMats[i] = mat;
            }

            cubes[i] = cube.transform;
        }

        stageRoot.gameObject.SetActive(false);
        poolBuilt = true;
    }

    static Quaternion CubeBaseEuler(int i)
    {
        return Quaternion.Euler(-12f + i * 7f, 28f - i * 18f, -8f + i * 5f);
    }

    void EnsureRenderTexture()
    {
        const int w = 1024;
        const int h = 512;
        if (cubeRt != null && cubeRt.IsCreated() && cubeRt.width == w && cubeRt.height == h)
        {
            if (cubeCam != null)
                cubeCam.targetTexture = cubeRt;
            return;
        }

        bool wasEnabled = cubeCam != null && cubeCam.enabled;
        if (cubeCam != null)
            cubeCam.enabled = false;

        if (cubeRt != null)
        {
            if (cubeCam != null)
                cubeCam.targetTexture = null;
            cubeRt.Release();
            Destroy(cubeRt);
            cubeRt = null;
        }

        cubeRt = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32)
        {
            name = "LoadingCubeRT",
            antiAliasing = 2
        };
        cubeRt.Create();
        if (cubeCam != null)
        {
            cubeCam.targetTexture = cubeRt;
            cubeCam.enabled = wasEnabled;
        }
    }

    void CleanupOrphanLayers()
    {
        if (UIManager.Instance == null) return;
        GameObject ready = UIManager.Instance.GetPanel("ready");
        if (ready == null) return;
        Transform orphan = ready.transform.Find("LoadingCubeLayer");
        if (orphan != null)
            Destroy(orphan.gameObject);
    }

    void EnsureCubeLayer()
    {
        EnsureOverlayCanvas();

        if (cubeLayer == null)
        {
            var layerGo = new GameObject("LoadingCubeLayer", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            layerGo.transform.SetParent(overlayCanvas.transform, false);
            cubeLayer = layerGo.GetComponent<RawImage>();
            cubeLayer.raycastTarget = false;
            cubeLayer.color = Color.white;
        }

        cubeLayer.texture = cubeRt;
        cubeLayer.enabled = true;
        cubeLayer.gameObject.SetActive(true);

        var layerRt = cubeLayer.rectTransform;
        layerRt.anchorMin = new Vector2(0.5f, 0.5f);
        layerRt.anchorMax = new Vector2(0.5f, 0.5f);
        layerRt.pivot = new Vector2(0.5f, 0.5f);
        layerRt.anchoredPosition = Vector2.zero;
        layerRt.localScale = Vector3.one;
        layerRt.sizeDelta = new Vector2(UiWidth, UiHeight);

        overlayCanvas.gameObject.SetActive(true);
    }

    void ShowLoadingCubes()
    {
        EnsurePoolBuilt();
        CleanupOrphanLayers();
        EnsureRenderTexture();
        EnsureCubeLayer();

        stageRoot.localPosition = new Vector3(0f, 9000f, 0f);
        stageRoot.gameObject.SetActive(true);

        if (cubeCam != null)
        {
            cubeCam.targetTexture = cubeRt;
            cubeCam.enabled = true;
        }

        float startX = -0.5f * (CubeCount - 1) * Gap;
        for (int i = 0; i < cubes.Length; i++)
        {
            Transform t = cubes[i];
            if (t == null) continue;
            DOTween.Kill(t);
            t.gameObject.SetActive(true);
            t.localPosition = new Vector3(startX + i * Gap, HeightY[i], DepthZ[i]);
            t.localRotation = CubeBaseEuler(i);
            t.localScale = Vector3.zero;
        }
    }

    void HideLoadingCubes()
    {
        KillPulse();

        if (cubes != null)
        {
            for (int i = 0; i < cubes.Length; i++)
            {
                if (cubes[i] == null) continue;
                DOTween.Kill(cubes[i]);
                cubes[i].localScale = Vector3.zero;
                cubes[i].gameObject.SetActive(false);
            }
        }

        if (cubeCam != null)
        {
            cubeCam.enabled = false;
            if (cubeRt != null)
                cubeCam.targetTexture = cubeRt;
        }

        if (stageRoot != null)
            stageRoot.gameObject.SetActive(false);

        if (cubeLayer != null)
        {
            cubeLayer.enabled = false;
            cubeLayer.gameObject.SetActive(false);
        }

        if (overlayCanvas != null)
            overlayCanvas.gameObject.SetActive(false);
    }

    void PlayCubePulse()
    {
        if (cubes == null || cubes.Length == 0) return;

        KillPulse();
        pulseSeq = DOTween.Sequence().SetUpdate(true);
        for (int i = 0; i < cubes.Length; i++)
        {
            Transform t = cubes[i];
            if (t == null) continue;
            t.localRotation = CubeBaseEuler(i);
            t.localScale = Vector3.zero;
            float at = i * Stagger;
            float peak = PeakScale[i];

            pulseSeq.Insert(at, t.DOScale(Vector3.one * peak, PulseUp).SetEase(Ease.OutCubic));
            pulseSeq.Insert(at, t.DOLocalRotate(SpinUp[i], PulseUp, RotateMode.LocalAxisAdd).SetEase(Ease.OutCubic));
            pulseSeq.Insert(at + PulseUp, t.DOScale(Vector3.zero, PulseDown).SetEase(Ease.InCubic));
            pulseSeq.Insert(at + PulseUp, t.DOLocalRotate(SpinDown[i], PulseDown, RotateMode.LocalAxisAdd).SetEase(Ease.InCubic));
        }
    }

    void KillPulse()
    {
        if (pulseSeq != null && pulseSeq.IsActive())
            pulseSeq.Kill();
        pulseSeq = null;
    }

    void ReleasePool()
    {
        KillPulse();

        if (cubeCam != null)
        {
            cubeCam.enabled = false;
            cubeCam.targetTexture = null;
        }

        if (cubeRt != null)
        {
            cubeRt.Release();
            Destroy(cubeRt);
            cubeRt = null;
        }

        if (cubeMats != null)
        {
            for (int i = 0; i < cubeMats.Length; i++)
            {
                if (cubeMats[i] != null)
                    Destroy(cubeMats[i]);
            }
            cubeMats = null;
        }

        if (cubeLayer != null)
        {
            Destroy(cubeLayer.gameObject);
            cubeLayer = null;
        }

        if (overlayCanvas != null)
        {
            Destroy(overlayCanvas.gameObject);
            overlayCanvas = null;
        }

        stageRoot = null;
        cubeCam = null;
        cubes = null;
        poolBuilt = false;
    }

    /// <summary>对齐局内方块：低 rim 自发光 + DepthLook，靠方向光分面，不要高亮糊成一片。</summary>
    static void ApplyCubeMaterial(Material mat, Color face)
    {
        if (mat == null) return;

        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", face);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", face);
        mat.color = face;

        if (mat.HasProperty("_Metallic"))
            mat.SetFloat("_Metallic", 0.08f);
        if (mat.HasProperty("_Smoothness"))
            mat.SetFloat("_Smoothness", 0.42f);

        // 与 GameUtils.BlockRimEmissionScale 同级，让明暗面露出来
        Color rim = face * GameUtils.BlockRimEmissionScale;
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.SetColor("_EmissionColor", rim);
            if (rim.maxColorComponent > 0.001f)
                mat.EnableKeyword("_EMISSION");
            else
                mat.DisableKeyword("_EMISSION");
        }

        GameUtils.ApplyBlockDepthLook(mat);
    }

    static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        for (int i = 0; i < go.transform.childCount; i++)
            SetLayerRecursive(go.transform.GetChild(i).gameObject, layer);
    }
}
