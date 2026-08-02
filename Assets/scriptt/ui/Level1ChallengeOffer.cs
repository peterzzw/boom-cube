// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 第 1 关引导结束后：「开启挑战」弹窗 → 屏幕破碎 → 加载第 2 关。
/// </summary>
public class Level1ChallengeOffer : MonoBehaviour
{
    static Level1ChallengeOffer instance;
    GameObject root;
    bool busy;
    bool visible;
    float ignoreInputUntil;

    /// <summary>「准备就绪」弹窗是否正在显示。</summary>
    public static bool IsVisible =>
        instance != null && instance.visible && instance.root != null && instance.root.activeInHierarchy;

    public static void Show()
    {
        if (instance == null)
        {
            var go = new GameObject("Level1ChallengeOffer");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<Level1ChallengeOffer>();
        }
        instance.busy = false;
        instance.BuildAndShow();
    }

    void Update()
    {
        if (!visible || busy || root == null || !root.activeInHierarchy)
            return;
        // 引导最后一步也是 Enter：同帧会误触「开启挑战」
        if (Time.unscaledTime < ignoreInputUntil)
            return;
        if (!Input.GetKeyDown(KeyCode.Return) && !Input.GetKeyDown(KeyCode.KeypadEnter))
            return;

        OnStartChallenge();
    }

    void BuildAndShow()
    {
        if (busy) return;
        ignoreInputUntil = Time.unscaledTime + 0.35f;
        if (root != null)
        {
            root.SetActive(true);
            visible = true;
            return;
        }

        root = new GameObject("ChallengeOfferUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(root);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        var rt = root.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        // 半透明遮罩
        var dimGo = new GameObject("Dim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        dimGo.transform.SetParent(root.transform, false);
        var dimRt = dimGo.GetComponent<RectTransform>();
        dimRt.anchorMin = Vector2.zero;
        dimRt.anchorMax = Vector2.one;
        dimRt.offsetMin = Vector2.zero;
        dimRt.offsetMax = Vector2.zero;
        var dimImg = dimGo.GetComponent<Image>();
        dimImg.color = new Color(0f, 0f, 0f, 0.72f);
        dimImg.raycastTarget = true;

        // 面板
        var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panelGo.transform.SetParent(root.transform, false);
        var panelRt = panelGo.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.5f, 0.5f);
        panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.pivot = new Vector2(0.5f, 0.5f);
        panelRt.sizeDelta = new Vector2(520f, 280f);
        panelRt.anchoredPosition = Vector2.zero;
        var panelImg = panelGo.GetComponent<Image>();
        panelImg.color = new Color(0.06f, 0.08f, 0.1f, 0.96f);
        panelImg.raycastTarget = true;

        // 标题
        var titleGo = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        titleGo.transform.SetParent(panelGo.transform, false);
        var titleRt = titleGo.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0.5f, 1f);
        titleRt.anchorMax = new Vector2(0.5f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f);
        titleRt.anchoredPosition = new Vector2(0f, -36f);
        titleRt.sizeDelta = new Vector2(460f, 48f);
        var title = titleGo.GetComponent<TextMeshProUGUI>();
        ApplyFont(title);
        title.text = "准备就绪";
        title.fontSize = 36f;
        title.alignment = TextAlignmentOptions.Center;
        title.color = new Color(0.85f, 0.95f, 1f, 1f);
        title.raycastTarget = false;

        // 副文
        var bodyGo = new GameObject("Body", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        bodyGo.transform.SetParent(panelGo.transform, false);
        var bodyRt = bodyGo.GetComponent<RectTransform>();
        bodyRt.anchorMin = new Vector2(0.5f, 0.5f);
        bodyRt.anchorMax = new Vector2(0.5f, 0.5f);
        bodyRt.pivot = new Vector2(0.5f, 0.5f);
        bodyRt.anchoredPosition = new Vector2(0f, 18f);
        bodyRt.sizeDelta = new Vector2(440f, 60f);
        var body = bodyGo.GetComponent<TextMeshProUGUI>();
        ApplyFont(body);
        body.text = "教程已完成，进入真正的挑战";
        body.fontSize = 22f;
        body.alignment = TextAlignmentOptions.Center;
        body.color = new Color(1f, 1f, 1f, 0.7f);
        body.raycastTarget = false;

        // 按钮
        var btnGo = new GameObject("StartBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(panelGo.transform, false);
        var btnRt = btnGo.GetComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(0.5f, 0f);
        btnRt.anchorMax = new Vector2(0.5f, 0f);
        btnRt.pivot = new Vector2(0.5f, 0f);
        btnRt.anchoredPosition = new Vector2(0f, 36f);
        btnRt.sizeDelta = new Vector2(280f, 64f);
        var btnImg = btnGo.GetComponent<Image>();
        btnImg.color = new Color(0f, 0.75f, 0.85f, 1f);
        var btn = btnGo.GetComponent<Button>();
        btn.targetGraphic = btnImg;
        btn.onClick.AddListener(OnStartChallenge);

        var btnLabelGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        btnLabelGo.transform.SetParent(btnGo.transform, false);
        var labelRt = btnLabelGo.GetComponent<RectTransform>();
        labelRt.anchorMin = Vector2.zero;
        labelRt.anchorMax = Vector2.one;
        labelRt.offsetMin = Vector2.zero;
        labelRt.offsetMax = Vector2.zero;
        var label = btnLabelGo.GetComponent<TextMeshProUGUI>();
        ApplyFont(label);
        label.text = "开启挑战";
        label.fontSize = 30f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;

        visible = true;
    }

    static void ApplyFont(TextMeshProUGUI tmp)
    {
        var font = Resources.Load<TMP_FontAsset>("Fonts/AlibabaPuHuiTi-3-55-Regular SDF");
        if (font == null)
            font = Resources.Load<TMP_FontAsset>("Fonts/NotoSansSC-Medium SDF");
        if (font != null)
        {
            tmp.font = font;
            if (font.material != null)
                tmp.fontSharedMaterial = font.material;
        }
    }

    void OnStartChallenge()
    {
        if (busy) return;
        busy = true;
        visible = false;

        if (root != null)
            root.SetActive(false);

        // 先清掉引导残留 UI，再碎屏
        if (UIManager.Instance != null)
            UIManager.Instance.ShowOnly("no");

        ScreenShatterFx.Play(BeginLevel2Load);
    }

    void BeginLevel2Load()
    {
        // 记第 1 关引导流程完成（与星数分开，重进仍可按此跳过）
        Level1.MarkLevel1TutorialFlowDone();
        SaveManager.UpdateLevelData(1, 10f, 3, 20f);

        StatusContant.levelIndex = 2;
        StatusContant.FILDTYPE = 1;
        LevelConfig config = LevelConfigLoader.Instance != null
            ? LevelConfigLoader.Instance.GetLevel(2)
            : null;
        if (config != null)
        {
            StatusContant.levelConfig = config;
            StatusContant.colorTypes = GameUtils.ConvertTypes(config.difficultyObject.paramsData.colorTypes);
        }

        if (LevelDataGenerator.LevelGenerators != null && LevelDataGenerator.LevelGenerators.Length > 0)
        {
            int index = GameConfig.GetLevelScriptSlot(StatusContant.levelIndex);
            if (index >= 0 && index < LevelDataGenerator.LevelGenerators.Length)
                LevelDataGenerator.LevelGenerators[index]();
        }

        StatusContant.cubeColor = GameUtils.GetRandomBrightColor();
        StatusContant.isToFuck = 1;
        StatusContant.isAutogenerate = 0;
        StatusContant.UPDATEFLAG = 1;
        StatusContant.FLAG = 1;
        StatusContant.GAMESTATUS = 1;
        Score2Manager.Instance?.resetScore();
        AchievementManager.Instance?.ResetPerGameAchievements();

        if (LevelManager.Instance != null && LevelManager.Instance.playerController != null)
        {
            LevelManager.Instance.playerController.clearTutorialPauseAutoFall = false;
            LevelManager.Instance.playerController.InterceptBoomChainFinish = null;
        }

        Level1BlackBackdrop.Clear();
        InputStatus.SetAll(true);
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        if (UIManager.Instance != null)
            UIManager.Instance.ShowOnly("ready");

        if (SceneSwitcher.Instance != null && StatusContant.levelConfig != null)
            ChapterSceneRouter.SwitchForCurrentLevel(StatusContant.levelConfig.scene);

        LevelAtmosphereGate.ApplyForCurrentLevel();
        GameUtils.ApplyLevelDownSpeed(0f, LevelManager.Instance != null ? LevelManager.Instance.playerController : null);
        if (StatusContant.down1_speed <= 0.0001f)
            StatusContant.down1_speed = 0.02f;
        PowerUI.Instance?.setDownSpeed();

        // 挑战过渡：跳过长加载条，直接开第 2 关，避免状态被拖死
        if (UIManager.Instance != null)
            UIManager.Instance.GoButtonClicked();

        busy = false;
        if (root != null)
            Destroy(root);
        root = null;
    }
}
