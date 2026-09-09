using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 普通方块消除：从方块屏幕位置飞出 2D 分数，落到左上得分栏后才加分。
/// 金币块不计分，不走这里。
/// 数字用 TMP SDF Glow + 柔光晕，做出接近后处理 Bloom 的高亮。
/// </summary>
public class ScoreNumberBurstFx : MonoBehaviour
{
    const int MaxPoolSize = 72;
    const int PrewarmCount = 12;
    const int MaxCopiesPerBlock = 32;
    const float HoldSec = 0.12f;
    const float FlySec = 0.52f;
    const float Stagger = 0.035f;
    static readonly Color CoreColor = new Color(1f, 0.98f, 0.86f, 1f);
    static readonly Color HaloColor = new Color(1f, 0.78f, 0.28f, 0.32f);

    class FlyItem
    {
        public RectTransform root;
        public Image halo;
        public TextMeshProUGUI tmp;
        public Material glowMat;
        public int noteIndex;
    }

    static ScoreNumberBurstFx instance;
    static int s_flying;
    static System.Action s_onIdle;
    static Material s_glowMat;
    static Sprite s_haloSprite;

    struct PendingFly
    {
        public int amount;
        public Vector2 start;
        public Vector2 target;
        public Color color;
        public int noteIndex;
    }

    readonly Queue<FlyItem> free = new Queue<FlyItem>(MaxPoolSize);
    readonly HashSet<FlyItem> inFlight = new HashSet<FlyItem>();
    readonly Dictionary<FlyItem, int> credits = new Dictionary<FlyItem, int>();
    readonly List<FlyItem> all = new List<FlyItem>(MaxPoolSize);
    readonly Queue<PendingFly> pending = new Queue<PendingFly>(64);
    RectTransform layerRt;
    Canvas hudCanvas;
    AudioSource sfxSource;
    float lastPunchTime = -999f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("ScoreNumberBurstFx");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<ScoreNumberBurstFx>();
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;
    }

    void OnDestroy()
    {
        RecycleAll(credit: true);
        if (instance == this)
            instance = null;
    }

        /// <summary>按面值倍数从各方块飞分；金币块自动跳过。成功排程返回 true。</summary>
    public static bool PlayFromBlocks(IList<GameObject> blocks)
    {
        return PlayFromBlocks(blocks, null);
    }

    public static bool PlayFromBlocks(IList<GameObject> blocks, IList<int> scoresPerBlock)
    {
        if (blocks == null || blocks.Count == 0) return false;
        var pts = new List<Vector3>(blocks.Count);
        var amounts = new List<int>(blocks.Count);
        var colors = new List<Color>(blocks.Count);
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            int amount = 0;
            if (scoresPerBlock != null && i < scoresPerBlock.Count)
                amount = scoresPerBlock[i];
            else
                amount = GameUtils.GetBlockClearScore(b);
            if (amount <= 0) continue;
            int copies = Mathf.Min(MaxCopiesPerBlock, GameUtils.GetClearValueMultiplier(b));
            int start = amounts.Count;
            GameUtils.SplitAmountByCopies(amount, copies, amounts);
            Vector3 center = GoldLaneRound.VisualCenter(b.transform.position);
            Color color = ResolveBlockFlyColor(b);
            for (int k = start; k < amounts.Count; k++)
            {
                pts.Add(center);
                colors.Add(color);
            }
        }
        return PlayFromWorldPoints(pts, amounts, colors);
    }

    static bool PlayFromWorldPoints(IList<Vector3> worldPoints, IList<int> amounts, IList<Color> colors)
    {
        if (worldPoints == null || worldPoints.Count == 0) return false;
        if (instance == null) Bootstrap();
        return instance.Burst(worldPoints, amounts, colors);
    }

    static Color ResolveBlockFlyColor(GameObject block)
    {
        Color c = Color.white;
        if (block != null)
            c = GameUtils.GetBlockVisualColor(block.transform);
        c.a = 1f;
        float h, s, v;
        Color.RGBToHSV(c, out h, out s, out v);
        if (v < 0.18f && s < 0.12f)
            return CoreColor;
        v = Mathf.Clamp01(Mathf.Max(v * 1.28f + 0.18f, 0.82f));
        s = Mathf.Clamp01(s * 0.82f);
        return Color.HSVToRGB(h, s, v);
    }

    public static bool IsBusy => !IsIdle();

    /// <summary>当前飞分全部落到得分栏后再回调；没有在飞则立刻执行。</summary>
    public static void WaitUntilIdle(System.Action done)
    {
        if (done == null) return;
        if (IsIdle())
        {
            done();
            return;
        }
        s_onIdle += done;
    }

    bool Burst(IList<Vector3> worldPoints, IList<int> amounts, IList<Color> colors)
    {
        if (!EnsureLayer())
        {
            Debug.LogWarning("[ScoreNumberBurstFx] 找不到得分栏 Canvas，无法飞分");
            return false;
        }

        Camera worldCam = Camera.main;
        if (worldCam == null)
            worldCam = Object.FindObjectOfType<Camera>();
        if (worldCam == null) return false;

        RectTransform box = LevelScorePanel.TryGetScoreBoxRect()
            ?? LevelScorePanel.GetBlockGoalBoxRect();
        Text label = LevelScorePanel.TryGetScoreLabel();
        RectTransform dest = label != null ? label.rectTransform : box;
        if (!TryHudLocal(dest, out Vector2 target))
            return false;

        int scheduled = 0;
        int origins = 0;
        for (int i = 0; i < worldPoints.Count; i++)
        {
            int amount = 1;
            if (amounts != null && i < amounts.Count)
                amount = amounts[i];
            if (amount <= 0) continue;

            Vector3 world = worldPoints[i];
            world.y += 0.22f;
            if (!TryWorldToHud(world, worldCam, out Vector2 start))
                continue;

            float delay = origins * Stagger;
            Color color = CoreColor;
            if (colors != null && i < colors.Count)
                color = colors[i];
            int note = MitBitSfxRuntime.NextHudFlyNote();
            if (!FlyOne(amount, start, target, delay, color, note))
            {
                pending.Enqueue(new PendingFly
                {
                    amount = amount,
                    start = start,
                    target = target,
                    color = color,
                    noteIndex = note
                });
            }
            scheduled++;
            origins++;
        }

        if (scheduled <= 0)
            return false;
        DrainPending();
        if (s_flying == 0 && pending.Count > 0)
        {
            int leftover = 0;
            while (pending.Count > 0)
                leftover += pending.Dequeue().amount;
            if (leftover > 0 && Score2Manager.Instance != null)
            {
                MitBitSfxRuntime.PlayScoreHudLand();
                Score2Manager.Instance.AddScore(leftover);
            }
            NotifyIdleIfDone();
            return leftover > 0;
        }
        return true;
    }

    bool FlyOne(int amount, Vector2 start, Vector2 target, float delay, Color color, int noteIndex)
    {
        FlyItem item = Rent();
        if (item == null || item.root == null)
            return false;

        item.tmp.text = "+" + amount;
        item.tmp.fontSize = 20f;
        item.tmp.maskable = false;
        item.tmp.overflowMode = TextOverflowModes.Overflow;
        item.root.sizeDelta = new Vector2(160f, 96f);
        item.halo.rectTransform.sizeDelta = new Vector2(72f, 72f);
        ApplyFlyTint(item, color);
        item.halo.rectTransform.localScale = Vector3.one * 0.9f;

        RectTransform rt = item.root;
        rt.SetAsLastSibling();
        rt.anchoredPosition = start;
        rt.localRotation = Quaternion.identity;
        rt.localScale = Vector3.zero;
        item.root.gameObject.SetActive(true);
        inFlight.Add(item);
        credits[item] = amount;
        item.noteIndex = noteIndex;
        s_flying++;

        float fly = FlySec + Random.Range(-0.01f, 0.01f);

        Sequence seq = DOTween.Sequence().SetUpdate(true).SetId(FlyTweenId(rt)).SetTarget(rt);
        if (delay > 0.001f)
            seq.AppendInterval(delay);
        seq.Append(rt.DOScale(1.22f, 0.12f).SetEase(Ease.OutBack));
        seq.Join(item.halo.rectTransform.DOScale(1.08f, 0.12f).SetEase(Ease.OutCubic));
        seq.Join(item.halo.DOFade(0.42f, 0.12f).SetEase(Ease.OutQuad));
        seq.AppendInterval(HoldSec);
        seq.Append(rt.DOAnchorPos(target, fly).SetEase(Ease.InCubic));
        seq.Join(rt.DOScale(0.58f, fly).SetEase(Ease.InQuad));
        seq.Join(item.halo.DOFade(0.12f, fly).SetEase(Ease.InQuad));
        seq.OnComplete(() => FinishFly(item, credit: true));
        seq.OnKill(() => FinishFly(item, credit: true));
        return true;
    }

    static void ApplyFlyTint(FlyItem item, Color color)
    {
        if (item == null) return;
        color.a = 1f;
        if (color.maxColorComponent < 0.04f)
            color = CoreColor;

        item.tmp.color = Color.Lerp(color, Color.white, 0.22f);
        item.tmp.faceColor = new Color(color.r * 1.85f, color.g * 1.85f, color.b * 1.85f, 1f);

        Material mat = item.glowMat;
        if (mat != null)
        {
            ApplyGlowShape(mat);
            Color hdr = new Color(color.r * 2.1f, color.g * 2.1f, color.b * 2.1f, 1f);
            if (mat.HasProperty(ShaderUtilities.ID_FaceColor))
                mat.SetColor(ShaderUtilities.ID_FaceColor, hdr);
            if (mat.HasProperty(ShaderUtilities.ID_GlowColor))
                mat.SetColor(ShaderUtilities.ID_GlowColor, new Color(color.r * 1.8f, color.g * 1.8f, color.b * 1.8f, 0.95f));
            if (mat.HasProperty(ShaderUtilities.ID_OutlineColor))
                mat.SetColor(ShaderUtilities.ID_OutlineColor, new Color(color.r * 1.4f, color.g * 1.4f, color.b * 1.4f, 0.28f));
        }

        item.halo.color = new Color(color.r, color.g, color.b, 0.5f);
    }

    static void ApplyGlowShape(Material mat)
    {
        if (mat == null) return;
        mat.EnableKeyword("GLOW_ON");
        mat.DisableKeyword("UNDERLAY_ON");
        if (mat.HasProperty("_ScaleRatioB"))
            mat.SetFloat("_ScaleRatioB", 1f);
        if (mat.HasProperty(ShaderUtilities.ID_GlowPower))
            mat.SetFloat(ShaderUtilities.ID_GlowPower, 0.32f);
        if (mat.HasProperty(ShaderUtilities.ID_GlowOuter))
            mat.SetFloat(ShaderUtilities.ID_GlowOuter, 0.82f);
        if (mat.HasProperty(ShaderUtilities.ID_GlowInner))
            mat.SetFloat(ShaderUtilities.ID_GlowInner, 0.22f);
        if (mat.HasProperty(ShaderUtilities.ID_GlowOffset))
            mat.SetFloat(ShaderUtilities.ID_GlowOffset, 0.22f);
    }

    static string FlyTweenId(RectTransform rt)
    {
        return "ScoreNumberFly_" + rt.GetInstanceID();
    }

    void FinishFly(FlyItem item, bool credit)
    {
        if (item == null || !inFlight.Remove(item))
            return;
        int amount = 0;
        if (credits.TryGetValue(item, out int stored))
        {
            amount = stored;
            credits.Remove(item);
        }
        if (credit && amount > 0)
        {
            PunchScoreHud();
            PlayLandSfx(item.noteIndex);
            if (Score2Manager.Instance != null)
                Score2Manager.Instance.AddScore(amount);
        }
        ReturnToPool(item);
        s_flying = Mathf.Max(0, s_flying - 1);
        DrainPending();
        NotifyIdleIfDone();
    }

    static bool IsIdle()
    {
        if (s_flying > 0) return false;
        return instance == null || instance.pending.Count == 0;
    }

    void DrainPending()
    {
        while (pending.Count > 0)
        {
            PendingFly next = pending.Peek();
            if (!FlyOne(next.amount, next.start, next.target, 0f, next.color, next.noteIndex))
                break;
            pending.Dequeue();
        }
    }

    void NotifyIdleIfDone()
    {
        if (!IsIdle())
            return;
        System.Action cb = s_onIdle;
        s_onIdle = null;
        cb?.Invoke();
    }

    void PunchScoreHud()
    {
        if (Time.unscaledTime - lastPunchTime < 0.04f)
            return;
        lastPunchTime = Time.unscaledTime;
        RectTransform box = LevelScorePanel.TryGetScoreBoxRect();
        if (box == null) return;
        box.DOKill(false);
        box.localScale = Vector3.one;
        box.DOPunchScale(Vector3.one * 0.12f, 0.14f, 5, 0.5f).SetUpdate(true);
    }

    bool TryWorldToHud(Vector3 world, Camera worldCam, out Vector2 local)
    {
        local = Vector2.zero;
        Vector3 screen = worldCam.WorldToScreenPoint(world);
        if (screen.z < 0f)
            screen.z = 0.1f;
        Camera uiCam = UiCamera();
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(layerRt, screen, uiCam, out local);
    }

    bool TryHudLocal(RectTransform target, out Vector2 local)
    {
        local = Vector2.zero;
        if (target == null) return false;
        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners);
        Vector3 mid = (corners[0] + corners[2]) * 0.5f;
        Camera uiCam = UiCamera();
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(uiCam, mid);
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(layerRt, screen, uiCam, out local);
    }

    Camera UiCamera()
    {
        if (hudCanvas == null) return null;
        if (hudCanvas.renderMode == RenderMode.ScreenSpaceOverlay) return null;
        return hudCanvas.worldCamera != null ? hudCanvas.worldCamera : Camera.main;
    }

    bool EnsureLayer()
    {
        LevelScorePanel.EnsureVisible();
        RectTransform score = LevelScorePanel.TryGetScoreBoxRect();
        if (score == null)
            return false;

        Canvas canvas = score.GetComponentInParent<Canvas>();
        if (canvas == null)
            return false;

        if (layerRt != null && hudCanvas == canvas && layerRt.gameObject != null)
        {
            Prewarm();
            return true;
        }

        RecycleAll(credit: true);
        hudCanvas = canvas;
        Transform existing = canvas.transform.Find("ScoreNumberFlyLayer");
        if (existing != null)
            layerRt = existing as RectTransform;
        else
        {
            var go = new GameObject("ScoreNumberFlyLayer", typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(canvas.transform, false);
            layerRt = go.GetComponent<RectTransform>();
            layerRt.anchorMin = Vector2.zero;
            layerRt.anchorMax = Vector2.one;
            layerRt.offsetMin = Vector2.zero;
            layerRt.offsetMax = Vector2.zero;
            var sub = go.GetComponent<Canvas>();
            sub.overrideSorting = true;
            sub.sortingOrder = canvas.sortingOrder + 22;
        }

        ReparentPooledToLayer();
        Prewarm();
        return layerRt != null;
    }

    void ReparentPooledToLayer()
    {
        if (layerRt == null) return;
        for (int i = 0; i < all.Count; i++)
        {
            FlyItem item = all[i];
            if (item == null || item.root == null) continue;
            item.root.SetParent(layerRt, false);
        }
    }

    void Prewarm()
    {
        if (layerRt == null) return;
        int want = Mathf.Min(PrewarmCount, MaxPoolSize);
        while (all.Count < want)
        {
            FlyItem item = CreateItem();
            if (item == null) break;
            free.Enqueue(item);
        }
    }

    FlyItem Rent()
    {
        while (free.Count > 0)
        {
            FlyItem item = free.Dequeue();
            if (item != null && item.root != null && item.tmp != null)
                return item;
        }
        if (all.Count >= MaxPoolSize)
            return null;
        return CreateItem();
    }

    void ReturnToPool(FlyItem item)
    {
        if (item == null || item.root == null) return;
        RectTransform rt = item.root;
        DOTween.Kill(FlyTweenId(rt));
        DOTween.Kill(rt, false);
        if (item.halo != null)
        {
            DOTween.Kill(item.halo, false);
            DOTween.Kill(item.halo.rectTransform, false);
            item.halo.color = HaloColor;
            item.halo.rectTransform.localScale = Vector3.one;
        }
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        item.root.gameObject.SetActive(false);
        if (layerRt != null)
            rt.SetParent(layerRt, false);
        if (!free.Contains(item))
            free.Enqueue(item);
    }

    void RecycleAll(bool credit)
    {
        int leftover = 0;
        while (pending.Count > 0)
            leftover += pending.Dequeue().amount;
        if (inFlight.Count > 0)
        {
            var flying = new List<FlyItem>(inFlight);
            inFlight.Clear();
            for (int i = 0; i < flying.Count; i++)
            {
                FlyItem item = flying[i];
                if (item == null) continue;
                if (credits.TryGetValue(item, out int amt))
                    leftover += amt;
                credits.Remove(item);
                ReturnToPool(item);
            }
            s_flying = Mathf.Max(0, s_flying - flying.Count);
        }
        if (credit && leftover > 0 && Score2Manager.Instance != null)
        {
            MitBitSfxRuntime.PlayScoreHudLand();
            Score2Manager.Instance.AddScore(leftover);
        }
        NotifyIdleIfDone();

        for (int i = all.Count - 1; i >= 0; i--)
        {
            FlyItem item = all[i];
            if (item == null || item.root == null)
                all.RemoveAt(i);
        }
        free.Clear();
        for (int i = 0; i < all.Count; i++)
        {
            FlyItem item = all[i];
            if (item == null || item.root == null) continue;
            item.root.gameObject.SetActive(false);
            free.Enqueue(item);
        }
    }

    FlyItem CreateItem()
    {
        if (layerRt == null || all.Count >= MaxPoolSize)
            return null;

        var go = new GameObject("FlyScore", typeof(RectTransform));
        go.transform.SetParent(layerRt, false);
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(160f, 96f);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);

        var haloGo = new GameObject("Halo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        haloGo.transform.SetParent(rt, false);
        var haloRt = haloGo.GetComponent<RectTransform>();
        haloRt.anchorMin = new Vector2(0.5f, 0.5f);
        haloRt.anchorMax = new Vector2(0.5f, 0.5f);
        haloRt.pivot = new Vector2(0.5f, 0.5f);
        haloRt.sizeDelta = new Vector2(72f, 72f);
        var halo = haloGo.GetComponent<Image>();
        halo.sprite = GetHaloSprite();
        halo.color = HaloColor;
        halo.raycastTarget = false;
        halo.preserveAspect = true;

        var textGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(rt, false);
        var textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        var tmp = textGo.GetComponent<TextMeshProUGUI>();
        UiNumberFont.Apply(tmp);
        tmp.fontSize = 20f;
        tmp.fontStyle = FontStyles.Normal;
        tmp.characterSpacing = 2f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableWordWrapping = false;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.richText = false;
        tmp.raycastTarget = false;
        tmp.extraPadding = true;
        tmp.maskable = false;
        tmp.outlineWidth = 0f;
        tmp.color = CoreColor;
        Material glow = GetGlowMaterial(tmp);
        if (glow != null)
        {
            var inst = new Material(glow);
            inst.name = "ScoreFlyGlowInst";
            ApplyGlowShape(inst);
            tmp.fontMaterial = inst;
            go.SetActive(false);
            var item = new FlyItem { root = rt, halo = halo, tmp = tmp, glowMat = inst };
            all.Add(item);
            return item;
        }

        go.SetActive(false);
        var plain = new FlyItem { root = rt, halo = halo, tmp = tmp };
        all.Add(plain);
        return plain;
    }

    static Material GetGlowMaterial(TMP_Text tmp)
    {
        if (s_glowMat != null)
            return s_glowMat;
        if (tmp == null || tmp.fontSharedMaterial == null)
            return null;

        s_glowMat = new Material(tmp.fontSharedMaterial);
        s_glowMat.name = "ScoreFlyBloomGlow";
        if (s_glowMat.shader != null && s_glowMat.shader.name.IndexOf("Mobile", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            Shader sdf = Shader.Find("TextMeshPro/Distance Field");
            if (sdf != null)
                s_glowMat.shader = sdf;
        }
        ApplyGlowShape(s_glowMat);

        if (s_glowMat.HasProperty(ShaderUtilities.ID_FaceColor))
            s_glowMat.SetColor(ShaderUtilities.ID_FaceColor, new Color(1.4f, 1.4f, 1.4f, 1f));
        if (s_glowMat.HasProperty(ShaderUtilities.ID_FaceDilate))
            s_glowMat.SetFloat(ShaderUtilities.ID_FaceDilate, -0.34f);
        if (s_glowMat.HasProperty("_WeightNormal"))
            s_glowMat.SetFloat("_WeightNormal", -0.45f);
        if (s_glowMat.HasProperty("_WeightBold"))
            s_glowMat.SetFloat("_WeightBold", -0.28f);

        if (s_glowMat.HasProperty(ShaderUtilities.ID_OutlineColor))
            s_glowMat.SetColor(ShaderUtilities.ID_OutlineColor, new Color(1f, 1f, 1f, 0.18f));
        if (s_glowMat.HasProperty(ShaderUtilities.ID_OutlineWidth))
            s_glowMat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0f);
        if (s_glowMat.HasProperty(ShaderUtilities.ID_OutlineSoftness))
            s_glowMat.SetFloat(ShaderUtilities.ID_OutlineSoftness, 0.12f);

        if (s_glowMat.HasProperty(ShaderUtilities.ID_GlowColor))
            s_glowMat.SetColor(ShaderUtilities.ID_GlowColor, new Color(1f, 1f, 1f, 0.95f));
        ApplyGlowShape(s_glowMat);

        return s_glowMat;
    }

    static Sprite GetHaloSprite()
    {
        if (s_haloSprite != null)
            return s_haloSprite;

        const int size = 96;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "ScoreFlyHalo",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        float r = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);
                a = Mathf.Pow(a, 2.6f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply(true, true);
        s_haloSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        s_haloSprite.name = "ScoreFlyHalo";
        return s_haloSprite;
    }

    void PlayLandSfx(int _)
    {
        MitBitSfxRuntime.PlayScoreHudLand(0.46f);
    }
}
