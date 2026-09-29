// SPDX-License-Identifier: MIT
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

/// <summary>选关页第二章：杀戮尖塔式节点连线。</summary>
public class RoguelikeMapView : MonoBehaviour
{
    static readonly Color Boom = new Color(0f, 0.941f, 1f, 1f);
    static readonly Color Cube = new Color(0f, 0.867f, 0.094f, 1f);
    static readonly Color Hot = new Color(1f, 0.922f, 0.016f, 1f);
    static readonly Color Ink = new Color(0.918f, 0.965f, 1f, 1f);
    static readonly Color Locked = new Color(0.290f, 0.333f, 0.392f, 1f);
    static readonly Color Navy = new Color(0.06f, 0.16f, 0.42f, 1f);

    public float NodeSize = 42f;
    const float LineThick = 3.2f;
    public float PadX = 52f;
    public float PadTop = 10f;
    public float PadBot = 100f;

    RectTransform root;
    RectTransform lineLayer;
    RectTransform nodeLayer;
    Sprite white;
    Sprite circle;
    Sprite trophy;
    readonly List<LineUi> lines = new List<LineUi>();
    readonly List<NodeUi> nodeUis = new List<NodeUi>();
    Sequence clearSeq;

    public System.Action<int> OnNodeChosen;
    public System.Action OnMapChanged;

    struct LineUi
    {
        public int from;
        public int to;
        public GameObject go;
        public Image img;
    }

    struct NodeUi
    {
        public int id;
        public RectTransform rt;
        public Image disc;
        public Image glow;
        public Image ring;
        public Image trophy;
        public TextMeshProUGUI label;
        public Button btn;
    }

    public static RoguelikeMapView Ensure(RectTransform parent, Sprite whiteSprite)
    {
        Transform existing = parent.Find("RogueMap");
        if (existing != null)
        {
            var view = existing.GetComponent<RoguelikeMapView>();
            if (view != null) return view;
        }

        var go = new GameObject("RogueMap", typeof(RectTransform), typeof(RoguelikeMapView));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var viewNew = go.GetComponent<RoguelikeMapView>();
        viewNew.root = rt;
        viewNew.white = whiteSprite;
        viewNew.BuildLayers();
        return viewNew;
    }

    void BuildLayers()
    {
        lineLayer = ChildLayer("Lines");
        nodeLayer = ChildLayer("Nodes");
    }

    RectTransform ChildLayer(string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(root, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    public void SetVisible(bool on)
    {
        if (!on)
        {
            gameObject.SetActive(false);
            return;
        }
        bool wasOff = !gameObject.activeSelf;
        gameObject.SetActive(true);
        if (wasOff) Rebuild();
    }

    public void Rebuild()
    {
        if (clearSeq != null && clearSeq.IsActive())
            clearSeq.Kill(false);
        clearSeq = null;
        RoguelikeMap.Ensure();
        ClearKids(lineLayer, lines);
        ClearKids(nodeLayer, nodeUis);
        if (root == null) return;

        float w = root.rect.width;
        float h = root.rect.height;
        if (w < 20f) w = 700f;
        if (h < 20f) h = 360f;
        // 避开标题/图例，并把底排抬进板内中部（对齐选关页红框区域）
        float padX = PadX;
        float padTop = PadTop;
        float padBot = PadBot;
        float half = NodeSize * 0.55f;
        float x0 = padX + half;
        float x1 = w - padX - half;
        float yTop = padTop + half;
        float yBot = h - padBot - half;
        if (yBot < yTop + NodeSize * 4f)
            yBot = yTop + NodeSize * 4f;

        var map = RoguelikeMap.Nodes;
        var pos = new Dictionary<int, Vector2>(map.Count);
        for (int i = 0; i < map.Count; i++)
        {
            var n = map[i];
            float x = Mathf.Lerp(x0, x1, n.nx);
            float yFromTop = Mathf.Lerp(yBot, yTop, n.ny);
            pos[n.id] = new Vector2(x, yFromTop);
        }

        for (int i = 0; i < map.Count; i++)
        {
            var n = map[i];
            if (n.next == null) continue;
            bool fromCleared = RoguelikeMap.IsCleared(n.id) || n.id == RoguelikeMap.CurrentId;
            for (int k = 0; k < n.next.Count; k++)
            {
                int to = n.next[k];
                bool lit = fromCleared || RoguelikeMap.IsReachable(to);
                AddLine(n.id, to, pos[n.id], pos[to], lit);
            }
        }

        for (int i = 0; i < map.Count; i++)
            AddNode(map[i], pos[map[i].id]);

        RefreshNodeVisuals();
    }

    void AddLine(int from, int to, Vector2 a, Vector2 b, bool lit)
    {
        var go = new GameObject("Line", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(lineLayer, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 0.5f);
        Vector2 aPos = new Vector2(a.x, -a.y);
        Vector2 bPos = new Vector2(b.x, -b.y);
        Vector2 d = bPos - aPos;
        float len = d.magnitude;
        float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        rt.sizeDelta = new Vector2(len, LineThick);
        rt.anchoredPosition = aPos;
        rt.localRotation = Quaternion.Euler(0f, 0f, ang);
        var img = go.GetComponent<Image>();
        img.sprite = white;
        img.raycastTarget = false;
        img.color = LineColor(lit);
        lines.Add(new LineUi { from = from, to = to, go = go, img = img });
    }

    static Color LineColor(bool lit)
    {
        return lit
            ? new Color(Boom.r, Boom.g, Boom.b, 0.72f)
            : new Color(0.22f, 0.26f, 0.32f, 0.55f);
    }

    void AddNode(RoguelikeNode n, Vector2 p)
    {
        var go = new GameObject("N" + n.id, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(nodeLayer, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(NodeSize, NodeSize);
        rt.anchoredPosition = new Vector2(p.x, -p.y);

        var hit = go.GetComponent<Image>();
        hit.sprite = white;
        hit.color = new Color(1f, 1f, 1f, 0.001f);
        hit.raycastTarget = false;

        var glow = Img(go.transform, "Glow", GetCircle(), new Color(Boom.r, Boom.g, Boom.b, 0.28f));
        glow.rectTransform.sizeDelta = new Vector2(NodeSize * 1.55f, NodeSize * 1.55f);

        var disc = Img(go.transform, "Disc", GetCircle(), Color.white);
        disc.rectTransform.sizeDelta = new Vector2(NodeSize, NodeSize);

        var ring = Img(go.transform, "Ring", GetCircle(), new Color(Hot.r, Hot.g, Hot.b, 0.9f));
        ring.rectTransform.sizeDelta = new Vector2(NodeSize + 10f, NodeSize + 10f);
        ring.gameObject.SetActive(false);

        bool boss = n.kind == RoguelikeNodeKind.Boss;
        Image cup = null;
        if (boss)
        {
            cup = Img(go.transform, "Trophy", GetTrophy(), Color.white);
            float cupS = NodeSize * 1.08f;
            cup.rectTransform.sizeDelta = new Vector2(cupS, cupS);
            cup.preserveAspect = true;
        }

        var label = Tmp(go.transform, "Lb", NodeNumber(n), 16f, Ink);
        var lRt = label.rectTransform;
        lRt.anchorMin = Vector2.zero;
        lRt.anchorMax = Vector2.one;
        lRt.offsetMin = lRt.offsetMax = Vector2.zero;
        if (boss) label.gameObject.SetActive(false);

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = hit;
        btn.interactable = false;
        btn.transition = Selectable.Transition.None;

        nodeUis.Add(new NodeUi
        {
            id = n.id,
            rt = rt,
            disc = disc,
            glow = glow,
            ring = ring,
            trophy = cup,
            label = label,
            btn = btn
        });
    }

    public void RefreshNodeVisuals()
    {
        int nextId = RoguelikeMap.FirstReachableId();
        int cur = RoguelikeMap.CurrentId;
        for (int i = 0; i < nodeUis.Count; i++)
        {
            var ui = nodeUis[i];
            var n = RoguelikeMap.Get(ui.id);
            bool done = RoguelikeMap.IsCleared(ui.id);
            bool here = cur >= 0 && ui.id == cur;
            bool open = RoguelikeMap.IsReachable(ui.id);
            bool selected = open && ui.id == nextId;

            Color fill;
            if (done || here) fill = new Color(0.05f, 0.22f, 0.12f, 0.98f);
            else if (open) fill = new Color(0.03f, 0.14f, 0.22f, 0.98f);
            else fill = new Color(0.08f, 0.09f, 0.11f, 0.95f);
            if (n.kind == RoguelikeNodeKind.Boss)
                fill = open || here || done
                    ? new Color(0.28f, 0.16f, 0.02f, 0.98f)
                    : new Color(0.12f, 0.09f, 0.04f, 0.95f);
            if (n.kind == RoguelikeNodeKind.Elite && open)
                fill = new Color(0.22f, 0.12f, 0.02f, 0.98f);
            if (selected)
                fill = Hot;

            ui.disc.color = fill;
            ui.glow.gameObject.SetActive(open || selected || here || (n.kind == RoguelikeNodeKind.Boss && (open || done)));
            ui.glow.color = n.kind == RoguelikeNodeKind.Boss
                ? new Color(1f, 0.84f, 0.2f, selected ? 0.5f : 0.32f)
                : selected
                    ? new Color(Hot.r, Hot.g, Hot.b, 0.42f)
                    : open
                        ? new Color(Boom.r, Boom.g, Boom.b, 0.34f)
                        : new Color(Cube.r, Cube.g, Cube.b, 0.28f);
            ui.ring.gameObject.SetActive(selected);
            if (ui.trophy != null)
            {
                ui.trophy.gameObject.SetActive(true);
                bool lit = done || open || here;
                ui.trophy.color = lit
                    ? Color.white
                    : new Color(0.55f, 0.55f, 0.6f, 0.72f);
            }
            if (ui.label != null)
            {
                ui.label.gameObject.SetActive(n.kind != RoguelikeNodeKind.Boss);
                ui.label.text = NodeNumber(n);
                ui.label.color = selected ? Navy : done || open || here ? Ink : Locked;
            }
        }
    }

    public void PlaySectionCleared(int clearedId, System.Action onDone)
    {
        if (clearSeq != null && clearSeq.IsActive())
            clearSeq.Kill(false);
        clearSeq = null;

        if (clearedId < 0 || !TryGetNode(clearedId, out NodeUi node) || node.rt == null)
        {
            onDone?.Invoke();
            return;
        }

        int nextId = -1;
        RoguelikeNode cleared = RoguelikeMap.Get(clearedId);
        if (cleared != null && cleared.next != null && cleared.next.Count > 0)
            nextId = cleared.next[0];
        if (!DemoGate.IsRoguelikeNodeInDemo(nextId))
            nextId = -1;

        Chapter2SectionComplete.PlayClearSfx();
        node.rt.DOKill();
        if (node.glow != null) node.glow.DOKill();
        if (node.disc != null) node.disc.DOKill();
        if (node.ring != null)
        {
            node.ring.gameObject.SetActive(true);
            node.ring.DOKill();
        }

        Color hotGlow = new Color(Hot.r, Hot.g, Hot.b, 0.72f);
        Color doneFill = new Color(0.05f, 0.22f, 0.12f, 0.98f);
        Color doneGlow = new Color(Cube.r, Cube.g, Cube.b, 0.42f);

        clearSeq = DOTween.Sequence().SetUpdate(true).SetTarget(this);
        clearSeq.Append(node.rt.DOScale(1.32f, 0.22f).SetEase(Ease.OutBack));
        if (node.glow != null)
        {
            node.glow.gameObject.SetActive(true);
            clearSeq.Join(node.glow.DOColor(hotGlow, 0.22f));
        }
        if (node.ring != null)
            clearSeq.Join(node.ring.DOColor(new Color(Hot.r, Hot.g, Hot.b, 1f), 0.22f));
        clearSeq.AppendCallback(() =>
        {
            if (node.disc != null)
                node.disc.color = doneFill;
            if (node.glow != null)
            {
                node.glow.gameObject.SetActive(true);
                node.glow.color = doneGlow;
            }
            if (node.ring != null)
                node.ring.gameObject.SetActive(false);
            if (node.label != null)
                node.label.color = Ink;
            LightLinesFrom(clearedId);
        });
        clearSeq.Append(node.rt.DOScale(1f, 0.2f).SetEase(Ease.InOutQuad));
        clearSeq.AppendCallback(() => PulseNextNode(nextId));
        clearSeq.AppendInterval(0.55f);
        clearSeq.OnComplete(() =>
        {
            clearSeq = null;
            onDone?.Invoke();
        });
    }

    public void KillClearAnim()
    {
        if (clearSeq != null && clearSeq.IsActive())
            clearSeq.Kill(false);
        clearSeq = null;
    }

    void PulseNextNode(int nextId)
    {
        if (!TryGetNode(nextId, out NodeUi next) || next.rt == null)
            return;
        next.rt.DOKill();
        next.rt.localScale = Vector3.one * 0.52f;
        if (next.disc != null)
            next.disc.color = Hot;
        if (next.ring != null)
        {
            next.ring.gameObject.SetActive(true);
            next.ring.color = new Color(Hot.r, Hot.g, Hot.b, 0f);
            next.ring.DOKill();
            next.ring.DOColor(new Color(Hot.r, Hot.g, Hot.b, 0.95f), 0.28f).SetUpdate(true);
        }
        if (next.glow != null)
        {
            next.glow.gameObject.SetActive(true);
            next.glow.DOKill();
            next.glow.color = new Color(Hot.r, Hot.g, Hot.b, 0.08f);
            next.glow.DOColor(new Color(Hot.r, Hot.g, Hot.b, 0.5f), 0.28f).SetUpdate(true);
        }
        if (next.label != null)
            next.label.color = Navy;
        next.rt.DOScale(1.2f, 0.3f).SetEase(Ease.OutBack).SetUpdate(true)
            .OnComplete(() =>
            {
                if (next.rt != null)
                    next.rt.DOScale(1f, 0.16f).SetEase(Ease.InOutQuad).SetUpdate(true);
            });
    }

    void LightLinesFrom(int fromId)
    {
        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (line.img == null || line.from != fromId) continue;
            if (!DemoGate.IsRoguelikeNodeInDemo(line.to)) continue;
            line.img.DOKill();
            line.img.DOColor(LineColor(true), 0.28f).SetUpdate(true);
        }
    }

    void RefreshLineVisuals(bool tween)
    {
        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (line.img == null) continue;
            bool fromCleared = RoguelikeMap.IsCleared(line.from) || line.from == RoguelikeMap.CurrentId;
            bool lit = fromCleared || RoguelikeMap.IsReachable(line.to);
            Color c = LineColor(lit);
            line.img.DOKill();
            if (tween && lit)
                line.img.DOColor(c, 0.28f).SetUpdate(true);
            else
                line.img.color = c;
        }
    }

    bool TryGetNode(int id, out NodeUi ui)
    {
        for (int i = 0; i < nodeUis.Count; i++)
        {
            if (nodeUis[i].id == id)
            {
                ui = nodeUis[i];
                return true;
            }
        }
        ui = default;
        return false;
    }

    static string NodeNumber(RoguelikeNode n) => RoguelikeMap.LevelIdForNode(n.id).ToString();

    Image Img(Transform parent, string name, Sprite sp, Color c)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sp;
        img.color = c;
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        return img;
    }

    TextMeshProUGUI Tmp(Transform parent, string name, string text, float size, Color c)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = c;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = false;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 12f;
        tmp.fontSizeMax = size;
        var font = LocalizationManager.GetCurrentFont();
        if (font != null) tmp.font = font;
        return tmp;
    }

    Sprite GetCircle()
    {
        if (circle != null) return circle;
        int s = 64;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        float r = (s - 2) * 0.5f;
        Vector2 m = new Vector2((s - 1) * 0.5f, (s - 1) * 0.5f);
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y), m);
            float a = Mathf.Clamp01(r - d + 0.5f);
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        tex.Apply(false, false);
        circle = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        circle.name = "RogueCircle";
        return circle;
    }

    Sprite GetTrophy()
    {
        if (trophy != null) return trophy;
        trophy = Resources.Load<Sprite>("UI/rogue_champion");
        if (trophy == null)
        {
            var loaded = Resources.Load<Texture2D>("UI/rogue_champion");
            if (loaded != null)
            {
                trophy = Sprite.Create(loaded, new Rect(0, 0, loaded.width, loaded.height), new Vector2(0.5f, 0.5f), 100f);
                trophy.name = "RogueChampion";
            }
        }
        if (trophy != null) return trophy;
        int s = 64;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        float cx = (s - 1) * 0.5f;
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            float u = (x - cx) / s;
            float v = (y - 2f) / (s - 4f);
            float a = TrophyAlpha(u, v);
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        tex.Apply(false, false);
        trophy = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        trophy.name = "RogueTrophy";
        return trophy;
    }

    static float TrophyAlpha(float u, float v)
    {
        float a = 0f;
        // 底座
        a = Mathf.Max(a, Box(u, v, 0f, 0.10f, 0.22f, 0.055f, 0.012f));
        a = Mathf.Max(a, Box(u, v, 0f, 0.17f, 0.15f, 0.04f, 0.01f));
        // 柱
        a = Mathf.Max(a, Box(u, v, 0f, 0.32f, 0.055f, 0.13f, 0.012f));
        // 杯身
        a = Mathf.Max(a, Box(u, v, 0f, 0.62f, 0.20f, 0.18f, 0.04f));
        // 杯口
        a = Mathf.Max(a, Box(u, v, 0f, 0.82f, 0.23f, 0.05f, 0.02f));
        // 左右把手
        a = Mathf.Max(a, Handle(u, v, -0.22f));
        a = Mathf.Max(a, Handle(u, v, 0.22f));
        // 顶星
        a = Mathf.Max(a, Star(u, v, 0f, 0.93f, 0.07f));
        return Mathf.Clamp01(a);
    }

    static float Box(float u, float v, float cx, float cy, float hx, float hy, float round)
    {
        float dx = Mathf.Abs(u - cx) - hx + round;
        float dy = Mathf.Abs(v - cy) - hy + round;
        float d = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
            + Mathf.Min(Mathf.Max(dx, dy), 0f) - round;
        return Mathf.Clamp01(0.5f - d * 48f);
    }

    static float Handle(float u, float v, float side)
    {
        float hx = side;
        float hy = 0.62f;
        float d = Mathf.Abs(Mathf.Sqrt((u - hx) * (u - hx) + (v - hy) * (v - hy)) - 0.10f);
        bool inBand = v > 0.50f && v < 0.76f && Mathf.Abs(u) > 0.16f;
        if (!inBand) return 0f;
        return Mathf.Clamp01(1f - d / 0.028f);
    }

    static float Star(float u, float v, float cx, float cy, float r)
    {
        float dx = u - cx;
        float dy = v - cy;
        float d = Mathf.Sqrt(dx * dx + dy * dy);
        if (d > r) return 0f;
        float ang = Mathf.Atan2(dy, dx);
        float spike = Mathf.Abs(Mathf.Cos(ang * 2.5f));
        float rr = r * (0.42f + 0.58f * spike);
        return Mathf.Clamp01((rr - d) / (r * 0.35f));
    }

    static void ClearKids(RectTransform layer, List<LineUi> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].go != null)
            {
                list[i].go.transform.DOKill();
                Object.Destroy(list[i].go);
            }
        }
        list.Clear();
        if (layer == null) return;
        for (int i = layer.childCount - 1; i >= 0; i--)
            Object.Destroy(layer.GetChild(i).gameObject);
    }

    static void ClearKids(RectTransform layer, List<NodeUi> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].rt != null)
            {
                list[i].rt.DOKill();
                Object.Destroy(list[i].rt.gameObject);
            }
        }
        list.Clear();
        if (layer == null) return;
        for (int i = layer.childCount - 1; i >= 0; i--)
            Object.Destroy(layer.GetChild(i).gameObject);
    }
}
