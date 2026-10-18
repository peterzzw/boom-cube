// SPDX-License-Identifier: MIT
using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 第 2 关开场：3 秒进度弹窗说明本关按键，随后蒙层收起，卡片滑到右侧变成键位条。
/// </summary>
public class Level2KeysIntroUi : MonoBehaviour
{
    static readonly Color IntroFill = new Color(0.05f, 0.06f, 0.10f, 0.94f);
    static readonly Color DockFill = new Color(0.03f, 0.04f, 0.07f, 0.78f);
    static readonly Color ToastBorder = new Color(0.55f, 0.90f, 1f, 0.42f);
    static readonly Color ProgressTrack = new Color(0.45f, 0.92f, 1f, 0.18f);
    static readonly Color DimFill = new Color(0f, 0f, 0f, 0.72f);
    static readonly Color Ink = new Color(0.92f, 0.96f, 0.99f, 0.96f);
    static readonly Color NameInk = new Color(0.70f, 0.78f, 0.86f, 0.92f);
    static readonly Color RowLine = new Color(1f, 1f, 1f, 0.06f);
    static readonly Color ChipFace = new Color(0.13f, 0.17f, 0.23f, 0.98f);
    static readonly Color ChipShadow = new Color(0.01f, 0.02f, 0.04f, 0.65f);
    static readonly Color ChipKey = new Color(0.95f, 0.98f, 1f, 1f);
    static readonly Color AccentCyan = new Color(0.45f, 0.92f, 1f, 0.90f);
    static readonly Color HeaderInk = new Color(0.78f, 0.90f, 0.96f, 0.92f);

    const float ProgressDur = 3f;
    const float MorphDur = 0.62f;
    const float IntroW = 640f;
    const float IntroH = 148f;
    const float DockW = 286f;
    const float DockRight = 44f;
    const float RowH = 42f;
    const float HeaderH = 32f;
    const float GearBtnSize = 20f;
    const float ProgressH = 3f;
    const float ChipH = 26f;
    const float ChipGap = 6f;
    const int CanvasSort = 30060;

    static readonly (string locKey, string fallback, string[] actions)[] Rows =
    {
        ("Info_MoveLeft", "左移动", new[] { "moveleft" }),
        ("Info_MoveRight", "右移动", new[] { "moveright" }),
        ("Info_ShapeSwitch", "形状切换", new[] { "shapeswitch", "shapeswitchback" }),
        ("Level2_KeysIntro_HardDrop", "硬下落", new[] { "fastdrop" }),
        ("Level2_KeysIntro_SoftDrop", "软下落", new[] { "fastdrop_enter" }),
    };

    static readonly (string locKey, string fallback, string[] actions)[] ExtraRows =
    {
        ("Info_MoveForward", "向前", new[] { "moveforward" }),
        ("Info_MoveBackward", "向后", new[] { "movebackward" }),
    };

    static readonly (string locKey, string fallback, string[] actions)[] LookRows =
    {
        ("Info_LookDown", "俯视", new[] { "lookdown" }),
        ("Info_LookUp", "仰视", new[] { "lookup" }),
    };

    static readonly (string locKey, string fallback, string[] actions)[] RotateRows =
    {
        ("Info_RotateLeft", "左旋转", new[] { "roteleft" }),
        ("Info_RotateRight", "右旋转", new[] { "roteright" }),
    };

    static Level2KeysIntroUi instance;
    static Sprite whiteSprite;

    GameObject root;
    GameObject continueBtn;
    CanvasGroup dimGroup;
    CanvasGroup introGroup;
    CanvasGroup dockGroup;
    CanvasGroup progressGroup;
    RectTransform toastRt;
    Image toastImg;
    Outline toastOutline;
    RectTransform progressFillRt;
    Text bodyLabel;
    Text dockTitleLabel;
    Text[] rowNameLabels;
    Text[][] rowKeyLabels;
    readonly List<GameObject> extraRowGos = new List<GameObject>();
    readonly List<Text> extraNameLabels = new List<Text>();
    readonly List<Text[]> extraKeyLabels = new List<Text[]>();
    readonly List<(string locKey, string fallback, string[] actions)> extraSpecs =
        new List<(string locKey, string fallback, string[] actions)>();
    bool extraAdded;
    bool lookAdded;
    bool rotateAdded;
    GameObject gearBtn;
    RectTransform gearRt;
    CanvasGroup gearCg;
    Action onReady;
    bool overlaying;
    bool waitingConfirm;
    bool morphing;
    bool docked;
    float progressT;
    float ignoreInputUntil;

    public static bool IsBlocking =>
        instance != null && (instance.overlaying || instance.morphing);

    public static bool IsVisible =>
        instance != null && instance.root != null && instance.root.activeInHierarchy;

    public static void Show(Action onReady)
    {
        if (instance == null)
        {
            var go = new GameObject(nameof(Level2KeysIntroUi));
            DontDestroyOnLoad(go);
            instance = go.AddComponent<Level2KeysIntroUi>();
        }
        instance.ShowInternal(onReady);
    }

    public static void ShowDockReady(Action onReady, bool includeLook = false)
    {
        if (instance == null)
        {
            var go = new GameObject(nameof(Level2KeysIntroUi));
            DontDestroyOnLoad(go);
            instance = go.AddComponent<Level2KeysIntroUi>();
        }
        instance.ShowDockReadyInternal(onReady, includeLook);
    }

    public static void Hide()
    {
        if (instance == null)
            return;
        instance.HideInternal();
    }

    public static void AppendFrontBackKeys(Action onDone)
    {
        if (instance == null || instance.root == null || !instance.root.activeInHierarchy || !instance.docked)
        {
            onDone?.Invoke();
            return;
        }
        instance.AppendExtraInternal(ExtraRows, ref instance.extraAdded, true, onDone);
    }

    public static void AppendLookKeys(Action onDone)
    {
        if (instance == null || instance.root == null || !instance.root.activeInHierarchy || !instance.docked)
        {
            onDone?.Invoke();
            return;
        }
        instance.AppendExtraInternal(LookRows, ref instance.lookAdded, true, onDone);
    }

    public static void AppendRotateKeys(Action onDone)
    {
        if (instance == null || instance.root == null || !instance.root.activeInHierarchy || !instance.docked)
        {
            onDone?.Invoke();
            return;
        }
        instance.AppendExtraInternal(RotateRows, ref instance.rotateAdded, true, onDone);
    }

    public static void ShowSettingsGear()
    {
        if (instance == null || !instance.docked)
            return;
        instance.ShowSettingsGearInternal();
    }

    public static void RefreshKeyLabels()
    {
        if (instance != null)
            instance.RefreshTexts();
    }

    void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += RefreshTexts;
    }

    void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= RefreshTexts;
    }

    void ShowInternal(Action callback)
    {
        onReady = callback;
        overlaying = true;
        waitingConfirm = false;
        morphing = false;
        docked = false;
        progressT = 0f;
        ignoreInputUntil = float.PositiveInfinity;
        KillMorph();
        EnsureEventSystem();
        if (root == null)
            BuildUi();
        ResetIntroLayout();
        RefreshTexts();
        SetProgress(0f);
        root.SetActive(true);
        PlayEnter();
        HintOverlayAudio.Pause();
        if (UIManager.Instance != null)
            UIManager.Instance.HideSettingKeyPanel();
        InputStatus.SetAll(false);
        PlayerController pc = PlayerController.Instance;
        if (pc != null)
            pc.clearTutorialPauseAutoFall = true;
    }

    void HideInternal()
    {
        bool wasOn = overlaying || docked || morphing;
        overlaying = false;
        waitingConfirm = false;
        morphing = false;
        docked = false;
        onReady = null;
        HideSettingsGear();
        KillMorph();
        if (root != null)
            root.SetActive(false);
        if (wasOn)
            HintOverlayAudio.Resume();
    }

    void PlayEnter()
    {
        if (dimGroup != null)
        {
            dimGroup.alpha = 0f;
            dimGroup.DOFade(1f, 0.22f).SetUpdate(true).SetEase(Ease.OutCubic);
        }
        if (introGroup != null)
        {
            introGroup.alpha = 0f;
            introGroup.DOFade(1f, 0.24f).SetDelay(0.05f).SetUpdate(true);
        }
        if (toastRt != null)
        {
            toastRt.localScale = Vector3.one * 0.94f;
            toastRt.DOScale(1f, 0.32f).SetEase(Ease.OutCubic).SetUpdate(true);
        }
        UiButtonClickSfx.PlayPopupAppear();
    }

    void Update()
    {
        if (root != null && root.activeInHierarchy && PadInput.ConsumeChanged())
            RefreshTexts();
        if (!overlaying || morphing || root == null || !root.activeInHierarchy)
            return;
        if (PauseMenuUi.IsOpen)
            return;

        if (waitingConfirm)
        {
            if (Time.unscaledTime < ignoreInputUntil)
                return;
            if (PressedEnter())
                OnConfirm();
            return;
        }

        progressT += Time.unscaledDeltaTime / ProgressDur;
        if (progressT >= 1f)
        {
            progressT = 1f;
            SetProgress(1f);
            ShowConfirm();
            return;
        }
        SetProgress(progressT);
    }

    void ShowConfirm()
    {
        waitingConfirm = true;
        ignoreInputUntil = Time.unscaledTime + 0.12f;
        if (continueBtn == null)
            return;
        continueBtn.SetActive(true);
        continueBtn.transform.SetAsLastSibling();
        GuideContinueButtonStyle.RefreshTexts(continueBtn.GetComponent<RectTransform>());
        SelectContinueButton();
    }

    void OnConfirm()
    {
        if (!waitingConfirm || morphing || docked)
            return;
        if (Time.unscaledTime < ignoreInputUntil)
            return;
        waitingConfirm = false;
        UiButtonClickSfx.PlayClick();
        UiButtonClickSfx.PlayPopupFly();
        if (continueBtn != null)
            continueBtn.SetActive(false);
        BeginMorph();
    }

    static bool PressedEnter()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null
            && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            return true;
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
    }

    void SelectContinueButton()
    {
        if (EventSystem.current == null || continueBtn == null || !continueBtn.activeInHierarchy)
            return;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(continueBtn);
    }

    void BeginMorph()
    {
        if (morphing || docked)
            return;
        waitingConfirm = false;
        morphing = true;
        SetProgress(1f);
        KillMorph();
        if (continueBtn != null)
            continueBtn.SetActive(false);

        if (dimGroup != null)
        {
            dimGroup.blocksRaycasts = false;
            dimGroup.DOFade(0f, 0.34f).SetUpdate(true).SetEase(Ease.OutCubic);
        }
        if (introGroup != null)
            introGroup.DOFade(0f, 0.18f).SetUpdate(true);
        if (progressGroup != null)
            progressGroup.DOFade(0f, 0.16f).SetUpdate(true);
        if (dockGroup != null)
        {
            dockGroup.alpha = 0f;
            dockGroup.gameObject.SetActive(true);
            dockGroup.DOFade(1f, 0.34f).SetDelay(0.22f).SetUpdate(true);
        }

        float parentW = ((RectTransform)toastRt.parent).rect.width;
        toastRt.anchorMin = new Vector2(1f, 0.5f);
        toastRt.anchorMax = new Vector2(1f, 0.5f);
        toastRt.pivot = new Vector2(0.5f, 0.5f);
        toastRt.anchoredPosition = new Vector2(-parentW * 0.5f, 0f);
        toastRt.sizeDelta = new Vector2(IntroW, IntroH);

        float dockH = HeaderH + Rows.Length * RowH + 16f;
        float dockX = -(DockRight + DockW * 0.5f);
        Sequence seq = DOTween.Sequence().SetUpdate(true).SetId("Level2KeysIntroMorph");
        seq.Join(toastRt.DOAnchorPos(new Vector2(dockX, 0f), MorphDur).SetEase(Ease.InOutCubic));
        seq.Join(toastRt.DOSizeDelta(new Vector2(DockW, dockH), MorphDur).SetEase(Ease.InOutCubic));
        seq.OnComplete(FinishMorph);
    }

    void FinishMorph()
    {
        morphing = false;
        docked = true;
        overlaying = false;
        if (dimGroup != null)
            dimGroup.gameObject.SetActive(false);
        if (introGroup != null)
            introGroup.gameObject.SetActive(false);
        if (progressGroup != null)
            progressGroup.gameObject.SetActive(false);
        ApplyCardStyle(true);

        HintOverlayAudio.Resume();
        InputStatus.SetAll(true);
        PlayerController pc = PlayerController.Instance;
        if (pc != null)
            pc.clearTutorialPauseAutoFall = false;
        Action cb = onReady;
        onReady = null;
        cb?.Invoke();
    }

    void ShowDockReadyInternal(Action callback, bool includeLook)
    {
        onReady = null;
        overlaying = false;
        waitingConfirm = false;
        morphing = false;
        docked = true;
        KillMorph();
        EnsureEventSystem();
        if (root == null)
            BuildUi();
        ResetIntroLayout();
        extraAdded = true;
        lookAdded = includeLook;
        rotateAdded = false;
        AddExtraRows(ExtraRows, false);
        if (includeLook)
            AddExtraRows(LookRows, false);
        ApplyDockLayout(true);
        RefreshTexts();
        root.SetActive(true);
        if (UIManager.Instance != null)
            UIManager.Instance.HideSettingKeyPanel();
        HintOverlayAudio.Resume();
        InputStatus.SetAll(true);
        PlayerController pc = PlayerController.Instance;
        if (pc != null)
            pc.clearTutorialPauseAutoFall = false;
        callback?.Invoke();
    }

    void ApplyDockLayout(bool includeFrontBack)
    {
        if (dimGroup != null)
            dimGroup.gameObject.SetActive(false);
        if (introGroup != null)
            introGroup.gameObject.SetActive(false);
        if (progressGroup != null)
            progressGroup.gameObject.SetActive(false);
        if (continueBtn != null)
            continueBtn.SetActive(false);
        if (dockGroup != null)
        {
            dockGroup.gameObject.SetActive(true);
            dockGroup.alpha = 1f;
        }
        ApplyCardStyle(true);

        float extra = extraSpecs.Count;
        float dockH = HeaderH + (Rows.Length + extra) * RowH + 14f;
        toastRt.anchorMin = new Vector2(1f, 0.5f);
        toastRt.anchorMax = new Vector2(1f, 0.5f);
        toastRt.pivot = new Vector2(0.5f, 0.5f);
        toastRt.anchoredPosition = new Vector2(-(DockRight + DockW * 0.5f), 0f);
        toastRt.sizeDelta = new Vector2(DockW, dockH);
        toastRt.localScale = Vector3.one;
    }

    void AppendExtraInternal(
        (string locKey, string fallback, string[] actions)[] specs,
        ref bool addedFlag,
        bool flyIn,
        Action onDone)
    {
        if (addedFlag)
        {
            onDone?.Invoke();
            return;
        }
        addedFlag = true;
        if (dockGroup == null || toastRt == null || specs == null || specs.Length == 0)
        {
            onDone?.Invoke();
            return;
        }

        dockGroup.gameObject.SetActive(true);
        int fromIndex = extraRowGos.Count;
        AddExtraRows(specs, flyIn);
        RefreshTexts();
        float dockH = HeaderH + (Rows.Length + extraSpecs.Count) * RowH + 14f;
        toastRt.DOSizeDelta(new Vector2(DockW, dockH), 0.28f)
            .SetEase(Ease.OutCubic)
            .SetUpdate(true)
            .SetId("Level2KeysIntroFly");

        if (!flyIn)
        {
            onDone?.Invoke();
            return;
        }

        Vector2 fromScreen;
        if (!Level2ClearHintUi.TryGetToastScreenPoint(out fromScreen))
            fromScreen = new Vector2(Screen.width * 0.5f, Screen.height * 0.62f);

        int pending = extraRowGos.Count - fromIndex;
        if (pending <= 0)
        {
            onDone?.Invoke();
            return;
        }

        for (int i = fromIndex; i < extraRowGos.Count; i++)
        {
            int captured = i;
            int local = i - fromIndex;
            float delay = 0.34f + local * 0.10f;
            DOVirtual.DelayedCall(delay, () =>
            {
                FlyRowIntoDock(extraRowGos[captured], fromScreen, (1 - local) * 44f, () =>
                {
                    pending--;
                    if (pending <= 0)
                        onDone?.Invoke();
                });
            }).SetUpdate(true).SetId("Level2KeysIntroFly");
        }
    }

    void AddExtraRows((string locKey, string fallback, string[] actions)[] specs, bool startHidden)
    {
        if (specs == null || dockGroup == null)
            return;
        int baseCount = Rows.Length + extraSpecs.Count;
        for (int i = 0; i < specs.Length; i++)
        {
            var spec = specs[i];
            extraSpecs.Add(spec);
            int index = baseCount + i;
            GameObject row = CreateDockRow(dockGroup.transform, spec.actions, index, i < specs.Length - 1, i == 0);
            extraRowGos.Add(row);
            extraNameLabels.Add(row.transform.Find("Name").GetComponent<Text>());
            Text[] keys = new Text[spec.actions.Length];
            for (int k = 0; k < spec.actions.Length; k++)
            {
                Transform chip = row.transform.Find("Chip_" + spec.actions[k]);
                keys[k] = chip != null ? chip.GetComponentInChildren<Text>(true) : null;
            }
            extraKeyLabels.Add(keys);
            var cg = row.GetComponent<CanvasGroup>();
            if (cg == null)
                cg = row.AddComponent<CanvasGroup>();
            cg.alpha = startHidden ? 0f : 1f;
        }
    }

    void FlyRowIntoDock(GameObject dest, Vector2 fromScreen, float startYOffset, Action onLanded)
    {
        if (dest == null || root == null)
        {
            onLanded?.Invoke();
            return;
        }

        Canvas canvas = root.GetComponent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
        var canvasRt = root.GetComponent<RectTransform>();
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, fromScreen, cam, out Vector2 startLocal);
        startLocal.y += startYOffset;

        GameObject fly = UnityEngine.Object.Instantiate(dest, root.transform, false);
        fly.name = "Fly_" + dest.name;
        var flyRt = fly.GetComponent<RectTransform>();
        flyRt.anchorMin = flyRt.anchorMax = new Vector2(0.5f, 0.5f);
        flyRt.pivot = new Vector2(0.5f, 0.5f);
        flyRt.sizeDelta = new Vector2(DockW - 20f, RowH);
        flyRt.anchoredPosition = startLocal;
        flyRt.localScale = Vector3.one * 1.16f;
        var flyCg = fly.GetComponent<CanvasGroup>() ?? fly.AddComponent<CanvasGroup>();
        flyCg.alpha = 0f;
        var flyImg = fly.GetComponent<Image>();
        if (flyImg != null)
            flyImg.color = new Color(0.05f, 0.07f, 0.11f, 0.94f);
        Outline flyOl = fly.GetComponent<Outline>();
        if (flyOl == null)
            flyOl = fly.AddComponent<Outline>();
        flyOl.effectColor = AccentCyan;
        flyOl.effectDistance = new Vector2(1.2f, -1.2f);

        Vector2 endScreen = RectTransformUtility.WorldToScreenPoint(cam, dest.transform.position);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, endScreen, cam, out Vector2 endLocal);

        flyCg.DOFade(1f, 0.12f).SetUpdate(true).SetId("Level2KeysIntroFly");
        Sequence seq = DOTween.Sequence().SetUpdate(true).SetId("Level2KeysIntroFly");
        seq.Append(flyRt.DOAnchorPos(endLocal, 0.52f).SetEase(Ease.InOutCubic));
        seq.Join(flyRt.DOScale(1f, 0.52f).SetEase(Ease.InOutCubic));
        seq.OnComplete(() =>
        {
            var destCg = dest.GetComponent<CanvasGroup>();
            if (destCg != null)
                destCg.alpha = 1f;
            if (fly != null)
                UnityEngine.Object.Destroy(fly);
            onLanded?.Invoke();
        });
    }

    void ClearExtraRows()
    {
        extraAdded = false;
        lookAdded = false;
        rotateAdded = false;
        extraSpecs.Clear();
        DOTween.Kill("Level2KeysIntroFly");
        if (root != null)
        {
            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = root.transform.GetChild(i);
                if (child != null && child.name.StartsWith("Fly_"))
                    UnityEngine.Object.Destroy(child.gameObject);
            }
        }
        for (int i = 0; i < extraRowGos.Count; i++)
        {
            if (extraRowGos[i] != null)
                UnityEngine.Object.Destroy(extraRowGos[i]);
        }
        extraRowGos.Clear();
        extraNameLabels.Clear();
        extraKeyLabels.Clear();
        HideSettingsGear();
    }

    void ResetIntroLayout()
    {
        ClearExtraRows();
        if (dimGroup != null)
        {
            dimGroup.gameObject.SetActive(true);
            dimGroup.alpha = 1f;
            dimGroup.blocksRaycasts = true;
        }
        if (introGroup != null)
        {
            introGroup.gameObject.SetActive(true);
            introGroup.alpha = 1f;
        }
        if (dockGroup != null)
        {
            dockGroup.alpha = 0f;
            dockGroup.gameObject.SetActive(false);
        }
        if (progressGroup != null)
        {
            progressGroup.gameObject.SetActive(true);
            progressGroup.alpha = 1f;
        }
        if (continueBtn != null)
            continueBtn.SetActive(false);

        toastRt.anchorMin = new Vector2(0.5f, 0.5f);
        toastRt.anchorMax = new Vector2(0.5f, 0.5f);
        toastRt.pivot = new Vector2(0.5f, 0.5f);
        toastRt.anchoredPosition = Vector2.zero;
        toastRt.sizeDelta = new Vector2(IntroW, IntroH);
        toastRt.localScale = Vector3.one;
        ApplyCardStyle(false);
    }

    void ApplyCardStyle(bool asDock)
    {
        if (toastImg != null)
            toastImg.color = asDock ? DockFill : IntroFill;
        if (toastOutline != null)
        {
            toastOutline.effectColor = asDock
                ? new Color(0.45f, 0.92f, 1f, 0.22f)
                : new Color(0.45f, 0.92f, 1f, 0.55f);
            toastOutline.effectDistance = asDock ? new Vector2(1f, -1f) : new Vector2(2f, -2f);
        }
    }

    void KillMorph()
    {
        DOTween.Kill("Level2KeysIntroMorph");
        DOTween.Kill("Level2KeysIntroFly");
        if (toastRt != null)
            DOTween.Kill(toastRt);
        if (dimGroup != null)
            DOTween.Kill(dimGroup);
        if (introGroup != null)
            DOTween.Kill(introGroup);
        if (dockGroup != null)
            DOTween.Kill(dockGroup);
        if (progressGroup != null)
            DOTween.Kill(progressGroup);
    }

    void SetProgress(float t)
    {
        if (progressFillRt == null)
            return;
        t = Mathf.Clamp01(t);
        progressFillRt.anchorMin = Vector2.zero;
        progressFillRt.anchorMax = new Vector2(t, 1f);
        progressFillRt.offsetMin = Vector2.zero;
        progressFillRt.offsetMax = Vector2.zero;
    }

    void RefreshTexts()
    {
        if (bodyLabel != null)
        {
            bodyLabel.font = LocalizationManager.GetCurrentOsFont(26);
            bodyLabel.text = Loc("Level2_KeysIntro_Body", "左右平移找位置，变形换姿态，下落锁定。");
        }
        if (dockTitleLabel != null)
        {
            dockTitleLabel.font = LocalizationManager.GetCurrentOsFont(14);
            dockTitleLabel.color = HeaderInk;
            dockTitleLabel.text = Loc("Info_KeyInfo", "按键说明");
        }
        if (continueBtn != null && continueBtn.activeSelf)
            GuideContinueButtonStyle.RefreshTexts(continueBtn.GetComponent<RectTransform>());
        if (rowNameLabels == null)
            return;
        for (int i = 0; i < Rows.Length; i++)
        {
            if (rowNameLabels[i] != null)
            {
                rowNameLabels[i].font = LocalizationManager.GetCurrentOsFont(18);
                rowNameLabels[i].color = NameInk;
                rowNameLabels[i].text = Loc(Rows[i].locKey, Rows[i].fallback);
                if (rowNameLabels[i].transform.parent != null)
                    rowNameLabels[i].transform.parent.gameObject.SetActive(!PadInput.HidesKeyRow(Rows[i].actions[0]));
            }
            Text[] keys = rowKeyLabels[i];
            if (keys == null)
                continue;
            string[] actions = Rows[i].actions;
            for (int k = 0; k < keys.Length && k < actions.Length; k++)
            {
                if (keys[k] == null)
                    continue;
                keys[k].font = LocalizationManager.GetCurrentOsFont(18);
                keys[k].color = ChipKey;
                keys[k].text = PadInput.Symbol(actions[k]);
                if (keys[k].transform.parent != null)
                    keys[k].transform.parent.gameObject.SetActive(!PadInput.HidesKeyRow(actions[k]));
            }
        }
        for (int i = 0; i < extraNameLabels.Count && i < extraSpecs.Count; i++)
        {
            if (extraNameLabels[i] != null)
            {
                extraNameLabels[i].font = LocalizationManager.GetCurrentOsFont(18);
                extraNameLabels[i].color = NameInk;
                extraNameLabels[i].text = Loc(extraSpecs[i].locKey, extraSpecs[i].fallback);
                if (extraNameLabels[i].transform.parent != null)
                    extraNameLabels[i].transform.parent.gameObject.SetActive(!PadInput.HidesKeyRow(extraSpecs[i].actions[0]));
            }
            Text[] keys = extraKeyLabels[i];
            if (keys == null)
                continue;
            string[] actions = extraSpecs[i].actions;
            for (int k = 0; k < keys.Length && k < actions.Length; k++)
            {
                if (keys[k] == null)
                    continue;
                keys[k].font = LocalizationManager.GetCurrentOsFont(18);
                keys[k].color = ChipKey;
                keys[k].text = PadInput.Symbol(actions[k]);
                if (keys[k].transform.parent != null)
                    keys[k].transform.parent.gameObject.SetActive(!PadInput.HidesKeyRow(actions[k]));
            }
        }
    }

    static string Loc(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        return string.IsNullOrEmpty(t) || t == key ? fallback : t;
    }

    void BuildUi()
    {
        root = new GameObject("Level2KeysIntroCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(root);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = CanvasSort;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var rt = root.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var dimGo = new GameObject("Dim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        dimGo.transform.SetParent(root.transform, false);
        dimGroup = dimGo.GetComponent<CanvasGroup>();
        Stretch(dimGo.GetComponent<RectTransform>());
        var dimImg = dimGo.GetComponent<Image>();
        dimImg.sprite = WhiteSprite();
        dimImg.color = DimFill;
        dimImg.raycastTarget = true;

        var toastGo = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        toastGo.transform.SetParent(root.transform, false);
        toastRt = toastGo.GetComponent<RectTransform>();
        toastImg = toastGo.GetComponent<Image>();
        toastImg.sprite = WhiteSprite();
        toastImg.color = IntroFill;
        toastImg.raycastTarget = false;
        toastOutline = toastGo.GetComponent<Outline>();
        toastOutline.effectColor = ToastBorder;
        toastOutline.effectDistance = new Vector2(2f, -2f);

        var accent = new GameObject("Accent", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        accent.transform.SetParent(toastGo.transform, false);
        var accentRt = accent.GetComponent<RectTransform>();
        accentRt.anchorMin = new Vector2(0f, 0f);
        accentRt.anchorMax = new Vector2(0f, 1f);
        accentRt.pivot = new Vector2(0f, 0.5f);
        accentRt.anchoredPosition = Vector2.zero;
        accentRt.sizeDelta = new Vector2(2f, 0f);
        var accentImg = accent.GetComponent<Image>();
        accentImg.sprite = WhiteSprite();
        accentImg.color = AccentCyan;
        accentImg.raycastTarget = false;

        var introGo = new GameObject("Intro", typeof(RectTransform), typeof(CanvasGroup));
        introGo.transform.SetParent(toastGo.transform, false);
        introGroup = introGo.GetComponent<CanvasGroup>();
        Stretch(introGo.GetComponent<RectTransform>(), 22f, 18f, 22f, 14f);
        introGroup.blocksRaycasts = false;

        bodyLabel = MakeText(introGo.transform, "Body", 26, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
        var bodyRt = bodyLabel.rectTransform;
        bodyRt.anchorMin = Vector2.zero;
        bodyRt.anchorMax = Vector2.one;
        bodyRt.offsetMin = new Vector2(0f, 8f);
        bodyRt.offsetMax = new Vector2(0f, -4f);
        bodyLabel.horizontalOverflow = HorizontalWrapMode.Wrap;

        var trackGo = new GameObject("ProgressTrack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        trackGo.transform.SetParent(toastGo.transform, false);
        progressGroup = trackGo.GetComponent<CanvasGroup>();
        var trackRt = trackGo.GetComponent<RectTransform>();
        trackRt.anchorMin = new Vector2(0f, 0f);
        trackRt.anchorMax = new Vector2(1f, 0f);
        trackRt.pivot = new Vector2(0.5f, 0f);
        trackRt.anchoredPosition = Vector2.zero;
        trackRt.sizeDelta = new Vector2(0f, ProgressH);
        var trackImg = trackGo.GetComponent<Image>();
        trackImg.sprite = WhiteSprite();
        trackImg.color = ProgressTrack;
        trackImg.raycastTarget = false;

        var fillGo = new GameObject("ProgressFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fillGo.transform.SetParent(trackGo.transform, false);
        progressFillRt = fillGo.GetComponent<RectTransform>();
        var fillImg = fillGo.GetComponent<Image>();
        fillImg.sprite = WhiteSprite();
        fillImg.color = AccentCyan;
        fillImg.raycastTarget = false;

        var dockGo = new GameObject("Dock", typeof(RectTransform), typeof(CanvasGroup));
        dockGo.transform.SetParent(toastGo.transform, false);
        dockGroup = dockGo.GetComponent<CanvasGroup>();
        Stretch(dockGo.GetComponent<RectTransform>(), 12f, 6f, 12f, 6f);
        dockGroup.blocksRaycasts = false;
        dockGroup.alpha = 0f;
        dockGo.SetActive(false);

        var header = new GameObject("Header", typeof(RectTransform));
        header.transform.SetParent(dockGo.transform, false);
        var headerRt = header.GetComponent<RectTransform>();
        headerRt.anchorMin = new Vector2(0f, 1f);
        headerRt.anchorMax = new Vector2(1f, 1f);
        headerRt.pivot = new Vector2(0.5f, 1f);
        headerRt.anchoredPosition = Vector2.zero;
        headerRt.sizeDelta = new Vector2(0f, HeaderH);

        dockTitleLabel = MakeText(header.transform, "DockTitle", 14, HeaderInk, FontStyle.Bold, TextAnchor.MiddleLeft);
        var dockTitleRt = dockTitleLabel.rectTransform;
        Stretch(dockTitleRt, 10f, 0f, 8f, 0f);

        var headLine = new GameObject("HeaderLine", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        headLine.transform.SetParent(header.transform, false);
        var headLineRt = headLine.GetComponent<RectTransform>();
        headLineRt.anchorMin = new Vector2(0f, 0f);
        headLineRt.anchorMax = new Vector2(1f, 0f);
        headLineRt.pivot = new Vector2(0.5f, 0.5f);
        headLineRt.anchoredPosition = Vector2.zero;
        headLineRt.sizeDelta = new Vector2(-8f, 1f);
        var headLineImg = headLine.GetComponent<Image>();
        headLineImg.sprite = WhiteSprite();
        headLineImg.color = new Color(0.45f, 0.92f, 1f, 0.16f);
        headLineImg.raycastTarget = false;

        EnsureGearButton(header.transform);

        rowNameLabels = new Text[Rows.Length];
        rowKeyLabels = new Text[Rows.Length][];
        for (int i = 0; i < Rows.Length; i++)
        {
            GameObject row = CreateDockRow(dockGo.transform, Rows[i].actions, i, i < Rows.Length - 1, false);
            rowNameLabels[i] = row.transform.Find("Name").GetComponent<Text>();
            string[] actions = Rows[i].actions;
            rowKeyLabels[i] = new Text[actions.Length];
            for (int k = 0; k < actions.Length; k++)
            {
                Transform chip = row.transform.Find("Chip_" + actions[k]);
                rowKeyLabels[i][k] = chip != null ? chip.GetComponentInChildren<Text>(true) : null;
            }
        }

        continueBtn = new GameObject("ContinueBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        continueBtn.transform.SetParent(root.transform, false);
        continueBtn.SetActive(false);
        var btnRt = continueBtn.GetComponent<RectTransform>();
        GuideContinueButtonStyle.PlaceAndStyle(btnRt);
        var btn = continueBtn.GetComponent<Button>();
        btn.onClick.AddListener(OnConfirm);
        UiButtonClickSfx.Bind(btn);
    }

    static void EnsureEventSystem()
    {
        if (EventSystem.current != null)
            return;
        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        DontDestroyOnLoad(es);
    }

    static float ChipWidthFor(string action)
    {
        if (action == "fastdrop_enter")
            return 58f;
        if (action == "fastdrop")
            return 42f;
        return 36f;
    }

    static float ChipsWidth(string[] actions)
    {
        if (actions == null || actions.Length == 0)
            return 0f;
        float w = 0f;
        for (int i = 0; i < actions.Length; i++)
            w += ChipWidthFor(actions[i]);
        w += Mathf.Max(0, actions.Length - 1) * ChipGap;
        return w;
    }

    GameObject CreateDockRow(Transform parent, string[] actions, int index, bool addBottomLine, bool addTopLine)
    {
        float y = -(HeaderH + index * RowH);
        var row = new GameObject("Row_" + actions[0], typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        row.transform.SetParent(parent, false);
        var rowRt = row.GetComponent<RectTransform>();
        rowRt.anchorMin = new Vector2(0f, 1f);
        rowRt.anchorMax = new Vector2(1f, 1f);
        rowRt.pivot = new Vector2(0.5f, 1f);
        rowRt.anchoredPosition = new Vector2(0f, y);
        rowRt.sizeDelta = new Vector2(0f, RowH);
        var rowImg = row.GetComponent<Image>();
        rowImg.sprite = WhiteSprite();
        rowImg.color = Color.clear;
        rowImg.raycastTarget = false;

        if (addBottomLine)
            AddRowLine(row.transform, false);
        if (addTopLine)
            AddRowLine(row.transform, true);

        float chipsW = ChipsWidth(actions);
        Text name = MakeText(row.transform, "Name", 18, NameInk, FontStyle.Normal, TextAnchor.MiddleLeft);
        var nameRt = name.rectTransform;
        nameRt.anchorMin = Vector2.zero;
        nameRt.anchorMax = Vector2.one;
        nameRt.offsetMin = new Vector2(10f, 0f);
        nameRt.offsetMax = new Vector2(-(chipsW + 14f), 0f);

        float x = -6f;
        for (int k = actions.Length - 1; k >= 0; k--)
        {
            float w = ChipWidthFor(actions[k]);
            MakeChip(row.transform, "Chip_" + actions[k], x, w);
            x -= w + ChipGap;
        }
        return row;
    }

    void AddRowLine(Transform row, bool top)
    {
        var line = new GameObject(top ? "TopLine" : "Line", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        line.transform.SetParent(row, false);
        var lineRt = line.GetComponent<RectTransform>();
        lineRt.anchorMin = new Vector2(0f, top ? 1f : 0f);
        lineRt.anchorMax = new Vector2(1f, top ? 1f : 0f);
        lineRt.pivot = new Vector2(0.5f, top ? 1f : 0f);
        lineRt.anchoredPosition = Vector2.zero;
        lineRt.sizeDelta = new Vector2(0f, 1f);
        var lineImg = line.GetComponent<Image>();
        lineImg.sprite = WhiteSprite();
        lineImg.color = RowLine;
        lineImg.raycastTarget = false;
    }

    Text MakeChip(Transform parent, string name, float x, float width)
    {
        var chip = new GameObject(name, typeof(RectTransform));
        chip.transform.SetParent(parent, false);
        var chipRt = chip.GetComponent<RectTransform>();
        chipRt.anchorMin = new Vector2(1f, 0.5f);
        chipRt.anchorMax = new Vector2(1f, 0.5f);
        chipRt.pivot = new Vector2(1f, 0.5f);
        chipRt.anchoredPosition = new Vector2(x, 0f);
        chipRt.sizeDelta = new Vector2(width, ChipH);

        var shadow = new GameObject("Shadow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        shadow.transform.SetParent(chip.transform, false);
        var shadowRt = shadow.GetComponent<RectTransform>();
        Stretch(shadowRt, 1f, -2f, 1f, 2f);
        var shadowImg = shadow.GetComponent<Image>();
        shadowImg.sprite = WhiteSprite();
        shadowImg.color = ChipShadow;
        shadowImg.raycastTarget = false;

        var face = new GameObject("Face", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        face.transform.SetParent(chip.transform, false);
        var faceRt = face.GetComponent<RectTransform>();
        Stretch(faceRt, 0f, 3f, 0f, 0f);
        var faceImg = face.GetComponent<Image>();
        faceImg.sprite = WhiteSprite();
        faceImg.color = ChipFace;
        faceImg.raycastTarget = false;
        var faceOl = face.GetComponent<Outline>();
        faceOl.effectColor = new Color(1f, 1f, 1f, 0.08f);
        faceOl.effectDistance = new Vector2(1f, -1f);

        Text key = MakeText(face.transform, "Key", 16, ChipKey, FontStyle.Bold, TextAnchor.MiddleCenter);
        Stretch(key.rectTransform);
        return key;
    }

    void EnsureGearButton(Transform header)
    {
        if (gearBtn != null)
            return;
        gearBtn = new GameObject("SettingsGear", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(CanvasGroup));
        gearBtn.transform.SetParent(header, false);
        gearRt = gearBtn.GetComponent<RectTransform>();
        gearRt.anchorMin = gearRt.anchorMax = new Vector2(1f, 0.5f);
        gearRt.pivot = new Vector2(1f, 0.5f);
        gearRt.anchoredPosition = new Vector2(-6f, 0f);
        gearRt.sizeDelta = new Vector2(GearBtnSize, GearBtnSize);
        gearCg = gearBtn.GetComponent<CanvasGroup>();
        gearCg.ignoreParentGroups = true;
        gearCg.blocksRaycasts = true;
        gearCg.interactable = true;
        var bg = gearBtn.GetComponent<Image>();
        bg.sprite = CircleSprite();
        bg.color = ChipFace;
        bg.raycastTarget = true;
        bg.preserveAspect = true;

        var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        iconGo.transform.SetParent(gearBtn.transform, false);
        Stretch(iconGo.GetComponent<RectTransform>(), 3.5f, 3.5f, 3.5f, 3.5f);
        var icon = iconGo.GetComponent<Image>();
        icon.sprite = GearSprite();
        icon.color = AccentCyan;
        icon.raycastTarget = false;
        icon.preserveAspect = true;

        var btn = gearBtn.GetComponent<Button>();
        btn.targetGraphic = bg;
        btn.transition = Selectable.Transition.ColorTint;
        var cols = btn.colors;
        cols.normalColor = ChipFace;
        cols.highlightedColor = new Color(0.18f, 0.24f, 0.32f, 1f);
        cols.pressedColor = new Color(0.10f, 0.14f, 0.20f, 1f);
        cols.selectedColor = ChipFace;
        cols.fadeDuration = 0.08f;
        btn.colors = cols;
        btn.onClick.AddListener(() =>
        {
            if (InGameKeyBindPopupUi.IsOpen)
                return;
            UiButtonClickSfx.PlayClick();
            StopGearPulse(keepVisible: true);
            InGameKeyBindPopupUi.Show();
        });
        gearBtn.SetActive(false);
    }

    void ApplyTitleGearInset(bool gearOn)
    {
        if (dockTitleLabel == null)
            return;
        Stretch(dockTitleLabel.rectTransform, 10f, 0f, gearOn ? 30f : 8f, 0f);
    }

    void ShowSettingsGearInternal()
    {
        Transform header = dockTitleLabel != null ? dockTitleLabel.transform.parent : null;
        if (header == null && dockGroup != null)
            header = dockGroup.transform;
        if (header == null)
            return;
        if (gearBtn == null)
            EnsureGearButton(header);
        if (gearBtn == null)
            return;
        gearBtn.SetActive(true);
        gearBtn.transform.SetAsLastSibling();
        ApplyTitleGearInset(true);
        if (gearCg != null)
            gearCg.alpha = 1f;
        if (gearRt != null)
            gearRt.localScale = Vector3.one;
        PlayGearPulse();
    }

    void HideSettingsGear()
    {
        StopGearPulse(keepVisible: false);
        if (gearBtn != null)
            gearBtn.SetActive(false);
        ApplyTitleGearInset(false);
    }

    void PlayGearPulse()
    {
        StopGearPulse(keepVisible: true);
        if (gearRt == null || gearCg == null)
            return;
        Sequence seq = DOTween.Sequence().SetUpdate(true).SetId("Level2KeysGearPulse");
        seq.Append(gearCg.DOFade(1f, 0.38f).SetEase(Ease.InOutSine));
        seq.Join(gearRt.DOScale(1.12f, 0.38f).SetEase(Ease.InOutSine));
        seq.Append(gearCg.DOFade(0.45f, 0.38f).SetEase(Ease.InOutSine));
        seq.Join(gearRt.DOScale(1f, 0.38f).SetEase(Ease.InOutSine));
        seq.Append(gearCg.DOFade(1f, 0.38f).SetEase(Ease.InOutSine));
        seq.Join(gearRt.DOScale(1.10f, 0.38f).SetEase(Ease.InOutSine));
        seq.Append(gearCg.DOFade(1f, 0.32f).SetEase(Ease.OutSine));
        seq.Join(gearRt.DOScale(1f, 0.32f).SetEase(Ease.OutSine));
    }

    void StopGearPulse(bool keepVisible)
    {
        DOTween.Kill("Level2KeysGearPulse");
        if (gearRt != null)
            DOTween.Kill(gearRt);
        if (gearCg != null)
            DOTween.Kill(gearCg);
        if (gearRt != null)
            gearRt.localScale = Vector3.one;
        if (gearCg != null)
            gearCg.alpha = keepVisible ? 1f : 0f;
    }

    static Sprite s_gearSprite;
    static Sprite s_circleSprite;

    static Sprite CircleSprite()
    {
        if (s_circleSprite != null)
            return s_circleSprite;
        const int s = 64;
        var tex = new Texture2D(s, s, TextureFormat.ARGB32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        float cx = (s - 1) * 0.5f;
        float radius = s * 0.5f - 0.6f;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cx) * (y - cx));
                float a = Mathf.Clamp01(radius - d + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        s_circleSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        s_circleSprite.name = "KeyDockCircle";
        return s_circleSprite;
    }

    static Sprite GearSprite()
    {
        if (s_gearSprite != null)
            return s_gearSprite;
        const int s = 128;
        var tex = new Texture2D(s, s, TextureFormat.ARGB32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        float cx = (s - 1) * 0.5f;
        const int teeth = 8;
        float hole = 16f;
        float inner = 28f;
        float rim = 42f;
        float toothLen = 14f;
        float toothHalf = 0.18f;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float dx = x - cx;
                float dy = y - cx;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx);
                float local = Mathf.Abs(Mathf.Repeat(ang / (Mathf.PI * 2f / teeth) + 0.5f, 1f) - 0.5f);
                bool inTooth = local < toothHalf && r <= rim + toothLen && r >= rim - 1.5f;
                bool inRim = r <= rim && r >= inner;
                bool inHub = r <= inner && r >= hole;
                float a = (inTooth || inRim || inHub) ? 1f : 0f;
                if (a > 0f)
                {
                    float edge = inTooth
                        ? Mathf.Min(rim + toothLen - r, r - (rim - 1.5f), (toothHalf - local) * 80f)
                        : (inRim ? Mathf.Min(rim - r, r - inner) : Mathf.Min(inner - r, r - hole));
                    a = Mathf.Clamp01(edge + 0.6f);
                }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        s_gearSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 128f);
        s_gearSprite.name = "KeyDockGear";
        return s_gearSprite;
    }

    static Text MakeText(Transform parent, string name, int size, Color color, FontStyle style, TextAnchor align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        var label = go.GetComponent<Text>();
        label.font = LocalizationManager.GetCurrentOsFont(size);
        label.fontSize = size;
        label.fontStyle = style;
        label.alignment = align;
        label.color = color;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.supportRichText = false;
        return label;
    }

    static void Stretch(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    static Sprite WhiteSprite()
    {
        if (whiteSprite != null)
            return whiteSprite;
        whiteSprite = Sprite.Create(
            Texture2D.whiteTexture,
            new Rect(0f, 0f, 1f, 1f),
            new Vector2(0.5f, 0.5f),
            100f);
        return whiteSprite;
    }
}
