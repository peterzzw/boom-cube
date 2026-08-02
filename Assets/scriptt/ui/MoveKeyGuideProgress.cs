using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// GuideRoot 按键圆环练习：支持任意 action 列表，未按过的键闪烁。
/// </summary>
public class MoveKeyGuideProgress : MonoBehaviour
{
    static readonly string[] DefaultMoveActions =
    {
        "moveforward",
        "movebackward",
        "moveleft",
        "moveright"
    };

    const int DefaultRequiredPresses = 3;
    const float BlinkInterval = 0.45f;

    readonly Dictionary<string, int> pressCounts = new Dictionary<string, int>();
    readonly Dictionary<string, KeySlotUi> slots = new Dictionary<string, KeySlotUi>();

    static Sprite circleSprite;
    static TMP_FontAsset keySymbolFont;

    string[] guideActions = DefaultMoveActions;
    string rowContainerName = "GuideKeyRow";
    RectTransform rowRoot;
    Coroutine blinkCoroutine;
    int requiredPresses = DefaultRequiredPresses;
    bool isActive;
    bool isComplete;

    public bool IsComplete => isComplete;

    class KeySlotUi
    {
        public RectTransform root;
        public Image track;
        public Image fill;
        public TextMeshProUGUI keyLabel;
        public TextMeshProUGUI countText;
        public bool completed;
    }

    public void Begin(TextMeshProUGUI bodyTip, int pressesRequired = DefaultRequiredPresses)
    {
        Begin(bodyTip, DefaultMoveActions, pressesRequired, "MoveGuideKeyRow");
    }

    public void Begin(TextMeshProUGUI bodyTip, string[] actions, int pressesRequired, string rowName)
    {
        if (bodyTip == null || actions == null || actions.Length == 0)
            return;

        guideActions = actions;
        rowContainerName = string.IsNullOrEmpty(rowName) ? "GuideKeyRow" : rowName;
        requiredPresses = Mathf.Max(1, pressesRequired);
        isActive = true;
        isComplete = false;
        pressCounts.Clear();
        ClearUi();

        Transform parent = bodyTip.rectTransform.parent;
        CreateRow(parent, bodyTip);

        foreach (string action in guideActions)
            pressCounts[action] = 0;

        StopBlink();
        blinkCoroutine = StartCoroutine(BlinkUntouchedSlots());
    }

    public void End()
    {
        isActive = false;
        StopBlink();
        ClearUi();
    }

    public void Relayout(TextMeshProUGUI bodyTip)
    {
        if (bodyTip == null || rowRoot == null)
            return;

        LayoutRow(bodyTip.rectTransform, rowRoot, guideActions.Length);
    }

    void Update()
    {
        if (!isActive || isComplete)
            return;

        foreach (string action in guideActions)
        {
            if (Input.GetKeyDown(GameUtils.GetKeyForAction(action)))
            {
                if (!InputStatus.GetKey(action))
                    continue;
                RegisterPress(action);
            }
        }
    }

    void RegisterPress(string action)
    {
        if (!pressCounts.ContainsKey(action) || pressCounts[action] >= requiredPresses)
            return;

        pressCounts[action]++;
        UpdateSlot(action);

        if (pressCounts[action] == 1)
            RestoreSlotAlpha(action);

        if (pressCounts[action] >= requiredPresses)
            MarkSlotComplete(action);

        CheckAllComplete();
    }

    void CheckAllComplete()
    {
        foreach (string action in guideActions)
        {
            if (!pressCounts.TryGetValue(action, out int count) || count < requiredPresses)
                return;
        }

        isComplete = true;
        isActive = false;
    }

    void CreateRow(Transform parent, TextMeshProUGUI bodyTip)
    {
        Transform existing = parent.Find(rowContainerName);
        if (existing != null)
            Destroy(existing.gameObject);

        GameObject rowGo = new GameObject(rowContainerName, typeof(RectTransform));
        rowGo.transform.SetParent(parent, false);
        rowRoot = rowGo.GetComponent<RectTransform>();
        rowRoot.localScale = Vector3.one;
        LayoutRow(bodyTip.rectTransform, rowRoot, guideActions.Length);

        for (int i = 0; i < guideActions.Length; i++)
            CreateSlot(rowRoot, guideActions[i], i, guideActions.Length);
    }

    const float KeyRowBelowTipGap = 16f;

    static void LayoutRow(RectTransform bodyRt, RectTransform rowRt, int keyCount)
    {
        rowRt.sizeDelta = new Vector2(Mathf.Max(220f, keyCount * 96f), 96f);

        bool topAnchored = Mathf.Approximately(bodyRt.anchorMax.y, 1f)
            && Mathf.Approximately(bodyRt.anchorMin.y, 1f);
        if (topAnchored)
        {
            rowRt.anchorMin = rowRt.anchorMax = new Vector2(0.5f, 1f);
            rowRt.pivot = new Vector2(0.5f, 1f);
            rowRt.localScale = Vector3.one;
            float tipBottom = bodyRt.anchoredPosition.y - bodyRt.rect.height;
            rowRt.anchoredPosition = new Vector2(0f, tipBottom - KeyRowBelowTipGap);
            return;
        }

        rowRt.anchorMin = rowRt.anchorMax = new Vector2(0.5f, 0.5f);
        rowRt.pivot = new Vector2(0.5f, 0.5f);
        rowRt.localScale = Vector3.one;
        float bodyHalfHeight = Mathf.Max(bodyRt.rect.height, 40f) * 0.5f;
        rowRt.anchoredPosition = new Vector2(0f, bodyRt.anchoredPosition.y - bodyHalfHeight - 56f);
    }

    void CreateSlot(RectTransform row, string action, int index, int total)
    {
        float spacing = 96f;
        float startX = -(total - 1) * spacing * 0.5f;

        GameObject slotGo = new GameObject("GuideKeySlot_" + action, typeof(RectTransform));
        slotGo.transform.SetParent(row, false);

        RectTransform slotRt = slotGo.GetComponent<RectTransform>();
        slotRt.anchorMin = slotRt.anchorMax = new Vector2(0.5f, 0.5f);
        slotRt.pivot = new Vector2(0.5f, 0.5f);
        slotRt.sizeDelta = new Vector2(72f, 88f);
        slotRt.anchoredPosition = new Vector2(startX + index * spacing, 0f);

        GameObject ringGo = new GameObject("Ring", typeof(RectTransform));
        ringGo.transform.SetParent(slotRt, false);
        RectTransform ringRt = ringGo.GetComponent<RectTransform>();
        ringRt.anchorMin = ringRt.anchorMax = new Vector2(0.5f, 0.5f);
        ringRt.pivot = new Vector2(0.5f, 0.5f);
        ringRt.sizeDelta = new Vector2(56f, 56f);
        ringRt.anchoredPosition = new Vector2(0f, 8f);

        Image track = CreateCircleImage(ringRt, "Track", new Color(1f, 1f, 1f, 0.2f));
        track.raycastTarget = false;
        StretchFill(track.rectTransform);

        Image fill = CreateCircleImage(ringRt, "Fill", new Color(0.25f, 0.88f, 1f, 0.95f));
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Radial360;
        fill.fillOrigin = (int)Image.Origin360.Top;
        fill.fillClockwise = true;
        fill.fillAmount = 0f;
        fill.raycastTarget = false;
        StretchFill(fill.rectTransform);

        GameObject keyGo = new GameObject("Key", typeof(RectTransform));
        keyGo.transform.SetParent(ringRt, false);
        RectTransform keyRt = keyGo.GetComponent<RectTransform>();
        StretchFill(keyRt);

        TextMeshProUGUI keyLabel = keyGo.AddComponent<TextMeshProUGUI>();
        ApplyKeyLabelStyle(keyLabel);
        keyLabel.text = GetKeyDisplaySymbol(action);
        keyLabel.raycastTarget = false;

        GameObject countGo = new GameObject("Count", typeof(RectTransform));
        countGo.transform.SetParent(slotRt, false);
        RectTransform countRt = countGo.GetComponent<RectTransform>();
        countRt.anchorMin = countRt.anchorMax = new Vector2(0.5f, 0.5f);
        countRt.pivot = new Vector2(0.5f, 0.5f);
        countRt.sizeDelta = new Vector2(72f, 22f);
        countRt.anchoredPosition = new Vector2(0f, -34f);

        TextMeshProUGUI countText = countGo.AddComponent<TextMeshProUGUI>();
        ApplyCountTextStyle(countText);
        countText.text = "0/" + requiredPresses;
        countText.raycastTarget = false;

        slots[action] = new KeySlotUi
        {
            root = slotRt,
            track = track,
            fill = fill,
            keyLabel = keyLabel,
            countText = countText
        };
    }

    void StopBlink()
    {
        if (blinkCoroutine != null)
        {
            StopCoroutine(blinkCoroutine);
            blinkCoroutine = null;
        }

        foreach (KeySlotUi slot in slots.Values)
            RestoreSlotVisual(slot);
    }

    IEnumerator BlinkUntouchedSlots()
    {
        while (isActive && !isComplete)
        {
            ApplyUntouchedSlotAlpha(1f);
            yield return new WaitForSeconds(BlinkInterval);
            if (!isActive || isComplete)
                break;

            ApplyUntouchedSlotAlpha(0.14f);
            yield return new WaitForSeconds(BlinkInterval);
        }

        foreach (KeySlotUi slot in slots.Values)
            RestoreSlotVisual(slot);
    }

    void ApplyUntouchedSlotAlpha(float alpha)
    {
        foreach (string action in guideActions)
        {
            if (!pressCounts.TryGetValue(action, out int count) || count > 0)
                continue;
            if (!slots.TryGetValue(action, out KeySlotUi slot) || slot == null)
                continue;
            SetSlotVisualAlpha(slot, alpha);
        }
    }

    void RestoreSlotAlpha(string action)
    {
        if (!slots.TryGetValue(action, out KeySlotUi slot) || slot == null)
            return;
        RestoreSlotVisual(slot);
    }

    static void RestoreSlotVisual(KeySlotUi slot)
    {
        if (slot == null)
            return;

        if (slot.track != null)
        {
            Color c = slot.track.color;
            c.a = 0.2f;
            slot.track.color = c;
        }

        if (slot.fill != null)
        {
            Color c = slot.fill.color;
            c.a = 0.95f;
            slot.fill.color = c;
        }

        if (slot.keyLabel != null)
            slot.keyLabel.alpha = 1f;
        if (slot.countText != null)
            slot.countText.alpha = 0.85f;
    }

    static void SetSlotVisualAlpha(KeySlotUi slot, float alpha)
    {
        if (slot.track != null)
        {
            Color c = slot.track.color;
            c.a = 0.2f * alpha;
            slot.track.color = c;
        }

        if (slot.fill != null && !slot.completed)
        {
            Color c = slot.fill.color;
            c.a = 0.95f * alpha;
            slot.fill.color = c;
        }

        if (slot.keyLabel != null)
            slot.keyLabel.alpha = alpha;
        if (slot.countText != null)
            slot.countText.alpha = 0.85f * alpha;
    }

    static void ApplyKeyLabelStyle(TextMeshProUGUI label)
    {
        label.fontSize = 26f;
        label.color = Color.white;
        label.fontStyle = FontStyles.Bold | FontStyles.Italic;
        label.alignment = TextAlignmentOptions.Center;
        label.horizontalAlignment = HorizontalAlignmentOptions.Center;
        label.verticalAlignment = VerticalAlignmentOptions.Middle;
        label.enableWordWrapping = false;

        TMP_FontAsset font = GetKeySymbolFont();
        if (font != null)
        {
            label.font = font;
            label.fontSharedMaterial = font.material;
        }
    }

    static void ApplyCountTextStyle(TextMeshProUGUI target)
    {
        target.fontSize = 14f;
        target.color = new Color(1f, 1f, 1f, 0.85f);
        target.alignment = TextAlignmentOptions.Center;
        target.horizontalAlignment = HorizontalAlignmentOptions.Center;
        target.verticalAlignment = VerticalAlignmentOptions.Middle;
        target.enableWordWrapping = false;

        TMP_FontAsset font = GetKeySymbolFont();
        if (font != null)
        {
            target.font = font;
            target.fontSharedMaterial = font.material;
        }
    }

    static TMP_FontAsset GetKeySymbolFont()
    {
        if (keySymbolFont != null)
            return keySymbolFont;

        // 与引导一致：优先阿里巴巴普惠体
        keySymbolFont = Resources.Load<TMP_FontAsset>("Fonts/AlibabaPuHuiTi-3-55-Regular SDF");
        if (keySymbolFont == null)
        {
            TMP_FontAsset[] fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            foreach (TMP_FontAsset font in fonts)
            {
                if (font != null && font.name.Contains("AlibabaPuHuiTi"))
                {
                    keySymbolFont = font;
                    break;
                }
            }
        }

        if (keySymbolFont == null)
            keySymbolFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (keySymbolFont == null)
            keySymbolFont = TMP_Settings.defaultFontAsset;

        // ↓ 等方向符号：挂 LiberationSans fallback
        TMP_FontAsset symbolFallback = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (keySymbolFont != null && symbolFallback != null && symbolFallback != keySymbolFont)
        {
            if (keySymbolFont.fallbackFontAssetTable == null)
                keySymbolFont.fallbackFontAssetTable = new List<TMP_FontAsset>();
            if (!keySymbolFont.fallbackFontAssetTable.Contains(symbolFallback))
                keySymbolFont.fallbackFontAssetTable.Add(symbolFallback);
        }

        return keySymbolFont;
    }

    static string GetKeyDisplaySymbol(string action)
    {
        string savedKey = PlayerPrefs.GetString("KeyBind_" + action, "");
        if (!string.IsNullOrEmpty(savedKey))
            return savedKey;

        KeyCode defaultKey = KeyCode.None;
        switch (action)
        {
            case "moveleft": defaultKey = KeyCode.A; break;
            case "moveright": defaultKey = KeyCode.D; break;
            case "moveforward": defaultKey = KeyCode.W; break;
            case "movebackward": defaultKey = KeyCode.S; break;
            case "roteleft": defaultKey = KeyCode.LeftArrow; break;
            case "roteright": defaultKey = KeyCode.RightArrow; break;
            case "lookdown": defaultKey = KeyCode.E; break;
            case "lookup": defaultKey = KeyCode.Q; break;
        }

        return defaultKey != KeyCode.None
            ? TextBlinkTMP.ToSymbol(defaultKey)
            : action;
    }

    static Image CreateCircleImage(RectTransform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.sprite = GetCircleSprite();
        image.color = color;
        return image;
    }

    static void StretchFill(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static Sprite GetCircleSprite()
    {
        if (circleSprite != null)
            return circleSprite;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
        float radius = size * 0.5f - 1f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                float alpha = dist <= radius ? 1f : Mathf.Clamp01(radius + 1f - dist);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return circleSprite;
    }

    void UpdateSlot(string action)
    {
        if (!slots.TryGetValue(action, out KeySlotUi slot) || slot == null)
            return;

        int count = pressCounts[action];
        if (slot.fill != null)
            slot.fill.fillAmount = count / (float)requiredPresses;
        if (slot.countText != null)
            slot.countText.text = count + "/" + requiredPresses;
    }

    void MarkSlotComplete(string action)
    {
        if (!slots.TryGetValue(action, out KeySlotUi slot) || slot == null)
            return;

        slot.completed = true;
        if (slot.fill != null)
        {
            slot.fill.fillAmount = 1f;
            slot.fill.color = new Color(0.35f, 1f, 0.45f, 0.95f);
        }

        RestoreSlotVisual(slot);
    }

    void ClearUi()
    {
        StopBlink();

        foreach (KeySlotUi slot in slots.Values)
        {
            if (slot != null && slot.root != null)
                Destroy(slot.root.gameObject);
        }
        slots.Clear();

        if (rowRoot != null)
        {
            Destroy(rowRoot.gameObject);
            rowRoot = null;
        }
    }
}
