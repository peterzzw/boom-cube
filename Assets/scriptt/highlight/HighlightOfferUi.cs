// SPDX-License-Identifier: MIT
using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 关卡页上的一条高光：预览只静音播放已存的帧。点「生成」才合成视频。
/// </summary>
public class HighlightOfferUi : MonoBehaviour
{
    const int Sort = 14000;

    public static bool BlocksProgress
    {
        get { return HighlightRecorder.WillOffer; }
    }

    static HighlightOfferUi inst;

    GameObject root;
    Text title;
    Text sub;
    Text making;
    Text playLabel;
    Text genLabel;
    Text saveLabel;
    Text cancelLabel;
    Text barText;
    int subMode;
    int subScore;
    RawImage preview;
    Image barFill;
    GameObject barRoot;
    GameObject buttonRow;
    GameObject playGo;
    GameObject genGo;
    GameObject saveGo;
    GameObject cancelGo;
    bool generating;
    bool previewing;
    int previewIndex;
    float previewNext;
    Texture2D frameTex;
    Texture2D thumb;
    bool cardShown;
    bool waiting;

    public static void TryPresent()
    {
        if (!HighlightRecorder.WillOffer)
            return;
        Host().Present();
    }

    public static void NotifyReady()
    {
        if (inst == null || !inst.waiting)
            return;
        inst.Present();
    }

    public static void ForceClose()
    {
        if (inst != null)
            inst.Hide();
    }

    static HighlightOfferUi Host()
    {
        if (inst != null)
            return inst;
        var go = new GameObject(nameof(HighlightOfferUi));
        DontDestroyOnLoad(go);
        inst = go.AddComponent<HighlightOfferUi>();
        inst.Build();
        return inst;
    }

    void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += ApplyLanguage;
    }

    void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= ApplyLanguage;
    }

    void Present()
    {
        if (root.activeSelf && cardShown && HighlightRecorder.ClipReady)
            return;
        root.SetActive(true);
        Cursor.visible = true;
        waiting = true;
        title.text = Loc("Highlight_Title", "高光时刻");
        if (!HighlightRecorder.ClipReady || HighlightRecorder.Clip == null)
        {
            cardShown = false;
            subMode = 0;
            making.gameObject.SetActive(true);
            making.text = Loc("Highlight_Preparing", "正在整理画面");
            if (barRoot != null)
                barRoot.SetActive(false);
            preview.gameObject.SetActive(false);
            buttonRow.SetActive(true);
            if (playGo != null) playGo.SetActive(false);
            if (genGo != null) genGo.SetActive(false);
            if (saveGo != null) saveGo.SetActive(false);
            if (cancelGo != null)
                cancelGo.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
            sub.text = "";
            return;
        }
        ShowCard(HighlightRecorder.Clip);
    }

    void ShowCard(HighlightClip clip)
    {
        waiting = true;
        cardShown = true;
        making.gameObject.SetActive(false);
        preview.gameObject.SetActive(true);
        buttonRow.SetActive(true);
        if (playGo != null) playGo.SetActive(true);
        if (genGo != null) genGo.SetActive(true);
        if (playLabel != null)
            playLabel.text = Loc("Highlight_Preview", "预览");
        if (genLabel != null)
            genLabel.text = HighlightRecorder.HasVideo
                ? Loc("Highlight_Generated", "已生成")
                : Loc("Highlight_Generate", "生成");
        LayoutButtons(HighlightRecorder.HasVideo);
        if (barRoot != null)
            barRoot.SetActive(false);
        title.text = Loc("Highlight_Title", "高光时刻");
        SetScore(clip.roundScore);
        StopPreview();
        if (thumb != null)
            Destroy(thumb);
        thumb = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!string.IsNullOrEmpty(clip.thumbPath) && File.Exists(clip.thumbPath))
            thumb.LoadImage(File.ReadAllBytes(clip.thumbPath));
        preview.texture = thumb;
        FitPreview(clip.width, clip.height);
    }

    void Hide()
    {
        waiting = false;
        cardShown = false;
        generating = false;
        if (barRoot != null)
            barRoot.SetActive(false);
        StopPreview();
        if (root != null)
            root.SetActive(false);
    }

    void Update()
    {
        if (generating)
        {
            float p = HighlightRecorder.GenerateProgress;
            if (barFill != null)
                barFill.fillAmount = p;
            if (barText != null)
                barText.text = Loc("Highlight_GeneratingPct", "生成中 {0}%", Mathf.RoundToInt(p * 100f));
        }
        if (!previewing)
            return;
        if (Time.unscaledTime < previewNext)
            return;
        int count = HighlightRecorder.OfferFrameCount;
        if (count <= 0)
        {
            StopPreview();
            return;
        }
        previewIndex++;
        if (previewIndex >= count)
            previewIndex = 0;
        if (!ShowFrame(previewIndex))
        {
            StopPreview();
            return;
        }
        previewNext = Time.unscaledTime + FrameHold(previewIndex, count);
    }

    public static void NotifyGenerated()
    {
        if (inst == null)
            return;
        inst.generating = false;
        if (inst.barRoot != null)
            inst.barRoot.SetActive(false);
        if (inst.genLabel != null)
            inst.genLabel.text = Loc("Highlight_Generated", "已生成");
        inst.LayoutButtons(true);
        if (inst.sub != null && HighlightRecorder.Clip != null)
            inst.SetScore(HighlightRecorder.Clip.roundScore);
    }

    public static void NotifyGenerateFailed()
    {
        if (inst == null)
            return;
        inst.generating = false;
        if (inst.barRoot != null)
            inst.barRoot.SetActive(false);
        if (inst.genLabel != null)
            inst.genLabel.text = Loc("Highlight_Generate", "生成");
        if (inst.sub != null)
            inst.SetSub(2, "Highlight_GenerateFail", "生成失败");
    }

    void OnPreview()
    {
        if (HighlightRecorder.OfferFrameCount <= 0)
            return;
        if (previewing)
        {
            StopPreview();
            return;
        }
        previewing = true;
        previewIndex = 0;
        if (!ShowFrame(0))
        {
            StopPreview();
            return;
        }
        previewNext = Time.unscaledTime + FrameHold(0, HighlightRecorder.OfferFrameCount);
        if (playLabel != null)
            playLabel.text = Loc("Highlight_Stop", "停止");
    }

    bool ShowFrame(int index)
    {
        byte[] jpg;
        float time;
        if (!HighlightRecorder.TryOfferFrame(index, out jpg, out time) || preview == null)
            return false;
        if (frameTex == null)
            frameTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!frameTex.LoadImage(jpg))
            return false;
        preview.texture = frameTex;
        return true;
    }

    float FrameHold(int index, int count)
    {
        return HighlightRecorder.OfferFrameHold(index);
    }

    void OnGenerate()
    {
        if (generating || HighlightRecorder.HasVideo)
            return;
        if (!HighlightRecorder.StartGenerate())
            return;
        generating = true;
        if (genLabel != null)
            genLabel.text = Loc("Highlight_Generating", "生成中");
        if (barRoot != null)
            barRoot.SetActive(true);
        if (barFill != null)
            barFill.fillAmount = 0f;
        if (barText != null)
            barText.text = Loc("Highlight_GeneratingPct", "生成中 {0}%", 0);
    }

    void StopPreview()
    {
        previewing = false;
        previewIndex = 0;
        if (playLabel != null)
            playLabel.text = Loc("Highlight_Preview", "预览");
        if (preview != null && thumb != null)
            preview.texture = thumb;
    }

    void OnSave()
    {
        HighlightClip clip = HighlightRecorder.Clip;
        if (clip == null || string.IsNullOrEmpty(clip.videoPath) || !File.Exists(clip.videoPath))
            return;
        string suggested = "boom-highlight-" + clip.roundScore + ".mp4";
        string dest = WinSave.PickMp4(suggested);
        if (string.IsNullOrEmpty(dest))
            return;
        if (!dest.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase))
            dest += ".mp4";
        try
        {
            File.Copy(clip.videoPath, dest, true);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[Highlight] save " + ex.Message);
            if (sub != null)
                SetSub(3, "Highlight_SaveFail", "保存失败");
            return;
        }
        StopPreview();
        Hide();
        StartCoroutine(DiscardAfterRelease());
    }

    void OnCancel()
    {
        StopPreview();
        Hide();
        StartCoroutine(DiscardAfterRelease());
    }

    System.Collections.IEnumerator DiscardAfterRelease()
    {
        yield return null;
        HighlightRecorder.DiscardOffer();
    }

    void Build()
    {
        var canvasGo = new GameObject("HighlightCanvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);
        Stretch(canvasGo.GetComponent<RectTransform>());
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = Sort;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        root = canvasGo;

        var dim = Plate(root.transform, "Dim", new Color(0.02f, 0.03f, 0.05f, 0.72f));
        Stretch(dim.rectTransform);
        dim.raycastTarget = true;

        var card = Plate(root.transform, "Card", new Color(0.04f, 0.06f, 0.08f, 0.96f));
        Place(card.rectTransform, 0f, -120f, 760f, 760f);

        title = Label(card.transform, "Title", 36, FontStyle.Bold, new Color(1f, 0.92f, 0.55f, 1f));
        Place(title.rectTransform, 0f, -24f, 700f, 48f);
        title.alignment = TextAnchor.MiddleCenter;
        title.text = Loc("Highlight_Title", "高光时刻");

        sub = Label(card.transform, "Sub", 22, FontStyle.Normal, new Color(0.86f, 0.93f, 0.98f, 1f));
        Place(sub.rectTransform, 0f, -78f, 700f, 36f);
        sub.alignment = TextAnchor.MiddleCenter;

        var shot = new GameObject("Shot", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        shot.transform.SetParent(card.transform, false);
        preview = shot.GetComponent<RawImage>();
        preview.color = Color.white;
        preview.raycastTarget = true;
        Place(preview.rectTransform, 0f, -130f, 640f, 360f);
        var shotBtn = shot.AddComponent<Button>();
        shotBtn.targetGraphic = preview;
        shotBtn.onClick.AddListener(OnPreview);

        making = Label(card.transform, "Making", 28, FontStyle.Bold, new Color(0.86f, 0.93f, 0.98f, 1f));
        Place(making.rectTransform, 0f, -280f, 640f, 80f);
        making.alignment = TextAnchor.MiddleCenter;
        making.text = Loc("Highlight_Preparing", "正在整理画面");

        barRoot = new GameObject("Progress", typeof(RectTransform));
        barRoot.transform.SetParent(card.transform, false);
        Place(barRoot.GetComponent<RectTransform>(), 0f, -520f, 640f, 36f);
        var track = Plate(barRoot.transform, "Track", new Color(1f, 1f, 1f, 0.16f));
        Place(track.rectTransform, 0f, -20f, 640f, 10f);
        barFill = Plate(barRoot.transform, "Fill", new Color(1f, 0.9f, 0.29f, 1f));
        Place(barFill.rectTransform, 0f, -20f, 640f, 10f);
        barFill.type = Image.Type.Filled;
        barFill.fillMethod = Image.FillMethod.Horizontal;
        barFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        barFill.fillAmount = 0f;
        barText = Label(barRoot.transform, "Percent", 18, FontStyle.Bold, new Color(0.86f, 0.93f, 0.98f, 1f));
        Place(barText.rectTransform, 0f, 0f, 640f, 22f);
        barText.alignment = TextAnchor.MiddleCenter;
        barText.text = Loc("Highlight_GeneratingPct", "生成中 {0}%", 0);
        barRoot.SetActive(false);

        buttonRow = new GameObject("Buttons", typeof(RectTransform));
        buttonRow.transform.SetParent(card.transform, false);
        Place(buttonRow.GetComponent<RectTransform>(), 0f, -560f, 680f, 64f);

        var play = ButtonOf(buttonRow.transform, "Play", new Color(1f, 0.902f, 0.29f, 1f), new Color(0.09f, 0.07f, 0f, 1f), Loc("Highlight_Preview", "预览"), out playLabel);
        playGo = play.gameObject;
        playLabel = play.GetComponentInChildren<Text>();
        Place(play.GetComponent<RectTransform>(), -220f, 0f, 160f, 56f);
        play.onClick.AddListener(OnPreview);

        var gen = ButtonOf(buttonRow.transform, "Generate", new Color(1f, 0.55f, 0.2f, 1f), new Color(0.09f, 0.05f, 0f, 1f), Loc("Highlight_Generate", "生成"), out genLabel);
        genGo = gen.gameObject;
        genLabel = gen.GetComponentInChildren<Text>();
        Place(gen.GetComponent<RectTransform>(), 0f, 0f, 160f, 56f);
        gen.onClick.AddListener(OnGenerate);

        var save = ButtonOf(buttonRow.transform, "Save", new Color(0f, 0.75f, 0.82f, 1f), new Color(0.03f, 0.06f, 0.08f, 1f), Loc("Highlight_Save", "保存"), out saveLabel);
        saveGo = save.gameObject;
        Place(save.GetComponent<RectTransform>(), 0f, 0f, 180f, 56f);
        save.onClick.AddListener(OnSave);

        var cancel = ButtonOf(buttonRow.transform, "Cancel", new Color(0.16f, 0.2f, 0.26f, 1f), new Color(0.9f, 0.94f, 1f, 1f), Loc("Highlight_Cancel", "取消"), out cancelLabel);
        cancelGo = cancel.gameObject;
        Place(cancel.GetComponent<RectTransform>(), 220f, 0f, 180f, 56f);
        cancel.onClick.AddListener(OnCancel);

        root.SetActive(false);
    }

    static Image Plate(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<UnityEngine.UI.Image>();
        img.color = color;
        img.sprite = White();
        img.raycastTarget = false;
        return img;
    }

    static Text Label(Transform parent, string name, int size, FontStyle style, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        var text = go.GetComponent<Text>();
        text.font = Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "Arial" }, size);
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.raycastTarget = false;
        text.supportRichText = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    static Button ButtonOf(Transform parent, string name, Color fill, Color ink, string caption, out Text label)
    {
        var img = Plate(parent, name, fill);
        img.raycastTarget = true;
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        label = Label(img.transform, "Label", 22, FontStyle.Bold, ink);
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

    void LayoutButtons(bool canSave)
    {
        if (saveGo != null)
            saveGo.SetActive(canSave);
        if (!canSave)
        {
            if (playGo != null)
                Place(playGo.GetComponent<RectTransform>(), -220f, 0f, 160f, 56f);
            if (genGo != null)
                Place(genGo.GetComponent<RectTransform>(), 0f, 0f, 160f, 56f);
            if (cancelGo != null)
                Place(cancelGo.GetComponent<RectTransform>(), 220f, 0f, 160f, 56f);
            return;
        }
        if (playGo != null)
            Place(playGo.GetComponent<RectTransform>(), -255f, 0f, 150f, 56f);
        if (genGo != null)
            Place(genGo.GetComponent<RectTransform>(), -85f, 0f, 150f, 56f);
        if (saveGo != null)
            Place(saveGo.GetComponent<RectTransform>(), 85f, 0f, 150f, 56f);
        if (cancelGo != null)
            Place(cancelGo.GetComponent<RectTransform>(), 255f, 0f, 150f, 56f);
    }

    void FitPreview(int w, int h)
    {
        if (preview == null)
            return;
        if (w < 16 || h < 16)
        {
            w = 16;
            h = 9;
        }
        float aspect = (float)w / h;
        float maxW = 680f;
        float maxH = 382f;
        float pw = maxW;
        float ph = maxW / aspect;
        if (ph > maxH)
        {
            ph = maxH;
            pw = maxH * aspect;
        }
        Place(preview.rectTransform, 0f, -124f, pw, ph);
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

    void ApplyLanguage()
    {
        if (title != null)
            title.text = Loc("Highlight_Title", "高光时刻");
        if (making != null)
            making.text = Loc("Highlight_Preparing", "正在整理画面");
        if (playLabel != null)
            playLabel.text = previewing ? Loc("Highlight_Stop", "停止") : Loc("Highlight_Preview", "预览");
        if (genLabel != null)
        {
            if (generating)
                genLabel.text = Loc("Highlight_Generating", "生成中");
            else if (HighlightRecorder.HasVideo)
                genLabel.text = Loc("Highlight_Generated", "已生成");
            else
                genLabel.text = Loc("Highlight_Generate", "生成");
        }
        if (saveLabel != null)
            saveLabel.text = Loc("Highlight_Save", "保存");
        if (cancelLabel != null)
            cancelLabel.text = Loc("Highlight_Cancel", "取消");
        if (generating && barText != null)
            barText.text = Loc("Highlight_GeneratingPct", "生成中 {0}%", Mathf.RoundToInt(HighlightRecorder.GenerateProgress * 100f));
        ApplySub();
    }

    void SetScore(int score)
    {
        subMode = 1;
        subScore = score;
        ApplySub();
    }

    void SetSub(int mode, string key, string fallback)
    {
        subMode = mode;
        subScore = 0;
        if (sub != null)
            sub.text = Loc(key, fallback);
    }

    void ApplySub()
    {
        if (sub == null)
            return;
        if (subMode == 1)
            sub.text = Loc("Highlight_Score", "本回合得分 {0}", subScore);
        else if (subMode == 2)
            sub.text = Loc("Highlight_GenerateFail", "生成失败");
        else if (subMode == 3)
            sub.text = Loc("Highlight_SaveFail", "保存失败");
        else
            sub.text = "";
    }

    static string Loc(string key, string fallback, params object[] args)
    {
        string t = args != null && args.Length > 0
            ? LocalizationManager.GetText(key, args)
            : LocalizationManager.GetText(key);
        if (string.IsNullOrEmpty(t) || t == key)
            return args != null && args.Length > 0 ? string.Format(fallback, args) : fallback;
        return t;
    }

    static class WinSave
    {
        public static string PickMp4(string suggested)
        {
#if UNITY_EDITOR
            return UnityEditor.EditorUtility.SaveFilePanel(Loc("Highlight_SaveTitle", "保存高光"), "", Path.GetFileNameWithoutExtension(suggested), "mp4");
#else
            return PickNative(suggested);
#endif
        }

#if !UNITY_EDITOR
        static string PickNative(string suggested)
        {
            var ofn = new OpenFileName();
            ofn.structSize = Marshal.SizeOf(typeof(OpenFileName));
            ofn.filter = "MP4\0*.mp4\0\0";
            ofn.file = suggested + new string('\0', 260);
            ofn.maxFile = ofn.file.Length;
            ofn.title = Loc("Highlight_SaveTitle", "保存高光");
            ofn.defExt = "mp4";
            ofn.flags = 0x00000002 | 0x00000800 | 0x00080000;
            if (!GetSaveFileName(ref ofn))
                return null;
            return ofn.file;
        }

        [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetSaveFileNameW", SetLastError = true)]
        static extern bool GetSaveFileName(ref OpenFileName ofn);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct OpenFileName
        {
            public int structSize;
            public IntPtr dlgOwner;
            public IntPtr instance;
            public string filter;
            public string customFilter;
            public int maxCustFilter;
            public int filterIndex;
            public string file;
            public int maxFile;
            public string fileTitle;
            public int maxFileTitle;
            public string initialDir;
            public string title;
            public int flags;
            public short fileOffset;
            public short fileExtension;
            public string defExt;
            public IntPtr custData;
            public IntPtr hook;
            public string templateName;
            public IntPtr reservedPtr;
            public int reservedInt;
            public int flagsEx;
        }
#endif
    }
}
