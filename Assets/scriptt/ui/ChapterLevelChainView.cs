// SPDX-License-Identifier: MIT
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

/// <summary>
/// 第二/三/四章选关：横向关卡链。当前关始终居中，一屏最多 5 个；
/// 屏幕外节点隐藏，相邻虚线仍伸到边缘。
/// </summary>
public class ChapterLevelChainView : MonoBehaviour
{
    public const int VisibleCount = 5;

    public struct NodeInfo
    {
        public string caption;
        public string number;
        public string status;
        public bool isCurrent;
        public bool interactable;
    }

    static readonly Color Ink = new Color(0.95f, 0.96f, 0.97f, 1f);
    static readonly Color Muted = new Color(0.62f, 0.66f, 0.72f, 1f);
    static readonly Color Box = new Color(0.22f, 0.23f, 0.25f, 1f);
    static readonly Color BoxDone = new Color(0.28f, 0.30f, 0.31f, 1f);
    static readonly Color BoxLocked = new Color(0.16f, 0.17f, 0.18f, 1f);
    static readonly Color CurrentRed = new Color(0.89f, 0.22f, 0.24f, 1f);
    static readonly Color DotOn = new Color(0.78f, 0.80f, 0.84f, 0.85f);
    static readonly Color DotOff = new Color(0.42f, 0.44f, 0.48f, 0.55f);

    public System.Action<int> OnNodeChosen;
    public System.Action OnPlayClicked;

    RectTransform root;
    RectTransform viewport;
    RectTransform track;
    RectTransform linkLayer;
    RectTransform nodeLayer;
    RectTransform ellipsisL;
    RectTransform ellipsisR;
    RectTransform cardRt;
    TextMeshProUGUI cardTitle;
    TextMeshProUGUI cardK1, cardV1, cardK2, cardV2;
    TextMeshProUGUI playLabel;
    Button playBtn;
    Sprite white;
    Sprite roundSprite;
    Sprite circleSprite;
    Sprite ringSprite;
    Sprite dashSprite;
    Sprite arrowSprite;

    readonly List<NodeUi> nodes = new List<NodeUi>();
    readonly List<LinkUi> links = new List<LinkUi>();
    readonly List<NodeInfo> cache = new List<NodeInfo>();

    int selected;
    float scroll;
    float lastW = -1f;
    bool snapping = true;
    Tweener scrollTween;
    Sequence advanceSeq;

    struct NodeUi
    {
        public RectTransform rt;
        public CanvasGroup cg;
        public Image pad;
        public Image ring;
        public TextMeshProUGUI caption;
        public TextMeshProUGUI number;
        public int index;
    }

    struct LinkUi
    {
        public RectTransform rt;
        public Image dash;
        public Image arrow;
    }

    public static ChapterLevelChainView Ensure(RectTransform parent, Sprite whiteSprite)
    {
        Transform existing = parent.Find("LevelChain");
        if (existing != null)
        {
            var node0 = existing.Find("Viewport/Track/Nodes/Node0");
            bool stale = node0 != null &&
                         (node0.GetComponent<Button>() != null || node0.GetComponent<Outline>() != null);
            if (stale)
            {
                existing.gameObject.name = "LevelChain_Old";
                Object.Destroy(existing.gameObject);
                existing = null;
            }
        }
        if (existing != null)
        {
            var view = existing.GetComponent<ChapterLevelChainView>();
            if (view != null)
            {
                if (view.white == null) view.white = whiteSprite;
                view.UpgradeCircleSprites();
                return view;
            }
        }

        var go = new GameObject("LevelChain", typeof(RectTransform), typeof(ChapterLevelChainView));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var viewNew = go.GetComponent<ChapterLevelChainView>();
        viewNew.root = rt;
        viewNew.white = whiteSprite;
        viewNew.Build();
        return viewNew;
    }

    public void SetVisible(bool on)
    {
        if (gameObject.activeSelf == on) return;
        gameObject.SetActive(on);
        if (on) snapping = true;
    }

    public Button GetNodeButton(int index) => null;

    public int NodeCount => nodes.Count;

    public void Bind(IList<NodeInfo> infos, int selectedIndex, bool animate)
    {
        if (infos == null) return;
        EnsureNodes(infos.Count);
        cache.Clear();
        for (int i = 0; i < infos.Count; i++)
            cache.Add(infos[i]);

        selected = Mathf.Clamp(selectedIndex, 0, Mathf.Max(0, infos.Count - 1));
        ApplyNodeVisuals();
        SetScroll(selected, animate && !snapping && gameObject.activeInHierarchy);
        snapping = false;
        Layout();
    }

    public void SetCard(string title, string k1, string v1, string k2, string v2, string playText, bool playOn)
    {
        if (cardTitle != null) cardTitle.text = title ?? "";
        if (cardK1 != null) cardK1.text = k1 ?? "";
        if (cardV1 != null) cardV1.text = v1 ?? "";
        if (cardK2 != null) cardK2.text = k2 ?? "";
        if (cardV2 != null) cardV2.text = v2 ?? "";
        if (playLabel != null) playLabel.text = playText ?? "";
        if (playBtn != null) playBtn.interactable = playOn;
        if (playBtn != null)
        {
            var img = playBtn.GetComponent<Image>();
            if (img != null)
                img.color = playOn
                    ? new Color(0.32f, 0.33f, 0.36f, 1f)
                    : new Color(0.22f, 0.23f, 0.25f, 0.7f);
        }
        if (playLabel != null)
            playLabel.color = playOn ? Ink : Muted;
    }

    public void SetPlayButtonVisible(bool on)
    {
        if (playBtn != null)
            playBtn.gameObject.SetActive(on);
    }

    public void KillAdvanceAnim()
    {
        if (advanceSeq != null && advanceSeq.IsActive())
            advanceSeq.Kill(false);
        advanceSeq = null;
        if (scrollTween != null && scrollTween.IsActive())
            scrollTween.Kill(false);
        scrollTween = null;
        for (int i = 0; i < nodes.Count; i++)
        {
            if (nodes[i].rt != null)
            {
                nodes[i].rt.DOKill();
                nodes[i].rt.localScale = Vector3.one;
            }
        }
    }

    /// <summary>小节过关：当前关打点变已完成，再滑到下一关并点亮。</summary>
    public void PlayAdvance(int fromIndex, int toIndex, System.Action onDone)
    {
        KillAdvanceAnim();
        if (cache.Count == 0)
        {
            onDone?.Invoke();
            return;
        }

        fromIndex = Mathf.Clamp(fromIndex, 0, cache.Count - 1);
        bool hasNext = toIndex >= 0 && toIndex < cache.Count && toIndex != fromIndex;
        if (!hasNext)
            toIndex = fromIndex;

        selected = fromIndex;
        Mark(fromIndex, "open", true);
        ApplyNodeVisuals();
        SetScroll(fromIndex, false);
        ApplyPositions();

        var fromRt = fromIndex < nodes.Count ? nodes[fromIndex].rt : null;
        var toRt = hasNext && toIndex < nodes.Count ? nodes[toIndex].rt : null;

        advanceSeq = DOTween.Sequence().SetUpdate(true).SetTarget(this);
        if (fromRt != null)
            advanceSeq.Append(fromRt.DOScale(1.28f, 0.22f).SetEase(Ease.OutBack).SetUpdate(true));
        else
            advanceSeq.AppendInterval(0.08f);

        advanceSeq.AppendCallback(() =>
        {
            Mark(fromIndex, "done", false);
            ApplyNodeVisuals();
        });

        if (fromRt != null)
            advanceSeq.Append(fromRt.DOScale(1f, 0.18f).SetEase(Ease.InOutQuad).SetUpdate(true));

        if (hasNext)
        {
            advanceSeq.Append(DOTween.To(() => scroll, v =>
            {
                scroll = v;
                selected = Mathf.RoundToInt(v);
                ApplyPositions();
            }, toIndex, 0.36f).SetEase(Ease.OutCubic).SetUpdate(true));
            advanceSeq.AppendCallback(() =>
            {
                selected = toIndex;
                Mark(toIndex, "open", true);
                ApplyNodeVisuals();
            });
            if (toRt != null)
            {
                advanceSeq.Append(toRt.DOScale(1.22f, 0.2f).SetEase(Ease.OutBack).SetUpdate(true));
                advanceSeq.Append(toRt.DOScale(1f, 0.18f).SetEase(Ease.InOutQuad).SetUpdate(true));
            }
            else
                advanceSeq.AppendInterval(0.12f);
        }
        else
            advanceSeq.AppendInterval(0.12f);

        advanceSeq.OnComplete(() =>
        {
            advanceSeq = null;
            onDone?.Invoke();
        });
    }

    void Mark(int index, string status, bool current)
    {
        if (index < 0 || index >= cache.Count) return;
        var info = cache[index];
        info.status = status;
        info.isCurrent = current;
        cache[index] = info;
    }

    void LateUpdate()
    {
        if (!gameObject.activeInHierarchy || root == null) return;
        float w = viewport != null ? viewport.rect.width : root.rect.width;
        if (Mathf.Abs(w - lastW) > 1f)
            Layout();
        else
            ApplyPositions();
    }

    void Build()
    {
        roundSprite = MakeRoundSprite(64, 10);
        UpgradeCircleSprites();
        dashSprite = MakeDashSprite();
        arrowSprite = MakeArrowSprite();
        if (white == null)
            white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);

        viewport = Child("Viewport");
        viewport.anchorMin = new Vector2(0f, 0.46f);
        viewport.anchorMax = new Vector2(1f, 0.94f);
        viewport.offsetMin = new Vector2(8f, 0f);
        viewport.offsetMax = new Vector2(-8f, 0f);
        var mask = viewport.gameObject.AddComponent<RectMask2D>();
        mask.padding = Vector4.zero;

        track = Child("Track", viewport);
        track.anchorMin = track.anchorMax = new Vector2(0.5f, 0.5f);
        track.pivot = new Vector2(0.5f, 0.5f);
        track.sizeDelta = new Vector2(800f, 120f);

        linkLayer = Child("Links", track);
        nodeLayer = Child("Nodes", track);

        ellipsisL = MakeEllipsis("EllipsisL", true);
        ellipsisR = MakeEllipsis("EllipsisR", false);

        BuildCard();
    }

    RectTransform MakeEllipsis(string name, bool left)
    {
        var rt = Child(name);
        rt.anchorMin = rt.anchorMax = left ? new Vector2(0f, 0.70f) : new Vector2(1f, 0.70f);
        rt.pivot = left ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
        rt.sizeDelta = new Vector2(54f, 28f);
        rt.anchoredPosition = left ? new Vector2(6f, 0f) : new Vector2(-6f, 0f);
        var tmp = Tmp(rt, "Dots", "···", 22f, Muted, TextAlignmentOptions.Center);
        Stretch(tmp.rectTransform);
        rt.gameObject.SetActive(false);
        return rt;
    }

    void BuildCard()
    {
        cardRt = Child("Card");
        cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.18f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(268f, 136f);
        var bg = cardRt.gameObject.AddComponent<Image>();
        bg.sprite = roundSprite;
        bg.type = Image.Type.Sliced;
        bg.pixelsPerUnitMultiplier = 1.6f;
        bg.color = new Color(0.20f, 0.21f, 0.23f, 0.98f);
        bg.raycastTarget = true;
        var ol = cardRt.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(1f, 1f, 1f, 0.16f);
        ol.effectDistance = new Vector2(1.2f, -1.2f);

        cardTitle = Tmp(cardRt, "Title", "Level 1", 26f, Ink, TextAlignmentOptions.Center);
        var tRt = cardTitle.rectTransform;
        tRt.anchorMin = new Vector2(0.08f, 0.68f);
        tRt.anchorMax = new Vector2(0.92f, 0.96f);
        tRt.offsetMin = tRt.offsetMax = Vector2.zero;
        cardTitle.fontStyle = FontStyles.Bold;

        cardK1 = Tmp(cardRt, "K1", "奖励", 13f, Muted, TextAlignmentOptions.Left);
        SetRow(cardK1.rectTransform, 0.08f, 0.50f, 0.48f, 0.68f);
        cardV1 = Tmp(cardRt, "V1", "", 13f, new Color(0.95f, 0.86f, 0.18f, 1f), TextAlignmentOptions.Right);
        SetRow(cardV1.rectTransform, 0.48f, 0.50f, 0.92f, 0.68f);

        cardK2 = Tmp(cardRt, "K2", "过关分", 13f, Muted, TextAlignmentOptions.Left);
        SetRow(cardK2.rectTransform, 0.08f, 0.34f, 0.48f, 0.52f);
        cardV2 = Tmp(cardRt, "V2", "0", 13f, Ink, TextAlignmentOptions.Right);
        SetRow(cardV2.rectTransform, 0.48f, 0.34f, 0.92f, 0.52f);

        playBtn = new GameObject("Play", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button)).GetComponent<Button>();
        playBtn.transform.SetParent(cardRt, false);
        var pRt = playBtn.GetComponent<RectTransform>();
        pRt.anchorMin = new Vector2(0.1f, 0.08f);
        pRt.anchorMax = new Vector2(0.9f, 0.30f);
        pRt.offsetMin = pRt.offsetMax = Vector2.zero;
        var pImg = playBtn.GetComponent<Image>();
        pImg.sprite = roundSprite;
        pImg.type = Image.Type.Sliced;
        pImg.color = new Color(0.32f, 0.33f, 0.36f, 1f);
        var nav = playBtn.navigation;
        nav.mode = Navigation.Mode.None;
        playBtn.navigation = nav;
        playBtn.onClick.AddListener(() => OnPlayClicked?.Invoke());
        playLabel = Tmp(playBtn.transform, "Label", "开始挑战", 16f, Ink, TextAlignmentOptions.Center);
        Stretch(playLabel.rectTransform);
        playLabel.fontStyle = FontStyles.Bold;
    }

    static void SetRow(RectTransform rt, float x0, float y0, float x1, float y1)
    {
        rt.anchorMin = new Vector2(x0, y0);
        rt.anchorMax = new Vector2(x1, y1);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    void EnsureNodes(int count)
    {
        count = Mathf.Max(0, count);
        while (nodes.Count < count)
            nodes.Add(MakeNode(nodes.Count));
        while (links.Count < Mathf.Max(0, count - 1))
            links.Add(MakeLink(links.Count));

        for (int i = 0; i < nodes.Count; i++)
        {
            bool on = i < count;
            if (nodes[i].rt != null)
                nodes[i].rt.gameObject.SetActive(on);
        }
        for (int i = 0; i < links.Count; i++)
        {
            bool on = i < count - 1;
            if (links[i].rt != null)
                links[i].rt.gameObject.SetActive(on);
        }
        while (nodes.Count > count)
        {
            int last = nodes.Count - 1;
            if (nodes[last].rt != null) Destroy(nodes[last].rt.gameObject);
            nodes.RemoveAt(last);
        }
        while (links.Count > Mathf.Max(0, count - 1))
        {
            int last = links.Count - 1;
            if (links[last].rt != null) Destroy(links[last].rt.gameObject);
            links.RemoveAt(last);
        }
    }

    NodeUi MakeNode(int index)
    {
        var go = new GameObject("Node" + index, typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        go.transform.SetParent(nodeLayer, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(96f, 96f);

        var pad = go.GetComponent<Image>();
        pad.sprite = circleSprite;
        pad.type = Image.Type.Simple;
        pad.preserveAspect = true;
        pad.color = Box;
        pad.raycastTarget = false;

        var ring = Img(rt, "Ring", ringSprite, Color.white);
        var rRt = ring.rectTransform;
        rRt.anchorMin = Vector2.zero;
        rRt.anchorMax = Vector2.one;
        rRt.offsetMin = new Vector2(-6f, -6f);
        rRt.offsetMax = new Vector2(6f, 6f);
        ring.preserveAspect = true;
        ring.gameObject.SetActive(false);

        var caption = Tmp(rt, "Cap", "LEVEL", 11f, Ink, TextAlignmentOptions.Bottom);
        var cRt = caption.rectTransform;
        cRt.anchorMin = new Vector2(0.10f, 0.54f);
        cRt.anchorMax = new Vector2(0.90f, 0.84f);
        cRt.offsetMin = cRt.offsetMax = Vector2.zero;
        caption.characterSpacing = 1.5f;

        var number = Tmp(rt, "Num", (index + 1).ToString(), 28f, Ink, TextAlignmentOptions.Top);
        var nRt = number.rectTransform;
        nRt.anchorMin = new Vector2(0.10f, 0.14f);
        nRt.anchorMax = new Vector2(0.90f, 0.58f);
        nRt.offsetMin = nRt.offsetMax = Vector2.zero;
        number.fontStyle = FontStyles.Bold;

        return new NodeUi
        {
            rt = rt,
            cg = go.GetComponent<CanvasGroup>(),
            pad = pad,
            ring = ring,
            caption = caption,
            number = number,
            index = index,
        };
    }

    LinkUi MakeLink(int index)
    {
        var go = new GameObject("Link" + index, typeof(RectTransform));
        go.transform.SetParent(linkLayer, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(40f, 10f);

        var dash = Img(rt, "Dash", dashSprite, DotOn);
        var dRt = dash.rectTransform;
        dRt.anchorMin = new Vector2(0f, 0.5f);
        dRt.anchorMax = new Vector2(1f, 0.5f);
        dRt.pivot = new Vector2(0.5f, 0.5f);
        dRt.offsetMin = new Vector2(0f, -2f);
        dRt.offsetMax = new Vector2(-10f, 2f);
        dash.type = Image.Type.Tiled;
        dash.raycastTarget = false;

        var arrow = Img(rt, "Arrow", arrowSprite, DotOn);
        var aRt = arrow.rectTransform;
        aRt.anchorMin = aRt.anchorMax = new Vector2(1f, 0.5f);
        aRt.pivot = new Vector2(1f, 0.5f);
        aRt.sizeDelta = new Vector2(10f, 10f);
        aRt.anchoredPosition = Vector2.zero;
        arrow.raycastTarget = false;

        return new LinkUi { rt = rt, dash = dash, arrow = arrow };
    }

    void ApplyNodeVisuals()
    {
        for (int i = 0; i < nodes.Count && i < cache.Count; i++)
        {
            var info = cache[i];
            var n = nodes[i];
            if (n.caption != null) n.caption.text = string.IsNullOrEmpty(info.caption) ? "LEVEL" : info.caption;
            if (n.number != null) n.number.text = info.number ?? (i + 1).ToString();

            bool currentHere = info.isCurrent || i == selected;
            Color fill = Box;
            Color text = Ink;
            if (info.isCurrent)
            {
                fill = CurrentRed;
                text = Color.white;
            }
            else if (info.status == "done")
            {
                fill = BoxDone;
                text = new Color(0.78f, 1f, 0.83f, 1f);
            }
            else if (info.status == "locked" || info.status == "full")
            {
                fill = BoxLocked;
                text = new Color(0.45f, 0.48f, 0.52f, 1f);
            }
            if (n.pad != null) n.pad.color = fill;
            if (n.caption != null) n.caption.color = text;
            if (n.number != null) n.number.color = text;
            if (n.ring != null)
            {
                n.ring.gameObject.SetActive(currentHere);
                n.ring.color = info.isCurrent ? Color.white : new Color(1f, 1f, 1f, 0.85f);
            }
        }
    }

    void SetScroll(int center, bool animate)
    {
        if (scrollTween != null && scrollTween.IsActive())
            scrollTween.Kill(false);
        if (!animate)
        {
            scroll = center;
            return;
        }
        scrollTween = DOTween.To(() => scroll, v =>
        {
            scroll = v;
            ApplyPositions();
        }, center, 0.28f).SetEase(Ease.OutCubic).SetUpdate(true);
    }

    void Layout()
    {
        if (viewport == null) return;
        lastW = viewport.rect.width;
        ApplyPositions();
    }

    void ApplyPositions()
    {
        if (viewport == null || track == null) return;
        float vw = viewport.rect.width;
        float vh = viewport.rect.height;
        if (vw < 20f) vw = 640f;
        if (vh < 20f) vh = 160f;

        float step = vw / VisibleCount;
        float box = Mathf.Clamp(step * 0.72f, 64f, 118f);
        float linkW = Mathf.Max(16f, step - box);
        track.sizeDelta = new Vector2(Mathf.Max(vw, Mathf.Max(1, nodes.Count) * step + box), Mathf.Max(box + 8f, 96f));

        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            if (n.rt == null) continue;
            n.rt.sizeDelta = new Vector2(box, box);
            n.rt.anchoredPosition = new Vector2((i - scroll) * step, 0f);

            float dist = Mathf.Abs(i - scroll);
            bool show = dist <= 2.02f;
            if (n.cg != null)
            {
                n.cg.alpha = show ? 1f : 0f;
                n.cg.blocksRaycasts = false;
                n.cg.interactable = false;
            }
        }

        for (int i = 0; i < links.Count; i++)
        {
            var L = links[i];
            if (L.rt == null) continue;
            float x0 = (i - scroll) * step;
            float x1 = (i + 1 - scroll) * step;
            float mid = (x0 + x1) * 0.5f;
            L.rt.sizeDelta = new Vector2(linkW, 12f);
            L.rt.anchoredPosition = new Vector2(mid, 0f);

            bool near = Mathf.Abs(i - scroll) <= VisibleCount * 0.5f + 0.6f
                        || Mathf.Abs(i + 1 - scroll) <= VisibleCount * 0.5f + 0.6f;
            L.rt.gameObject.SetActive(near);

            bool lit = i < selected || (i + 1 <= selected);
            Color c = lit ? DotOn : DotOff;
            if (L.dash != null) L.dash.color = c;
            if (L.arrow != null) L.arrow.color = c;
        }

        int nCount = nodes.Count;
        if (ellipsisL != null)
            ellipsisL.gameObject.SetActive(nCount > VisibleCount && scroll > 2.05f);
        if (ellipsisR != null)
            ellipsisR.gameObject.SetActive(nCount > VisibleCount && scroll < nCount - 3.05f);
    }

    RectTransform Child(string name, RectTransform parent = null)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent != null ? parent : root, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
        return rt;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static Image Img(Transform parent, string name, Sprite sp, Color c)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sp;
        img.color = c;
        img.raycastTarget = false;
        return img;
    }

    static TextMeshProUGUI Tmp(Transform parent, string name, string text, float size, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        var font = LocalizationManager.GetCurrentFont();
        if (!LocalizationManager.IsUsableTmpFont(font))
            font = LocalizationManager.GetChineseUiFont();
        LocalizationManager.SafeSetText(tmp, text ?? "", font);
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = false;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.richText = true;
        return tmp;
    }

    static Sprite MakeRoundSprite(int size, int radius)
    {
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
                float dx = 0f, dy = 0f;
                if (x < r && y < r) { dx = r - x; dy = r - y; }
                else if (x > max - r && y < r) { dx = x - (max - r); dy = r - y; }
                else if (x < r && y > max - r) { dx = r - x; dy = y - (max - r); }
                else if (x > max - r && y > max - r) { dx = x - (max - r); dy = y - (max - r); }
                byte a = 255;
                if (dx > 0f || dy > 0f)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float t = Mathf.Clamp01(r - d + 0.5f);
                    a = (byte)(t * 255f);
                }
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        sp.name = "ChainRound";
        return sp;
    }

    const int CircleTexSize = 256;

    void UpgradeCircleSprites()
    {
        if (circleSprite != null && circleSprite.texture != null && circleSprite.texture.width >= CircleTexSize
            && ringSprite != null && ringSprite.texture != null && ringSprite.texture.width >= CircleTexSize)
            return;
        circleSprite = MakeCircleSprite(CircleTexSize);
        ringSprite = MakeRingSprite(CircleTexSize, 5.2f * (CircleTexSize / 64f));
        for (int i = 0; i < nodes.Count; i++)
        {
            if (nodes[i].pad != null) nodes[i].pad.sprite = circleSprite;
            if (nodes[i].ring != null) nodes[i].ring.sprite = ringSprite;
        }
    }

    static float SoftCover(float dist, float radius, float aa = 1.6f)
    {
        return Mathf.SmoothStep(0f, 1f, (radius + aa - dist) / (aa * 2f));
    }

    static Sprite MakeCircleSprite(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[size * size];
        float m = size * 0.5f;
        float r = m - 2.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(m, m));
                byte a = (byte)(SoftCover(d, r) * 255f);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        sp.name = "ChainCircle";
        return sp;
    }

    static Sprite MakeRingSprite(int size, float thickness)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[size * size];
        float m = size * 0.5f;
        float outer = m - 2.5f;
        float inner = Mathf.Max(2f, outer - thickness);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(m, m));
                float a = Mathf.Clamp01(SoftCover(d, outer) - SoftCover(d, inner));
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        sp.name = "ChainRing";
        return sp;
    }

    static Sprite MakeDashSprite()
    {
        const int w = 16, h = 4;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Point;
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool on = x < 6;
                px[y * w + x] = on ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        sp.name = "ChainDash";
        return sp;
    }

    static Sprite MakeArrowSprite()
    {
        const int s = 12;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[s * s];
        float cx = 3.5f, cy = (s - 1) * 0.5f;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float t = (x - cx) / (s - 1 - cx);
                float half = Mathf.Lerp((s - 1) * 0.48f, 0f, Mathf.Clamp01(t));
                bool on = x >= cx && Mathf.Abs(y - cy) <= half + 0.45f;
                px[y * s + x] = on ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        var sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(1f, 0.5f), 100f);
        sp.name = "ChainArrow";
        return sp;
    }
}
