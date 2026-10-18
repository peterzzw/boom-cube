using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 普通方块消除：从方块屏幕位置飞出 2D 分数，落到左上得分栏后才加分。
/// 金币块不计分，不走这里。
/// 消除当下一起飞出到弧顶，再按原错开时间飞向得分栏，不原地弹出。
/// 数字用 TMP SDF Glow + 柔光晕，做出接近后处理 Bloom 的高亮。
/// </summary>
public class ScoreNumberBurstFx : MonoBehaviour
{
    const int MaxPoolSize = 72;
    const int PrewarmCount = 12;
    const int MaxCopiesPerBlock = 32;
    const int BigBatchMinBlocks = 40;
    const float HopSec = 0.62f;
    const float BigFlySideSec = 0.5f;
    const float BigStaySec = 0.5f;
    const float BigPopUpSec = 0.124f;
    const float BigPopBackSec = 0.076f;
    const float BigFlyHudSec = 0.48f;
    const float BankPop = 0.06f;
    const float BankFade = 0.22f;
    const float Stagger = 0.035f;
    static readonly Color BigPurple = new Color(0.34f, 0.08f, 0.58f, 1f);
    static readonly Color BigOutline = new Color(0.96f, 0.92f, 1f, 1f);
    static readonly Color CoreColor = new Color(1f, 0.98f, 0.86f, 1f);
    static readonly Color HaloColor = new Color(1f, 0.78f, 0.28f, 0.32f);
    static readonly Color ScoreWhite = new Color(1f, 1f, 1f, 1f);
    static readonly Color ScoreGreen = new Color(0.22f, 0.95f, 0.42f, 1f);
    static readonly Color ScorePurple = new Color(0.72f, 0.28f, 1f, 1f);

    class FlyItem
    {
        public RectTransform root;
        public Image halo;
        public TextMeshProUGUI tmp;
        public Material glowMat;
        public int noteIndex;
        public bool credited;
        public bool bigTotal;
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

    public static bool IsBigBatch(IList<GameObject> blocks)
    {
        if (blocks == null) return false;
        int n = 0;
        for (int i = 0; i < blocks.Count; i++)
        {
            if (blocks[i] != null)
                n++;
        }
        return n >= BigBatchMinBlocks;
    }

    public static bool PlayFromBlocks(IList<GameObject> blocks, IList<int> scoresPerBlock)
    {
        if (blocks == null || blocks.Count == 0) return false;
        var pts = new List<Vector3>(blocks.Count);
        var amounts = new List<int>(blocks.Count);
        int blockN = 0;
        int total = 0;
        Vector3 sum = Vector3.zero;
        int scored = 0;
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            blockN++;
            int amount = 0;
            if (scoresPerBlock != null && i < scoresPerBlock.Count)
                amount = scoresPerBlock[i];
            else
                amount = GameUtils.GetBlockClearScore(b);
            if (amount <= 0) continue;
            total += amount;
            Vector3 center = GoldLaneRound.VisualCenter(b.transform.position);
            sum += center;
            scored++;
            int copies = Mathf.Min(MaxCopiesPerBlock, GameUtils.GetClearValueMultiplier(b));
            int start = amounts.Count;
            GameUtils.SplitAmountByCopies(amount, copies, amounts);
            for (int k = start; k < amounts.Count; k++)
                pts.Add(center);
        }
        if (blockN >= BigBatchMinBlocks && total > 0 && scored > 0)
            return PlayBigTotal(sum / scored, total);
        return PlayFromWorldPoints(pts, amounts);
    }

    static bool PlayBigTotal(Vector3 world, int total)
    {
        if (total <= 0) return false;
        if (instance == null) Bootstrap();
        var pts = new List<Vector3>(1) { world };
        var amounts = new List<int>(1) { total };
        return instance.Burst(pts, amounts, bigTotal: true);
    }

    static bool PlayFromWorldPoints(IList<Vector3> worldPoints, IList<int> amounts)
    {
        if (worldPoints == null || worldPoints.Count == 0) return false;
        if (instance == null) Bootstrap();
        return instance.Burst(worldPoints, amounts, bigTotal: false);
    }

    public static bool IsBusy => !IsIdle();

    static bool worldPaused;

    public static void PauseWorld()
    {
        worldPaused = true;
        if (instance == null)
            return;
        foreach (FlyItem item in instance.inFlight)
        {
            if (item != null && item.root != null)
                DOTween.Pause(item.root);
        }
    }

    public static void ResumeWorld()
    {
        worldPaused = false;
        if (instance == null)
            return;
        foreach (FlyItem item in instance.inFlight)
        {
            if (item != null && item.root != null)
                DOTween.Play(item.root);
        }
    }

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

    bool Burst(IList<Vector3> worldPoints, IList<int> amounts, bool bigTotal)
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
            int note = MitBitSfxRuntime.NextHudFlyNote();
            if (!FlyOne(amount, start, target, delay, note, bigTotal))
            {
                pending.Enqueue(new PendingFly
                {
                    amount = amount,
                    start = start,
                    target = target,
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

    bool FlyOne(int amount, Vector2 start, Vector2 target, float delay, int noteIndex, bool bigTotal)
    {
        FlyItem item = Rent();
        if (item == null || item.root == null)
            return false;

        item.tmp.text = "+" + amount;
        item.tmp.fontStyle = bigTotal ? FontStyles.Bold : FontStyles.Normal;
        float fontSize = bigTotal ? 52f : FontSizeForAmount(amount);
        item.tmp.fontSize = fontSize;
        item.tmp.maskable = false;
        item.tmp.overflowMode = TextOverflowModes.Overflow;
        item.root.sizeDelta = new Vector2(
            Mathf.Max(bigTotal ? 220f : 160f, fontSize * (bigTotal ? 6.4f : 8.2f)),
            Mathf.Max(bigTotal ? 88f : 96f, fontSize * (bigTotal ? 2.2f : 4.6f)));
        item.halo.rectTransform.sizeDelta = Vector2.one * (fontSize * 3.4f);
        if (item.halo != null)
            item.halo.enabled = !bigTotal;
        ApplyFlyTint(item, bigTotal ? BigPurple : ColorForAmount(amount), bigTotal);
        item.halo.rectTransform.localScale = Vector3.one;
        item.credited = false;
        item.bigTotal = bigTotal;

        RectTransform rt = item.root;
        rt.SetAsLastSibling();
        rt.anchoredPosition = start;
        rt.localRotation = Quaternion.identity;
        rt.localScale = Vector3.one;
        item.root.gameObject.SetActive(true);
        inFlight.Add(item);
        credits[item] = amount;
        item.noteIndex = noteIndex;
        s_flying++;

        Sequence seq = DOTween.Sequence().SetUpdate(true).SetId(FlyTweenId(rt)).SetTarget(rt);
        if (bigTotal)
        {
            Vector2 side = LeftCenterLocal();
            seq.Append(rt.DOAnchorPos(side, BigFlySideSec).SetEase(Ease.OutCubic));
            seq.AppendInterval(BigStaySec);
            seq.AppendCallback(() => MitBitSfxRuntime.PlayBigClearScore(1f));
            seq.Append(rt.DOScale(1.52f, BigPopUpSec).SetEase(Ease.OutBack));
            seq.Append(rt.DOScale(1.16f, BigPopBackSec).SetEase(Ease.InCubic));
            seq.Append(rt.DOAnchorPos(target, BigFlyHudSec).SetEase(Ease.InCubic));
            seq.Join(rt.DOScale(0.22f, BigFlyHudSec).SetEase(Ease.InCubic));
            seq.AppendCallback(() => CreditIfNeeded(item));
            seq.Append(rt.DOScale(0.12f, 0.08f).SetEase(Ease.InQuad));
            if (item.halo != null)
                seq.Join(item.halo.DOFade(0f, 0.08f));
        }
        else
        {
            Vector2 mid = ArcMid(start, target, 0.18f);
            seq.Append(rt.DOAnchorPos(mid, HopSec * 0.42f).SetEase(Ease.OutCubic));
            if (delay > 0.001f)
                seq.AppendInterval(delay);
            seq.Append(rt.DOAnchorPos(target, HopSec * 0.58f).SetEase(Ease.InCubic));
            seq.Join(rt.DOScale(0.88f, HopSec * 0.58f).SetEase(Ease.InQuad));
            seq.AppendCallback(() => CreditIfNeeded(item));
            seq.Append(rt.DOScale(1.08f, BankPop).SetEase(Ease.OutQuad));
            seq.Append(rt.DOScale(0.18f, BankFade).SetEase(Ease.InBack));
            if (item.halo != null)
                seq.Join(item.halo.DOFade(0f, BankFade));
        }
        seq.OnComplete(() => FinishFly(item, credit: true));
        seq.OnKill(() => FinishFly(item, credit: true));
        if (worldPaused)
            seq.Pause();
        return true;
    }

    static Vector2 ArcMid(Vector2 from, Vector2 to, float bulge)
    {
        Vector2 delta = to - from;
        Vector2 mid = Vector2.Lerp(from, to, 0.46f);
        Vector2 perp = new Vector2(-delta.y, delta.x);
        if (perp.sqrMagnitude < 0.001f)
            perp = Vector2.up;
        perp.Normalize();
        if (perp.y < 0f)
            perp = -perp;
        float mag = Mathf.Clamp(delta.magnitude * bulge, 40f, 130f);
        return mid + perp * mag;
    }

    /// <summary>飞分：1 白；2–4 绿；≥5 紫。</summary>
    static Color ColorForAmount(int amount)
    {
        if (amount <= 1) return ScoreWhite;
        if (amount <= 4) return ScoreGreen;
        return ScorePurple;
    }

    /// <summary>分数越大字号越大：+1≈18，+4≈32，+5 起紫色并继续加大，约 48 封顶。</summary>
    static float FontSizeForAmount(int amount)
    {
        amount = Mathf.Max(1, amount);
        if (amount <= 1)
            return 18f;
        if (amount <= 4)
            return 20f + amount * 3f;
        return Mathf.Lerp(34f, 48f, Mathf.InverseLerp(5f, 16f, amount));
    }

    static void ApplyFlyTint(FlyItem item, Color color, bool bigTotal = false)
    {
        if (item == null) return;
        color.a = 1f;
        if (color.maxColorComponent < 0.04f)
            color = ScoreWhite;

        item.tmp.color = color;
        item.tmp.faceColor = color;

        Material mat = item.glowMat;
        if (mat != null)
        {
            ApplyGlowShape(mat, bigTotal);
            float boost = bigTotal ? 1f : 1.25f;
            Color hdr = new Color(color.r * boost, color.g * boost, color.b * boost, 1f);
            if (mat.HasProperty(ShaderUtilities.ID_FaceColor))
                mat.SetColor(ShaderUtilities.ID_FaceColor, hdr);
            if (mat.HasProperty(ShaderUtilities.ID_GlowColor))
                mat.SetColor(ShaderUtilities.ID_GlowColor, bigTotal
                    ? new Color(0f, 0f, 0f, 0f)
                    : new Color(color.r, color.g, color.b, 0.92f));
            if (mat.HasProperty(ShaderUtilities.ID_OutlineColor))
                mat.SetColor(ShaderUtilities.ID_OutlineColor, bigTotal
                    ? BigOutline
                    : new Color(color.r * 0.75f, color.g * 0.75f, color.b * 0.75f, 0.3f));
            if (mat.HasProperty(ShaderUtilities.ID_OutlineWidth))
                mat.SetFloat(ShaderUtilities.ID_OutlineWidth, bigTotal ? 0.26f : 0f);
            if (mat.HasProperty(ShaderUtilities.ID_OutlineSoftness))
                mat.SetFloat(ShaderUtilities.ID_OutlineSoftness, bigTotal ? 0f : 0.12f);
        }

        if (item.halo != null)
            item.halo.color = new Color(color.r, color.g, color.b, bigTotal ? 0f : 0.48f);
    }

    static void ApplyGlowShape(Material mat, bool bigTotal = false)
    {
        if (mat == null) return;
        if (bigTotal)
        {
            mat.DisableKeyword("GLOW_ON");
            mat.EnableKeyword("OUTLINE_ON");
        }
        else
        {
            mat.EnableKeyword("GLOW_ON");
            mat.DisableKeyword("OUTLINE_ON");
        }
        mat.DisableKeyword("UNDERLAY_ON");
        if (mat.HasProperty("_ScaleRatioB"))
            mat.SetFloat("_ScaleRatioB", 1f);
        if (mat.HasProperty(ShaderUtilities.ID_GlowPower))
            mat.SetFloat(ShaderUtilities.ID_GlowPower, bigTotal ? 0f : 0.28f);
        if (mat.HasProperty(ShaderUtilities.ID_GlowOuter))
            mat.SetFloat(ShaderUtilities.ID_GlowOuter, bigTotal ? 0f : 0.48f);
        if (mat.HasProperty(ShaderUtilities.ID_GlowInner))
            mat.SetFloat(ShaderUtilities.ID_GlowInner, bigTotal ? 0f : 0.18f);
        if (mat.HasProperty(ShaderUtilities.ID_GlowOffset))
            mat.SetFloat(ShaderUtilities.ID_GlowOffset, bigTotal ? 0f : 0.12f);
    }

    static string FlyTweenId(RectTransform rt)
    {
        return "ScoreNumberFly_" + rt.GetInstanceID();
    }

    void FinishFly(FlyItem item, bool credit)
    {
        if (item == null || !inFlight.Remove(item))
            return;
        if (credit)
            CreditIfNeeded(item);
        credits.Remove(item);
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
            if (!FlyOne(next.amount, next.start, next.target, 0f, next.noteIndex, false))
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

    void PunchScoreHud(bool bigTotal = false)
    {
        if (Time.unscaledTime - lastPunchTime < 0.04f)
            return;
        lastPunchTime = Time.unscaledTime;
        RectTransform box = LevelScorePanel.TryGetScoreBoxRect();
        if (box == null) return;
        box.DOKill(false);
        box.localScale = Vector3.one;
        float punch = bigTotal ? 0.42f : 0.22f;
        box.DOPunchScale(Vector3.one * punch, bigTotal ? 0.38f : 0.24f, 8, 0.5f).SetUpdate(true);
    }

    void CreditIfNeeded(FlyItem item)
    {
        if (item == null || item.credited)
            return;
        int amount = 0;
        if (credits.TryGetValue(item, out int stored))
            amount = stored;
        if (amount <= 0)
        {
            item.credited = true;
            return;
        }
        item.credited = true;
        PunchScoreHud(item.bigTotal);
        PlayLandSfx(amount, item.bigTotal);
        if (Score2Manager.Instance != null)
            Score2Manager.Instance.AddScore(amount);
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

    Vector2 LeftCenterLocal()
    {
        Vector2 screen = new Vector2(Screen.width * 0.18f, Screen.height * 0.5f);
        Camera uiCam = UiCamera();
        if (layerRt != null
            && RectTransformUtility.ScreenPointToLocalPointInRectangle(layerRt, screen, uiCam, out Vector2 local))
            return local;
        return new Vector2(layerRt != null ? -layerRt.rect.width * 0.32f : -420f, 0f);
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
            item.halo.enabled = true;
            item.halo.color = HaloColor;
            item.halo.rectTransform.localScale = Vector3.one;
        }
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        item.credited = false;
        item.bigTotal = false;
        item.tmp.fontStyle = FontStyles.Normal;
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
        Shader sdf = PlayerShaderUtil.GetTmpSdf();
        if (sdf == null)
            sdf = Shader.Find("TextMeshPro/Distance Field");
        if (sdf != null)
            s_glowMat.shader = sdf;
        ApplyGlowShape(s_glowMat);

        if (s_glowMat.HasProperty(ShaderUtilities.ID_FaceColor))
            s_glowMat.SetColor(ShaderUtilities.ID_FaceColor, new Color(1.25f, 1.25f, 1.25f, 1f));
        if (s_glowMat.HasProperty(ShaderUtilities.ID_FaceDilate))
            s_glowMat.SetFloat(ShaderUtilities.ID_FaceDilate, -0.08f);
        if (s_glowMat.HasProperty("_WeightNormal"))
            s_glowMat.SetFloat("_WeightNormal", 0.05f);
        if (s_glowMat.HasProperty("_WeightBold"))
            s_glowMat.SetFloat("_WeightBold", 0.2f);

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

    void PlayLandSfx(int amount, bool bigTotal = false)
    {
        if (bigTotal)
            MitBitSfxRuntime.PlayScoreHudLand(1f);
        else
            MitBitSfxRuntime.PlayScoreHudLand();
    }
}
