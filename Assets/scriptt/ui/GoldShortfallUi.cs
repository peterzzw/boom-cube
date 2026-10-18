// SPDX-License-Identifier: MIT
using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>
/// 买技能金币不够时的弹窗：生成兑换码、复制，并打开 Discord 频道。
/// </summary>
public class GoldShortfallUi : MonoBehaviour
{
    public const string DiscordChannelUrl = "https://discord.gg/HJrsv8feH";
    const int Sort = 32000;

    static GoldShortfallUi instance;

    GameObject root;
    InputField codeField;
    Text statusLabel;
    Button goBtn;
    Text goLabel;
    GameObject limitRoot;
    Text titleLabel;
    Text closeLabel;
    Text limitMessage;
    Text limitOkLabel;
    string statusKey = "Gold_ClaimHint";
    bool busy;
    bool issued;

    void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += ApplyTexts;
    }

    void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= ApplyTexts;
    }

    public static void Show()
    {
        Ensure().Open();
    }

    static GoldShortfallUi Ensure()
    {
        if (instance != null)
            return instance;
        var go = new GameObject("GoldShortfallUi");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GoldShortfallUi>();
        instance.Build();
        return instance;
    }

    void Open()
    {
        if (root != null)
            root.SetActive(true);
        if (limitRoot != null)
            limitRoot.SetActive(false);
        if (issued)
        {
            if (goBtn != null)
                goBtn.interactable = !busy;
            if (goLabel != null)
                goLabel.text = Loc("Gold_Claimed", "已领取");
            ApplyTexts();
            return;
        }
        busy = false;
        statusKey = "Gold_ClaimHint";
        if (goBtn != null)
            goBtn.interactable = true;
        if (goLabel != null)
            goLabel.text = Loc("Gold_GoClaim", "去领取");
        if (codeField != null)
        {
            codeField.text = "";
            codeField.interactable = false;
        }
        if (statusLabel != null)
            statusLabel.text = Loc("Gold_ClaimHint", "打开 Discord 频道，把兑换码粘贴发送即可领取 10000 金币。");
    }

    void Close()
    {
        if (root != null)
            root.SetActive(false);
    }

    void OnClose()
    {
        if (busy)
            return;
        if (issued)
        {
            StartSync();
            return;
        }
        Close();
    }

    void OnGo()
    {
        if (busy)
            return;
        string steamId = AnalyticsManager.CurrentSteamId();
        if (string.IsNullOrEmpty(steamId))
        {
            if (statusLabel != null)
                statusKey = "Gold_NoSteamId";
                statusLabel.text = Loc("Gold_NoSteamId", "未获取到游戏 ID");
            return;
        }
        if (issued)
        {
            StartSync();
            return;
        }
        busy = true;
        if (goBtn != null)
            goBtn.interactable = false;
        if (goLabel != null)
            goLabel.text = Loc("Gold_Generating", "生成中");
        if (statusLabel != null)
        {
            statusKey = "Gold_Issuing";
            statusLabel.text = Loc("Gold_Issuing", "正在生成兑换码…");
        }
        StartCoroutine(IssueRoutine(steamId));
    }

    IEnumerator IssueRoutine(string steamId)
    {
        bool aligned = false;
        var align = GoldSync.AlignToServer(v => aligned = v);
        while (align.MoveNext())
            yield return align.Current;
        if (!aligned)
        {
            busy = false;
            if (goBtn != null)
                goBtn.interactable = true;
            if (goLabel != null)
                goLabel.text = Loc("Gold_GoClaim", "去领取");
            if (statusLabel != null)
            {
                statusKey = "Gold_NetworkError";
                statusLabel.text = Loc(statusKey, FallbackFor(statusKey));
            }
            yield break;
        }

        string url = AnalyticsConfig.ApiOrigin + "/api/redeem/issue";
        string json = JsonUtility.ToJson(new IssueBody { steam_id = steamId });
        byte[] raw = Encoding.UTF8.GetBytes(json);
        var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
        req.uploadHandler = new UploadHandlerRaw(raw);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.timeout = 8;
        yield return req.SendWebRequest();
        string text = req.downloadHandler != null ? req.downloadHandler.text : "";
        req.Dispose();
        busy = false;
        if (goBtn != null)
            goBtn.interactable = true;

        IssueEnvelope env = null;
        try
        {
            if (!string.IsNullOrEmpty(text))
                env = JsonUtility.FromJson<IssueEnvelope>(text);
        }
        catch (Exception)
        {
            env = null;
        }

        if (env != null && env.success && env.data != null && !string.IsNullOrEmpty(env.data.code))
        {
            string code = env.data.code.Trim();
            if (codeField != null)
            {
                codeField.interactable = true;
                codeField.readOnly = true;
                codeField.text = code;
            }
            issued = true;
            if (goLabel != null)
                goLabel.text = Loc("Gold_Claimed", "已领取");
            GUIUtility.systemCopyBuffer = code;
            if (statusLabel != null)
            {
                statusKey = "Gold_CodeCopied";
                statusLabel.text = Loc("Gold_CodeCopied", "兑换码已复制，请粘贴发送到 Discord 频道。");
            }
            Application.OpenURL(DiscordChannelUrl);
            yield return null;
            if (codeField != null && codeField.text == code)
            {
                EventSystem.current.SetSelectedGameObject(codeField.gameObject);
                codeField.ActivateInputField();
                codeField.selectionAnchorPosition = 0;
                codeField.selectionFocusPosition = code.Length;
            }
            yield break;
        }

        if (goLabel != null)
            goLabel.text = Loc("Gold_GoClaim", "去领取");
        if (statusLabel != null)
        {
            statusKey = env != null && !string.IsNullOrEmpty(env.message)
                ? StatusKeyFor(env.message)
                : "Gold_NetworkError";
            statusLabel.text = Loc(statusKey, FallbackFor(statusKey));
        }
        if (env != null && !env.success && env.message == "每天最多领取五次")
            ShowDailyLimit();
    }

    void ShowDailyLimit()
    {
        if (limitRoot == null)
            BuildDailyLimit();
        limitRoot.SetActive(true);
        limitRoot.transform.SetAsLastSibling();
    }

    void BuildDailyLimit()
    {
        var dim = MakeImage(root.transform, "DailyLimit", new Color(0.02f, 0.04f, 0.07f, 0.55f));
        Stretch(dim.rectTransform);
        var card = MakeImage(dim.transform, "Card", new Color(0.07f, 0.09f, 0.13f, 0.98f));
        var cardRt = card.rectTransform;
        cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(520f, 220f);
        var msg = MakeText(card.transform, "Message", 28, FontStyle.Bold, new Color(1f, 0.92f, 0.55f, 1f));
        Place(msg.rectTransform, 0f, -36f, 460f, 80f);
        msg.alignment = TextAnchor.MiddleCenter;
        limitMessage = msg;
        msg.text = Loc("Gold_DailyLimit", "每天最多领取五次");
        var okBtn = MakeButton(card.transform, "Ok", new Color(1f, 0.902f, 0.29f, 1f), new Color(0.086f, 0.071f, 0f, 1f), Loc("Gold_GotIt", "知道了"), out limitOkLabel);
        Place(okBtn.GetComponent<RectTransform>(), 0f, -150f, 180f, 52f);
        okBtn.onClick.AddListener(() => dim.gameObject.SetActive(false));
        limitRoot = dim.gameObject;
    }

    void StartSync()
    {
        if (busy)
            return;
        string steamId = AnalyticsManager.CurrentSteamId();
        if (string.IsNullOrEmpty(steamId))
        {
            if (statusLabel != null)
                statusKey = "Gold_NoSteamId";
                statusLabel.text = Loc("Gold_NoSteamId", "未获取到游戏 ID");
            return;
        }
        busy = true;
        if (goBtn != null)
            goBtn.interactable = false;
        if (statusLabel != null)
            statusKey = "Gold_Syncing";
            statusLabel.text = Loc("Gold_Syncing", "正在同步金币…");
        StartCoroutine(SyncRoutine(steamId));
    }

    IEnumerator SyncRoutine(string steamId)
    {
        string url = AnalyticsConfig.ApiOrigin + "/api/gold/balance";
        string json = JsonUtility.ToJson(new IssueBody { steam_id = steamId });
        byte[] raw = Encoding.UTF8.GetBytes(json);
        var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
        req.uploadHandler = new UploadHandlerRaw(raw);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.timeout = 8;
        yield return req.SendWebRequest();
        string text = req.downloadHandler != null ? req.downloadHandler.text : "";
        req.Dispose();
        busy = false;
        if (goBtn != null)
            goBtn.interactable = true;
        if (goLabel != null)
            goLabel.text = Loc("Gold_Claimed", "已领取");

        BalanceEnvelope env = null;
        try
        {
            if (!string.IsNullOrEmpty(text))
                env = JsonUtility.FromJson<BalanceEnvelope>(text);
        }
        catch (Exception)
        {
            env = null;
        }

        if (env != null && env.success && env.data != null)
        {
            int gold = Mathf.Max(0, env.data.gold);
            GoldWallet.ApplyServerBalance(gold);
            issued = false;
            SkillPickPageUi.DismissPayDialog();
            Close();
            yield break;
        }

        if (statusLabel != null)
            statusKey = env != null && !string.IsNullOrEmpty(env.message)
                ? StatusKeyFor(env.message)
                : "Gold_NetworkError";
            statusLabel.text = Loc(statusKey, FallbackFor(statusKey));
    }

    void Build()
    {
        if (FindObjectOfType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            DontDestroyOnLoad(es);
        }

        var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = Sort;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        root = canvasGo;

        var dim = MakeImage(root.transform, "Dim", new Color(0.02f, 0.04f, 0.07f, 0.72f));
        Stretch(dim.rectTransform);

        var card = MakeImage(root.transform, "Card", new Color(0.07f, 0.09f, 0.13f, 0.96f));
        var cardRt = card.rectTransform;
        cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(640f, 420f);

        titleLabel = MakeText(card.transform, "Title", 32, FontStyle.Bold, new Color(1f, 0.92f, 0.55f, 1f));
        Place(titleLabel.rectTransform, 0f, -28f, 580f, 48f);
        titleLabel.text = Loc("Gold_ShortTitle", "金币不足");
        titleLabel.alignment = TextAnchor.MiddleCenter;

        statusLabel = MakeText(card.transform, "Status", 22, FontStyle.Normal, new Color(0.86f, 0.91f, 0.96f, 1f));
        Place(statusLabel.rectTransform, 0f, -96f, 560f, 88f);
        statusLabel.alignment = TextAnchor.MiddleCenter;
        statusLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
        statusLabel.verticalOverflow = VerticalWrapMode.Overflow;

        codeField = MakeCodeField(card.transform);
        Place(codeField.GetComponent<RectTransform>(), 0f, -186f, 420f, 72f);

        goBtn = MakeButton(card.transform, "Go", new Color(1f, 0.902f, 0.29f, 1f), new Color(0.086f, 0.071f, 0f, 1f), Loc("Gold_GoClaim", "去领取"), out goLabel);
        Place(goBtn.GetComponent<RectTransform>(), -110f, -300f, 200f, 56f);
        goBtn.onClick.AddListener(OnGo);

        var closeBtn = MakeButton(card.transform, "Close", new Color(0.16f, 0.2f, 0.26f, 1f), new Color(0.9f, 0.94f, 1f, 1f), Loc("Gold_Close", "关闭"), out closeLabel);
        Place(closeBtn.GetComponent<RectTransform>(), 110f, -300f, 200f, 56f);
        closeBtn.onClick.AddListener(OnClose);

        root.SetActive(false);
    }

    static InputField MakeCodeField(Transform parent)
    {
        var box = MakeImage(parent, "Code", new Color(0.12f, 0.15f, 0.2f, 1f));
        var text = MakeText(box.transform, "Text", 48, FontStyle.Bold, new Color(1f, 0.902f, 0.29f, 1f));
        Stretch(text.rectTransform);
        text.rectTransform.offsetMin = new Vector2(12f, 4f);
        text.rectTransform.offsetMax = new Vector2(-12f, -4f);
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = true;
        var field = box.gameObject.AddComponent<InputField>();
        field.targetGraphic = box;
        field.textComponent = text;
        field.lineType = InputField.LineType.SingleLine;
        field.contentType = InputField.ContentType.Standard;
        field.readOnly = true;
        field.interactable = false;
        field.customCaretColor = true;
        field.caretColor = new Color(1f, 0.902f, 0.29f, 1f);
        field.selectionColor = new Color(1f, 0.902f, 0.29f, 0.35f);
        return field;
    }

    static Image MakeImage(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.sprite = White();
        img.type = Image.Type.Simple;
        return img;
    }

    static Text MakeText(Transform parent, string name, int size, FontStyle style, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        var text = go.GetComponent<Text>();
        text.font = Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "Arial" },
            size);
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.raycastTarget = false;
        text.supportRichText = false;
        return text;
    }

    static Button MakeButton(Transform parent, string name, Color fill, Color ink, string caption, out Text label)
    {
        var img = MakeImage(parent, name, fill);
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        label = MakeText(img.transform, "Label", 22, FontStyle.Bold, ink);
        Stretch(label.rectTransform);
        label.alignment = TextAnchor.MiddleCenter;
        label.text = caption;
        return btn;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void Place(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }

    static Sprite white;

    static Sprite White()
    {
        if (white != null)
            return white;
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        white = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 100f);
        return white;
    }

    [Serializable]
    class IssueBody
    {
        public string steam_id;
    }

    [Serializable]
    class IssueData
    {
        public string code;
        public string steam_id;
        public int amount;
    }

    void ApplyTexts()
    {
        if (titleLabel != null)
            titleLabel.text = Loc("Gold_ShortTitle", "金币不足");
        if (closeLabel != null)
            closeLabel.text = Loc("Gold_Close", "关闭");
        if (limitMessage != null)
            limitMessage.text = Loc("Gold_DailyLimit", "每天最多领取五次");
        if (limitOkLabel != null)
            limitOkLabel.text = Loc("Gold_GotIt", "知道了");
        if (statusLabel != null && !string.IsNullOrEmpty(statusKey))
            statusLabel.text = Loc(statusKey, FallbackFor(statusKey));
        if (goLabel != null)
        {
            if (issued)
                goLabel.text = Loc("Gold_Claimed", "已领取");
            else if (busy)
                goLabel.text = Loc("Gold_Generating", "生成中");
            else
                goLabel.text = Loc("Gold_GoClaim", "去领取");
        }
    }

    static string StatusKeyFor(string message)
    {
        if (message == "每天最多领取五次")
            return "Gold_DailyLimit";
        if (message == "兑换码无效")
            return "Gold_CodeInvalid";
        if (message == "兑换码已使用")
            return "Gold_CodeUsed";
        if (message == "兑换码生成失败")
            return "Gold_CodeIssueFail";
        return "Gold_NetworkError";
    }

    static string FallbackFor(string key)
    {
        if (key == "Gold_DailyLimit") return "每天最多领取五次";
        if (key == "Gold_CodeInvalid") return "兑换码无效";
        if (key == "Gold_CodeUsed") return "兑换码已使用";
        if (key == "Gold_CodeIssueFail") return "兑换码生成失败";
        if (key == "Gold_Issuing") return "正在生成兑换码…";
        if (key == "Gold_CodeCopied") return "兑换码已复制，请粘贴发送到 Discord 频道。";
        if (key == "Gold_Syncing") return "正在同步金币…";
        if (key == "Gold_ClaimHint") return "打开 Discord 频道，把兑换码粘贴发送即可领取 10000 金币。";
        if (key == "Gold_NoSteamId") return "未获取到游戏 ID";
        return "网络异常，请稍后再试";
    }

    static string Loc(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        return string.IsNullOrEmpty(t) || t == key ? fallback : t;
    }

    [Serializable]
    class IssueEnvelope
    {
        public bool success;
        public string message;
        public IssueData data;
    }

    [Serializable]
    class BalanceData
    {
        public int gold;
    }

    [Serializable]
    class BalanceEnvelope
    {
        public bool success;
        public string message;
        public BalanceData data;
    }
}
