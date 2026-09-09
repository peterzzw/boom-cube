// SPDX-License-Identifier: MIT
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 游戏内按键面板只可查看：信息图标、去掉改键说明、透明蒙层挡住改键点击。
/// </summary>
public static class SettingKeyViewOnly
{
    public static bool Enabled { get; private set; } = true;
    const string OverlayName = "KeyViewOnlyOverlay";
    static Sprite infoSprite;

    public static void Apply(PanelMove move)
    {
        Enabled = true;
        if (move == null)
            return;

        HideRebindHints(move);
        HideResetButton(move);
        SwapToInfoIcon(move.button1);
        SwapToInfoIcon(move.button2);
        RestoreIconScale(move);
        ShrinkButton2Image(move.button2);
        AddOverlay(move);
        DisableRebindClicks(move);
    }

    public static void RefreshIcons(PanelMove move)
    {
        if (move == null)
            return;
        SwapToInfoIcon(move.button1);
        SwapToInfoIcon(move.button2);
        RestoreIconScale(move);
        ShrinkButton2Image(move.button2);
    }

    public static void ApplyFromUiManager()
    {
        if (UIManager.Instance == null)
            return;
        PanelMove move = UIManager.Instance.settingPanel != null
            ? UIManager.Instance.settingPanel.GetComponent<PanelMove>()
            : null;
        if (move == null && UIManager.Instance.settingPanel != null)
            move = UIManager.Instance.settingPanel.GetComponentInChildren<PanelMove>(true);
        Apply(move);
    }

    static void HideRebindHints(PanelMove move)
    {
        Transform root = move.panel != null ? move.panel : move.transform;
        LocalizedText[] texts = root.GetComponentsInChildren<LocalizedText>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] == null)
                continue;
            if (texts[i].localizationKey != "Info_KeyBinding")
                continue;
            texts[i].gameObject.SetActive(false);
        }

        LocalizedButtonText[] buttons = root.GetComponentsInChildren<LocalizedButtonText>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null)
                continue;
            if (buttons[i].localizationKey != "Info_KeyBinding")
                continue;
            buttons[i].gameObject.SetActive(false);
        }
    }

    static void HideResetButton(PanelMove move)
    {
        Transform root = move.panel != null ? move.panel : move.transform;
        Button[] buttons = root.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button btn = buttons[i];
            if (btn == null)
                continue;
            if (move.button1 != null && btn.gameObject == move.button1)
                continue;
            if (move.button2 != null && btn.gameObject == move.button2)
                continue;
            if (IsResetButton(btn))
                btn.gameObject.SetActive(false);
        }
    }

    static bool IsResetButton(Button btn)
    {
        int n = btn.onClick.GetPersistentEventCount();
        for (int i = 0; i < n; i++)
        {
            string method = btn.onClick.GetPersistentMethodName(i);
            if (method == "clearCahce" || method == "AddScore")
                return true;
        }

        string name = btn.gameObject.name ?? "";
        if (name.IndexOf("reset", System.StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("cache", System.StringComparison.OrdinalIgnoreCase) >= 0
            || name.Contains("重置"))
            return true;

        LocalizedText loc = btn.GetComponentInChildren<LocalizedText>(true);
        if (loc != null && !string.IsNullOrEmpty(loc.localizationKey)
            && loc.localizationKey.IndexOf("Reset", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return true;

        TMP_Text tmp = btn.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null && !string.IsNullOrEmpty(tmp.text)
            && (tmp.text.Contains("重置") || tmp.text.IndexOf("Reset", System.StringComparison.OrdinalIgnoreCase) >= 0))
            return true;

        Text uiText = btn.GetComponentInChildren<Text>(true);
        if (uiText != null && !string.IsNullOrEmpty(uiText.text)
            && (uiText.text.Contains("重置") || uiText.text.IndexOf("Reset", System.StringComparison.OrdinalIgnoreCase) >= 0))
            return true;

        return false;
    }

    static void SwapToInfoIcon(GameObject button)
    {
        if (button == null)
            return;
        Sprite info = InfoSprite();
        if (info == null)
            return;

        Image[] images = button.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            Image img = images[i];
            if (img == null || IsBuiltinUiSprite(img.sprite))
                continue;
            if (img.gameObject.name == "SettingsGearExpandHintBubble")
                continue;
            img.sprite = info;
            img.color = Color.white;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.rectTransform.localScale = Vector3.one;
        }
    }

    static bool IsBuiltinUiSprite(Sprite sprite)
    {
        if (sprite == null)
            return true;
        string n = sprite.name;
        return n == "UISprite" || n == "Background" || n == "UIMask" || n == "Knob" || n == "InputFieldBackground";
    }

    static void RestoreIconScale(PanelMove move)
    {
        if (move == null)
            return;
        if (move.button1 != null)
        {
            move.button1.transform.localScale = Vector3.one;
            RectTransform rt = move.button1.GetComponent<RectTransform>();
            if (rt != null)
                rt.sizeDelta = new Vector2(50f, 50f);
        }
        if (move.button2 != null)
            move.button2.transform.localScale = Vector3.one;
    }

    /// <summary>只缩小 settingPanel 里第二个 Button 上的图（原 50 改为 25）。</summary>
    static void ShrinkButton2Image(GameObject button)
    {
        if (button == null)
            return;
        RectTransform rt = button.GetComponent<RectTransform>();
        if (rt != null)
            rt.sizeDelta = new Vector2(25f, 25f);

        Transform child = button.transform.Find("Image");
        if (child != null)
        {
            RectTransform childRt = child.GetComponent<RectTransform>();
            if (childRt != null)
                childRt.sizeDelta = new Vector2(25f, 25f);
        }
    }

    static void AddOverlay(PanelMove move)
    {
        RectTransform panel = move.panel;
        if (panel == null)
            return;

        Transform existing = panel.Find(OverlayName);
        GameObject go;
        if (existing != null)
        {
            go = existing.gameObject;
        }
        else
        {
            go = new GameObject(OverlayName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(panel, false);
        }

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetAsLastSibling();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;

        Image image = go.GetComponent<Image>();
        image.sprite = WhiteSprite();
        image.color = new Color(0f, 0f, 0f, 0.02f);
        image.raycastTarget = true;

        Transform gearHolder = null;
        if (move.button1 != null)
            gearHolder = move.button1.transform.parent;
        else if (move.button2 != null)
            gearHolder = move.button2.transform.parent;
        if (gearHolder != null && gearHolder.parent == panel)
            gearHolder.SetAsLastSibling();
    }

    static void DisableRebindClicks(PanelMove move)
    {
        Transform root = move.panel != null ? move.panel : move.transform;
        KeyBindButton[] binds = root.GetComponentsInChildren<KeyBindButton>(true);
        for (int i = 0; i < binds.Length; i++)
        {
            if (binds[i] == null)
                continue;
            Button btn = binds[i].GetComponent<Button>();
            if (btn != null)
                btn.interactable = false;
        }

        TextBlinkTMP[] blinks = root.GetComponentsInChildren<TextBlinkTMP>(true);
        for (int i = 0; i < blinks.Length; i++)
        {
            if (blinks[i] == null)
                continue;
            blinks[i].CancelRebindWait();
            Button btn = blinks[i].GetComponent<Button>();
            if (btn != null)
                btn.interactable = false;
        }
    }

    static Sprite InfoSprite()
    {
        if (infoSprite != null)
            return infoSprite;

#if UNITY_EDITOR
        infoSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/img/info.png");
        if (infoSprite != null)
            return infoSprite;
#endif

        Sprite[] loaded = Resources.FindObjectsOfTypeAll<Sprite>();
        for (int i = 0; i < loaded.Length; i++)
        {
            if (loaded[i] != null && loaded[i].name == "info")
            {
                infoSprite = loaded[i];
                return infoSprite;
            }
        }

        string disk = Path.Combine(Application.dataPath, "img/info.png");
        if (File.Exists(disk))
        {
            try
            {
                byte[] bytes = File.ReadAllBytes(disk);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (tex.LoadImage(bytes))
                {
                    PunchBlackToClear(tex);
                    infoSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                    return infoSprite;
                }
            }
            catch
            {
            }
        }

        infoSprite = MakeInfoIcon(64);
        return infoSprite;
    }

    static void PunchBlackToClear(Texture2D tex)
    {
        Color32[] px = tex.GetPixels32();
        for (int i = 0; i < px.Length; i++)
        {
            if (px[i].r < 28 && px[i].g < 28 && px[i].b < 28)
                px[i].a = 0;
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
    }

    static Sprite MakeInfoIcon(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float cx = (size - 1) * 0.5f;
        float cy = cx;
        float r = size * 0.42f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - cx;
                float dy = y - cy;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = 0f;
                float ring = Mathf.Abs(d - r);
                if (ring < 2.4f)
                    a = Mathf.Max(a, 1f - ring / 2.4f);
                if (Mathf.Abs(dx) < 2.2f && dy > -r * 0.38f && dy < r * 0.22f)
                    a = 1f;
                float dDot = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy + r * 0.42f));
                if (dDot < 2.6f)
                    a = 1f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite whiteSprite;
    static Sprite WhiteSprite()
    {
        if (whiteSprite != null)
            return whiteSprite;
        whiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 100f);
        return whiteSprite;
    }
}
