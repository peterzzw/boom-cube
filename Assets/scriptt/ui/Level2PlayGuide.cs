// SPDX-License-Identifier: MIT
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 第二关开局：WASD、拖视角、右键换形、左键落下，再各消一次横线与纵线，然后进入第三关。
/// </summary>
public class Level2PlayGuide : MonoBehaviour
{
    enum Step
    {
        Move,
        Look,
        Shape,
        Drop,
        Row,
        Col,
        Next
    }

    static readonly string[] MoveActions =
    {
        "moveforward",
        "moveleft",
        "movebackward",
        "moveright"
    };

    static readonly Color CardFill = new Color(0.045f, 0.06f, 0.10f, 0.94f);
    static readonly Color CardBorder = new Color(0.55f, 0.91f, 1f, 0.92f);
    static readonly Color ChipIdle = new Color(0.11f, 0.15f, 0.20f, 1f);
    static readonly Color ChipDone = new Color(0.06f, 0.74f, 0.88f, 1f);
    static readonly Color TextMain = new Color(0.96f, 0.98f, 1f, 1f);
    static readonly Color TextSub = new Color(0.70f, 0.90f, 0.98f, 0.92f);

    static Level2PlayGuide instance;
    static Sprite roundSprite;

    Step step;
    bool[] moveDone;
    bool holdingPiece;
    bool lookTracking;
    bool dropDragged;
    Vector2 lookOrigin;
    float advanceAt;
    RectTransform panelRt;
    Text body;
    Text sub;
    Image[] chips;
    Text[] chipLabels;
    GameObject nextButton;

    public static bool AllowsShape => instance != null && instance.holdingPiece && instance.step == Step.Shape;
    public static bool AllowsHardDrop => instance != null && instance.holdingPiece
        && (instance.step == Step.Drop || instance.step == Step.Row || instance.step == Step.Col);
    public static bool LocksPiece => instance != null && instance.holdingPiece
        && (instance.step == Step.Row || instance.step == Step.Col);

    public static void Begin()
    {
        if (instance == null)
        {
            var go = new GameObject(nameof(Level2PlayGuide));
            DontDestroyOnLoad(go);
            instance = go.AddComponent<Level2PlayGuide>();
        }
        instance.StartGuide();
    }

    public static void Hide()
    {
        if (instance == null)
            return;
        instance.Finish(releasePiece: true);
    }

    void StartGuide()
    {
        holdingPiece = true;
        step = Step.Move;
        moveDone = new bool[MoveActions.Length];
        lookTracking = false;
        advanceAt = 0f;
        BuildUi();
        Refresh();
    }

    void Update()
    {
        if (!holdingPiece)
            return;
        if (PadInput.ConsumeChanged())
            Refresh();
        if (advanceAt > 0f)
        {
            if (Time.unscaledTime >= advanceAt)
                Advance();
            return;
        }

        if (step == Step.Next)
        {
            if (PressedEnter())
                GoLevel3();
            return;
        }

        if (step == Step.Move)
        {
            bool all = true;
            for (int i = 0; i < MoveActions.Length; i++)
            {
                if (moveDone[i])
                    continue;
                if (Input.GetKeyDown(GameUtils.GetKeyForAction(MoveActions[i]))
                    || PadInput.MoveDown(MoveActions[i]))
                {
                    moveDone[i] = true;
                    Refresh();
                }
                if (!moveDone[i])
                    all = false;
            }
            if (all)
                advanceAt = Time.unscaledTime + 0.35f;
            return;
        }

        if (step == Step.Look)
        {
            bool down = Mouse.current != null
                ? Mouse.current.leftButton.wasPressedThisFrame
                : Input.GetMouseButtonDown(0);
            bool held = Mouse.current != null
                ? Mouse.current.leftButton.isPressed
                : Input.GetMouseButton(0);
            Vector2 pos = Mouse.current != null
                ? Mouse.current.position.ReadValue()
                : (Vector2)Input.mousePosition;
            if (down)
            {
                bool onUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                lookTracking = !onUi;
                lookOrigin = pos;
            }
            if (lookTracking && held && (pos - lookOrigin).sqrMagnitude >= 24f * 24f)
                Advance();
            if (PadInput.LookActive)
                Advance();
            return;
        }

        if (step == Step.Shape)
        {
            bool click = Mouse.current != null
                ? Mouse.current.rightButton.wasPressedThisFrame
                : Input.GetMouseButtonDown(1);
            if ((click || PadInput.ShapePressed)
                && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject() || PadInput.ShapePressed))
                advanceAt = Time.unscaledTime + 0.05f;
        }
    }

    void LateUpdate()
    {
        if (!LocksPiece || StatusContant.GAMESTATUS != 1)
            return;
        PlayerController pc = PlayerController.Instance;
        if (pc == null || pc.clones == null)
            return;
        for (int i = 0; i < pc.clones.Count; i++)
        {
            GameObject cube = pc.clones[i];
            if (cube == null)
                continue;
            Vector3 p = cube.transform.position;
            if (p.x == 0f && p.z == 0f)
                continue;
            p.x = 0f;
            p.z = 0f;
            cube.transform.position = p;
        }
    }

    void Advance()
    {
        advanceAt = 0f;
        if (step == Step.Move)
            step = Step.Look;
        else if (step == Step.Look)
            step = Step.Shape;
        else if (step == Step.Shape)
        {
            step = Step.Drop;
            PlayerController pc = PlayerController.Instance;
            if (pc != null)
                pc.InterceptBoomChainFinish = OnChainFinished;
        }
        else
            return;
        Refresh();
    }

    bool OnChainFinished()
    {
        if (!holdingPiece)
            return false;
        if (step == Step.Drop)
        {
            SetupLine(horizontal: true);
            return true;
        }
        if (step == Step.Row)
        {
            SetupLine(horizontal: false);
            return true;
        }
        if (step == Step.Col)
        {
            ShowNext();
            return true;
        }
        return false;
    }

    void SetupLine(bool horizontal)
    {
        PlayerController pc = PlayerController.Instance;
        if (pc == null)
            return;
        pc.ClearTutorialBlocksOnly();
        GoldLaneRound.Clear();
        HouseSupplyPad.Clear();
        GoldRecycleFace.Clear();
        int min = Level8PushWall.PlatformMin;
        int max = Level8PushWall.PlatformMax;
        for (int i = min; i <= max; i++)
        {
            if (i == 0)
                continue;
            Vector3 cell = horizontal ? new Vector3(i, 0f, 0f) : new Vector3(0f, 0f, i);
            pc.PlaceSettledBlock(cell, BlockColorType.Green);
        }
        pc.BeginSingleGuideCube(new Vector3(0f, 8f, 0f));
        step = horizontal ? Step.Row : Step.Col;
        Refresh();
    }

    void ShowNext()
    {
        PlayerController pc = PlayerController.Instance;
        if (pc != null)
        {
            pc.InterceptBoomChainFinish = null;
            pc.ClearTutorialBlocksOnly();
            pc.clearTutorialPauseAutoFall = true;
        }
        step = Step.Next;
        Refresh();
        UiButtonClickSfx.PlayPopupAppear();
    }

    static bool PressedEnter()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            return true;
        if (PadInput.ConfirmPressed)
            return true;
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
    }

    void GoLevel3()
    {
        if (!holdingPiece)
            return;
        UiButtonClickSfx.PlayClick();
        Finish(releasePiece: true);
        HtmlStyleLevelSelect.LockLevelStart(ChapterUtil.TeachFlatLevelId);
        if (UIManager.Instance != null)
            UIManager.Instance.ShowOnly("ready");
        StatusContant.levelIndex = ChapterUtil.TeachFlatLevelId;
        BeginLevelLoad();
    }

    static void BeginLevelLoad()
    {
        NodeController nc = Object.FindObjectOfType<NodeController>(true);
        if (nc != null)
        {
            nc.loadingGame();
            return;
        }
        NodeController2 nc2 = Object.FindObjectOfType<NodeController2>(true);
        if (nc2 != null)
        {
            nc2.loadingGame();
            return;
        }
        foreach (NodeController c in Resources.FindObjectsOfTypeAll<NodeController>())
        {
            if (c != null && c.gameObject.scene.IsValid())
            {
                c.loadingGame();
                return;
            }
        }
        foreach (NodeController2 c in Resources.FindObjectsOfTypeAll<NodeController2>())
        {
            if (c != null && c.gameObject.scene.IsValid())
            {
                c.loadingGame();
                return;
            }
        }

        LevelConfig config = LevelConfigLoader.Instance != null
            ? LevelConfigLoader.Instance.GetLevel(StatusContant.levelIndex)
            : null;
        if (config != null)
        {
            StatusContant.levelConfig = config;
            if (config.difficultyObject != null
                && config.difficultyObject.paramsData != null
                && config.difficultyObject.paramsData.colorTypes != null)
                StatusContant.colorTypes = GameUtils.ConvertTypes(config.difficultyObject.paramsData.colorTypes);
        }
        Score2Manager.Instance?.resetScore();
        FakeLoadingBarManager.Instance?.StartLoading();
    }

    void Finish(bool releasePiece)
    {
        holdingPiece = false;
        PlayerController pc = PlayerController.Instance;
        if (pc != null)
        {
            if (pc.InterceptBoomChainFinish == OnChainFinished)
                pc.InterceptBoomChainFinish = null;
            if (releasePiece)
                pc.clearTutorialPauseAutoFall = false;
        }
        if (body != null)
            Destroy(body.canvas.rootCanvas.gameObject);
        body = null;
        sub = null;
        panelRt = null;
        chips = null;
        chipLabels = null;
        nextButton = null;
    }

    void Refresh()
    {
        if (body == null || panelRt == null)
            return;
        bool next = step == Step.Next;
        panelRt.gameObject.SetActive(!next);
        if (nextButton != null)
            nextButton.SetActive(next);
        if (next)
            return;

        bool upper = step == Step.Row || step == Step.Col;
        bool showKeys = step == Step.Move;
        if (upper)
        {
            panelRt.anchorMin = panelRt.anchorMax = new Vector2(0.5f, 0.72f);
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.anchoredPosition = Vector2.zero;
            panelRt.sizeDelta = new Vector2(520f, 118f);
        }
        else
        {
            panelRt.anchorMin = panelRt.anchorMax = new Vector2(0.5f, 0f);
            panelRt.pivot = new Vector2(0.5f, 0f);
            panelRt.anchoredPosition = new Vector2(0f, 48f);
            panelRt.sizeDelta = showKeys ? new Vector2(620f, 158f) : new Vector2(560f, 84f);
        }

        string key;
        string fallback;
        if (step == Step.Move)
        {
            key = PadInput.Connected ? "Level2_PlayGuide_Move_Pad" : "Level2_PlayGuide_Move";
            fallback = PadInput.Connected
                ? "推动左摇杆或十字键，每个方向一次。"
                : "用这四个键移动方块，每个方向按一次。";
        }
        else if (step == Step.Look)
        {
            key = PadInput.Connected ? "Level2_PlayGuide_Look_Pad" : "Level2_PlayGuide_Look";
            fallback = PadInput.Connected
                ? "推动右摇杆，转动视角。"
                : "按住鼠标左键拖动，转动视角。";
        }
        else if (step == Step.Shape)
        {
            key = PadInput.Connected ? "Level2_PlayGuide_Shape_Pad" : "Level2_PlayGuide_Shape";
            fallback = PadInput.Connected
                ? "按下 RB，切换方块形状。"
                : "单击鼠标右键，切换方块形状。";
        }
        else if (step == Step.Row)
        {
            key = PadInput.Connected ? "Level2_PlayGuide_Row_Pad" : "Level2_PlayGuide_Row";
            fallback = PadInput.Connected
                ? "横向凑满10个消除\n按下 A"
                : "横向凑满10个消除\n按下鼠标左键";
        }
        else if (step == Step.Col)
        {
            key = PadInput.Connected ? "Level2_PlayGuide_Col_Pad" : "Level2_PlayGuide_Col";
            fallback = PadInput.Connected
                ? "纵向凑满10个消除\n按下 A"
                : "纵向凑满10个消除\n按下鼠标左键";
        }
        else if (step == Step.Drop)
        {
            key = PadInput.Connected ? "Level2_PlayGuide_Drop_Pad" : "Level2_PlayGuide_Drop";
            fallback = PadInput.Connected
                ? "按下 A，方块带着拖尾落下。"
                : "单击鼠标左键，方块带着拖尾落下。";
        }
        else
        {
            key = null;
            fallback = "";
        }
        string text = LocalizationManager.GetText(key);
        if (string.IsNullOrEmpty(text) || text == key)
            text = fallback;
        string title = text;
        string detail = "";
        int split = text.IndexOf('\n');
        if (split >= 0)
        {
            title = text.Substring(0, split);
            detail = text.Substring(split + 1);
        }
        body.text = title;
        if (sub != null)
        {
            sub.text = detail;
            sub.gameObject.SetActive(detail.Length > 0);
        }
        PlaceCopy(showKeys, detail.Length > 0);
        for (int i = 0; i < chips.Length; i++)
        {
            chips[i].gameObject.SetActive(showKeys);
            if (!showKeys)
                continue;
            bool done = moveDone != null && i < moveDone.Length && moveDone[i];
            chips[i].color = done ? ChipDone : ChipIdle;
            if (chipLabels[i] != null)
            {
                chipLabels[i].color = done ? Color.white : TextSub;
                chipLabels[i].text = PadInput.Connected
                    ? PadInput.MoveGlyph(MoveActions[i])
                    : GameUtils.GetKeyDisplaySymbol(MoveActions[i]);
            }
        }
    }

    void PlaceCopy(bool showKeys, bool hasDetail)
    {
        if (showKeys)
        {
            body.rectTransform.anchorMin = new Vector2(0f, 1f);
            body.rectTransform.anchorMax = new Vector2(1f, 1f);
            body.rectTransform.pivot = new Vector2(0.5f, 1f);
            body.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            body.rectTransform.sizeDelta = new Vector2(-48f, 36f);
            return;
        }
        if (hasDetail)
        {
            body.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            body.rectTransform.anchorMax = Vector2.one;
            body.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            body.rectTransform.offsetMin = new Vector2(28f, 4f);
            body.rectTransform.offsetMax = new Vector2(-28f, -16f);
            if (sub != null)
            {
                sub.rectTransform.anchorMin = Vector2.zero;
                sub.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                sub.rectTransform.offsetMin = new Vector2(28f, 16f);
                sub.rectTransform.offsetMax = new Vector2(-28f, -2f);
            }
            return;
        }
        body.rectTransform.anchorMin = Vector2.zero;
        body.rectTransform.anchorMax = Vector2.one;
        body.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        body.rectTransform.offsetMin = new Vector2(28f, 10f);
        body.rectTransform.offsetMax = new Vector2(-28f, -10f);
    }

    void BuildUi()
    {
        if (body != null)
            Destroy(body.canvas.rootCanvas.gameObject);

        var root = new GameObject("Level2PlayGuide", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30070;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var panel = new GameObject("Panel", typeof(RectTransform));
        panel.transform.SetParent(root.transform, false);
        panelRt = panel.GetComponent<RectTransform>();

        var shadow = new GameObject("Shadow", typeof(RectTransform), typeof(Image));
        shadow.transform.SetParent(panel.transform, false);
        var shadowRt = shadow.GetComponent<RectTransform>();
        shadowRt.anchorMin = Vector2.zero;
        shadowRt.anchorMax = Vector2.one;
        shadowRt.offsetMin = new Vector2(0f, -8f);
        shadowRt.offsetMax = new Vector2(0f, -8f);
        Image shadowImage = shadow.GetComponent<Image>();
        shadowImage.sprite = RoundSprite();
        shadowImage.type = Image.Type.Sliced;
        shadowImage.color = new Color(0f, 0f, 0f, 0.45f);
        shadowImage.raycastTarget = false;

        var chrome = new GameObject("Chrome", typeof(RectTransform), typeof(Image));
        chrome.transform.SetParent(panel.transform, false);
        var chromeRt = chrome.GetComponent<RectTransform>();
        chromeRt.anchorMin = Vector2.zero;
        chromeRt.anchorMax = Vector2.one;
        chromeRt.offsetMin = Vector2.zero;
        chromeRt.offsetMax = Vector2.zero;
        Image panelImage = chrome.GetComponent<Image>();
        panelImage.sprite = RoundSprite();
        panelImage.type = Image.Type.Sliced;
        panelImage.color = CardBorder;
        panelImage.raycastTarget = false;

        var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(chrome.transform, false);
        var fillRt = fill.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = new Vector2(1.5f, 1.5f);
        fillRt.offsetMax = new Vector2(-1.5f, -1.5f);
        Image fillImage = fill.GetComponent<Image>();
        fillImage.sprite = RoundSprite();
        fillImage.type = Image.Type.Sliced;
        fillImage.color = CardFill;
        fillImage.raycastTarget = false;

        body = MakeText(chrome.transform, "Body", 26, FontStyle.Bold, TextMain);
        sub = MakeText(chrome.transform, "Sub", 18, FontStyle.Normal, TextSub);
        sub.gameObject.SetActive(false);

        var buttonGo = new GameObject("Next", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonGo.transform.SetParent(root.transform, false);
        buttonGo.GetComponent<Button>().onClick.AddListener(GoLevel3);
        var brt = buttonGo.GetComponent<RectTransform>();
        GuideContinueButtonStyle.ApplyChrome(brt, 240f, "Level2_PlayGuide_Next", "下一步");
        brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.72f);
        brt.pivot = new Vector2(0.5f, 0.5f);
        brt.anchoredPosition = Vector2.zero;
        nextButton = buttonGo;
        nextButton.SetActive(false);

        chips = new Image[MoveActions.Length];
        chipLabels = new Text[MoveActions.Length];
        const float chipW = 64f;
        const float gap = 14f;
        float total = MoveActions.Length * chipW + (MoveActions.Length - 1) * gap;
        float x0 = -total * 0.5f + chipW * 0.5f;
        for (int i = 0; i < MoveActions.Length; i++)
        {
            var chip = new GameObject("Key", typeof(RectTransform), typeof(Image));
            chip.transform.SetParent(chrome.transform, false);
            var crt = chip.GetComponent<RectTransform>();
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0f);
            crt.pivot = new Vector2(0.5f, 0f);
            crt.anchoredPosition = new Vector2(x0 + i * (chipW + gap), 18f);
            crt.sizeDelta = new Vector2(chipW, 44f);
            chips[i] = chip.GetComponent<Image>();
            chips[i].sprite = RoundSprite();
            chips[i].type = Image.Type.Sliced;
            chips[i].color = ChipIdle;
            chips[i].raycastTarget = false;
            chipLabels[i] = MakeText(chip.transform, "T", 22, FontStyle.Bold, TextSub);
            chipLabels[i].rectTransform.anchorMin = Vector2.zero;
            chipLabels[i].rectTransform.anchorMax = Vector2.one;
            chipLabels[i].rectTransform.offsetMin = Vector2.zero;
            chipLabels[i].rectTransform.offsetMax = Vector2.zero;
            chipLabels[i].text = GameUtils.GetKeyDisplaySymbol(MoveActions[i]);
        }
    }

    static Text MakeText(Transform parent, string name, int size, FontStyle style, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        Text text = go.GetComponent<Text>();
        text.font = LocalizationManager.GetCurrentOsFont(size);
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    static Sprite RoundSprite()
    {
        if (roundSprite != null)
            return roundSprite;
        const int size = 64;
        const int radius = 22;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[size * size];
        float r = radius;
        float max = size - 1f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = 0f;
                float dy = 0f;
                if (x < r && y < r)
                {
                    dx = r - x;
                    dy = r - y;
                }
                else if (x > max - r && y < r)
                {
                    dx = x - (max - r);
                    dy = r - y;
                }
                else if (x < r && y > max - r)
                {
                    dx = r - x;
                    dy = y - (max - r);
                }
                else if (x > max - r && y > max - r)
                {
                    dx = x - (max - r);
                    dy = y - (max - r);
                }
                byte a = 255;
                if (dx != 0f || dy != 0f)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    a = d <= r - 0.6f
                        ? (byte)255
                        : d >= r + 0.6f
                            ? (byte)0
                            : (byte)Mathf.Clamp(Mathf.RoundToInt((r + 0.6f - d) / 1.2f * 255f), 0, 255);
                }
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        roundSprite = Sprite.Create(
            tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        roundSprite.name = "Level2GuideRound";
        return roundSprite;
    }
}
