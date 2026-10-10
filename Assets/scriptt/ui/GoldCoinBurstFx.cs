using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 金币方块消除：王者式喷泉爆开，再吸入左下金币栏；每到一枚 +1 并响叮。
/// 飞币走固定上限对象池，回收复用，避免每次爆炸 new 造成泄漏。
/// </summary>
public class GoldCoinBurstFx : MonoBehaviour
{
    const int CoinsPerBlock = 5;
    const int MaxCoinsPerOrigin = 400;
    const int MaxPoolSize = 160;
    const int PrewarmCount = 64;
    const int MaxSparkPool = 64;
    const int MaxPlusOnScreen = 4;
    const string ScheduleId = "GoldCoinBurstSchedule";
    const float DemoH = 620f;
    const float Gravity = 1480f;
    const float SparkGravity = 520f;

    public static int CoinsForBlock(GameObject block)
    {
        return CoinsPerBlock * GameUtils.GetClearValueMultiplier(block);
    }

    static GoldCoinBurstFx instance;
    static float lastBurstAt = -999f;
    static int s_flying;
    static int s_scheduled;
    static bool worldPaused;
    static bool s_suppressCredit;
    static System.Action s_onIdle;
    static Sprite s_flySprite;

    struct PendingFly
    {
        public Sprite sprite;
        public Vector2 start;
        public int noteIndex;
    }

    sealed class CoinState
    {
        public Image img;
        public Vector2 spawn;
        public float cx;
        public float cy;
        public float cvx;
        public float cvy;
        public float rot;
        public float spin;
        public float size;
        public float z;
        public float age;
        public float magnetAt;
        public float flyDur;
        public float mx;
        public float my;
        public float u;
        public bool magnet;
        public bool finishing;
    }

    sealed class SparkState
    {
        public Image img;
        public Vector2 spawn;
        public float cx;
        public float cy;
        public float cvx;
        public float cvy;
        public float life;
        public float t;
    }

    readonly Queue<Image> free = new Queue<Image>(MaxPoolSize);
    readonly HashSet<Image> inFlight = new HashSet<Image>();
    readonly Dictionary<Image, int> landNotes = new Dictionary<Image, int>();
    readonly List<Image> all = new List<Image>(MaxPoolSize);
    readonly Queue<PendingFly> pending = new Queue<PendingFly>(128);
    readonly List<CoinState> live = new List<CoinState>(64);
    readonly List<SparkState> liveSparks = new List<SparkState>(32);
    readonly Queue<Image> sparkFree = new Queue<Image>(MaxSparkPool);
    readonly List<Image> sparkAll = new List<Image>(MaxSparkPool);
    readonly Queue<Text> plusFree = new Queue<Text>(32);
    readonly List<Text> plusAll = new List<Text>(32);
    int plusSpawn;
    RectTransform layerRt;
    Canvas hudCanvas;
    AudioSource sfxSource;
    AudioSource[] dingSrc;
    AudioClip dingClip;
    int dingNote;
    int dingSrcI;
    float lastDingAt = -10f;
    float lastPunchTime = -999f;
    Vector2 magnetTarget;
    bool magnetCached;
    static Sprite s_sparkSprite;
    static readonly int[] DingScale = { 0, 2, 4, 5, 7, 9, 11, 12, 11, 9, 7, 5, 4, 2, 0 };
    const int DingVoices = 6;
    const float DingMinGap = 0.02f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("GoldCoinBurstFx");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<GoldCoinBurstFx>();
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
        EnsureDing();
    }

    void OnDestroy()
    {
        RecycleAll(credit: false);
        if (instance == this)
            instance = null;
    }

    public static void PlayFromBlocks(IList<GameObject> blocks)
    {
        PlayFromBlocks(blocks, force: false);
    }

    public static void PlayFromBlocks(IList<GameObject> blocks, bool force)
    {
        if (blocks == null || blocks.Count == 0) return;
        var pts = new List<Vector3>(8);
        var counts = new List<int>(8);
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            if (!GoldLaneRound.IsStamped(b))
                continue;
            pts.Add(GoldLaneRound.HudFlyWorld(b));
            counts.Add(CoinsForBlock(b));
        }
        PlayFromWorldPoints(pts, counts, force);
        if (pts.Count > 0)
            Level1.NotifyGoldBlocksCleared();
    }

    public static void PlayFromWorldPoints(IList<Vector3> worldPoints)
    {
        PlayFromWorldPoints(worldPoints, force: false);
    }

    public static void PlayFromWorldPoints(IList<Vector3> worldPoints, bool force)
    {
        PlayFromWorldPoints(worldPoints, null, force);
    }

    public static void PlayFromWorldPoints(IList<Vector3> worldPoints, IList<int> coinsPerOrigin, bool force)
    {
        if (worldPoints == null || worldPoints.Count == 0) return;
        if (!force && Time.unscaledTime - lastBurstAt < 0.12f) return;
        if (instance == null) Bootstrap();
        instance.Burst(worldPoints, coinsPerOrigin, force);
    }

    /// <summary>从 HUD 矩形喷泉飞向本局金币栏。visualOnly 时落地不加金币。</summary>
    public static void PlayFromHudRect(RectTransform from, int count, bool visualOnly = false)
    {
        if (from == null || count <= 0) return;
        if (instance == null) Bootstrap();
        instance.BurstFromHud(from, count, visualOnly);
    }

    public static bool IsBusy => !IsIdle();

    public static void PauseWorld()
    {
        worldPaused = true;
    }

    public static void ResumeWorld()
    {
        worldPaused = false;
    }

    /// <summary>当前飞币全部落到金币数后再回调；没有在飞则立刻执行。</summary>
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

    void Burst(IList<Vector3> worldPoints, IList<int> coinsPerOrigin, bool force)
    {
        s_suppressCredit = false;
        if (!EnsureLayer())
        {
            Debug.LogWarning("[GoldCoinBurstFx] 找不到得分栏 Canvas，无法飞金币");
            return;
        }

        Sprite sprite = LoadFlyCoinSprite();
        if (sprite == null)
        {
            Debug.LogWarning("[GoldCoinBurstFx] 没有金币贴图");
            return;
        }

        var jobs = new List<(Vector2 start, int note)>(32);
        int leftoverTotal = 0;
        Camera worldCam = Camera.main;
        CacheMagnet();
        var sparked = new HashSet<(int, int, int)>();
        for (int i = 0; i < worldPoints.Count; i++)
        {
            Vector3 world = worldPoints[i];
            int want = CoinsPerBlock;
            if (coinsPerOrigin != null && i < coinsPerOrigin.Count)
                want = Mathf.Max(1, coinsPerOrigin[i]);
            if (want > MaxCoinsPerOrigin)
            {
                leftoverTotal += want - MaxCoinsPerOrigin;
                want = MaxCoinsPerOrigin;
            }

            Vector2 start = Vector2.zero;
            bool mapped = worldCam != null && TryWorldToHud(world, worldCam, out start);
            if (mapped)
            {
                var cell = (Mathf.RoundToInt(world.x), Mathf.RoundToInt(world.y), Mathf.RoundToInt(world.z));
                if (sparked.Add(cell))
                    SpawnSparks(start);
            }
            else
            {
                leftoverTotal += want;
                continue;
            }

            for (int k = 0; k < want; k++)
                jobs.Add((start, jobs.Count));
        }

        if (leftoverTotal > 0)
            LevelScorePanel.NotifyGoldAdded(leftoverTotal);
        if (jobs.Count <= 0)
            return;

        int n = jobs.Count;
        s_scheduled += n;
        for (int i = 0; i < n; i++)
            Launch(sprite, jobs[i].start, jobs[i].note);

        lastBurstAt = Time.unscaledTime;
        dingNote = 0;
    }

    void BurstFromHud(RectTransform from, int count, bool visualOnly)
    {
        if (!EnsureLayer())
            return;
        s_suppressCredit = visualOnly;
        Sprite sprite = LoadFlyCoinSprite();
        if (sprite == null)
            return;
        CacheMagnet();
        if (!TryHudLocal(from, out Vector2 start))
            return;

        count = Mathf.Clamp(count, 1, 36);
        SpawnSparks(start);
        s_scheduled += count;
        for (int i = 0; i < count; i++)
            Launch(sprite, start, i);
        lastBurstAt = Time.unscaledTime;
        dingNote = 0;
    }

    static Sprite LoadFlyCoinSprite()
    {
        if (s_flySprite != null)
            return s_flySprite;
        Sprite sp = Resources.Load<Sprite>("UI/fly_gold_coin");
        if (sp != null)
        {
            s_flySprite = sp;
            return s_flySprite;
        }
        var src = Resources.Load<Texture2D>("UI/fly_gold_coin");
        if (src == null)
            return null;
        s_flySprite = Sprite.Create(src, new Rect(0f, 0f, src.width, src.height), new Vector2(0.5f, 0.5f), 100f);
        s_flySprite.name = "fly_gold_coin";
        return s_flySprite;
    }

    void Launch(Sprite sprite, Vector2 start, int noteIndex)
    {
        s_scheduled = Mathf.Max(0, s_scheduled - 1);
        if (!FlyOne(sprite, start, noteIndex))
        {
            pending.Enqueue(new PendingFly
            {
                sprite = sprite,
                start = start,
                noteIndex = noteIndex
            });
        }
        NotifyIdleIfDone();
    }

    bool FlyOne(Sprite sprite, Vector2 start, int noteIndex)
    {
        Image img = Rent();
        if (img == null)
            return false;

        float k = ScaleK();
        img.sprite = sprite;
        img.color = Color.white;
        RectTransform rt = img.rectTransform;
        rt.SetAsLastSibling();
        Vector2 spawn = start + new Vector2((Random.value - 0.5f) * 10f, -(Random.value - 0.5f) * 8f) * k;
        rt.anchoredPosition = spawn;
        rt.localRotation = Quaternion.identity;
        rt.localScale = Vector3.zero;
        img.gameObject.SetActive(true);
        inFlight.Add(img);
        landNotes[img] = noteIndex;
        s_flying++;

        float ang = -Mathf.PI * 0.15f + Random.value * Mathf.PI * 1.3f;
        float spd = (280f + Random.value * 420f) * k;
        var st = new CoinState
        {
            img = img,
            spawn = spawn,
            cx = 0f,
            cy = 0f,
            cvx = Mathf.Cos(ang) * spd * (0.55f + Random.value * 0.7f),
            cvy = Mathf.Sin(ang) * spd * 0.35f - (420f + Random.value * 380f) * k,
            rot = Random.value * Mathf.PI * 2f,
            spin = (Random.value - 0.5f) * 14f,
            size = (11f + Random.value * 5f) * k,
            z = 0.85f + Random.value * 0.5f,
            age = 0f,
            magnetAt = 0.22f + Random.value * 0.18f,
            flyDur = 0.42f + Random.value * 0.22f
        };
        live.Add(st);
        ApplyCoinVisual(st);
        return true;
    }

    float ScaleK()
    {
        if (layerRt == null) return 1f;
        return Mathf.Clamp(layerRt.rect.height / DemoH, 0.75f, 2.2f);
    }

    void ApplyCoinVisual(CoinState c)
    {
        if (c == null || c.img == null) return;
        RectTransform rt = c.img.rectTransform;
        float pop = c.magnet
            ? 1f - 0.55f * (c.u * c.u)
            : Mathf.Min(1f, c.age / 0.08f);
        float px = c.size * c.z * (0.55f + 0.45f * pop);
        float baseW = Mathf.Max(1f, rt.sizeDelta.x);
        rt.anchoredPosition = c.spawn + new Vector2(c.cx, -c.cy);
        rt.localEulerAngles = new Vector3(0f, 0f, -c.rot * Mathf.Rad2Deg);
        rt.localScale = Vector3.one * (px / baseW);
    }

    void Update()
    {
        if (worldPaused)
            return;
        float dt = Time.unscaledDeltaTime;
        if (dt > 0.033f) dt = 0.033f;
        if (dt <= 0f) return;
        TickCoins(dt);
        TickSparks(dt);
    }

    void TickCoins(float dt)
    {
        if (live.Count == 0) return;
        if (!magnetCached)
            CacheMagnet();
        Vector2 target = magnetTarget;
        float k = ScaleK();
        float g = Gravity * k;
        for (int i = live.Count - 1; i >= 0; i--)
        {
            CoinState c = live[i];
            if (c == null || c.img == null || c.finishing)
            {
                live.RemoveAt(i);
                continue;
            }
            c.age += dt;
            if (!c.magnet)
            {
                c.cx += c.cvx * dt;
                c.cy += c.cvy * dt;
                c.cvy += g * dt;
                c.cvx *= 0.985f;
                c.rot += c.spin * dt;
                if (c.age >= c.magnetAt)
                {
                    c.magnet = true;
                    c.mx = c.cx;
                    c.my = c.cy;
                    c.u = 0f;
                }
            }
            else
            {
                c.u = Mathf.Min(1f, c.u + dt / Mathf.Max(0.08f, c.flyDur));
                float e = c.u * c.u * c.u;
                float lift = Mathf.Sin(c.u * Mathf.PI) * 36f * k;
                Vector2 tu = target - c.spawn;
                float tcx = tu.x;
                float tcy = -tu.y;
                c.cx = c.mx + (tcx - c.mx) * e;
                c.cy = c.my + (tcy - c.my) * e - lift;
                c.rot += c.spin * dt * (1f - e);
                if (c.u >= 1f)
                {
                    c.finishing = true;
                    live.RemoveAt(i);
                    FinishFly(c.img, credit: true);
                    continue;
                }
            }
            ApplyCoinVisual(c);
        }
    }

    void SpawnSparks(Vector2 origin)
    {
        float k = ScaleK();
        int n = 8;
        for (int i = 0; i < n; i++)
        {
            Image img = RentSpark();
            if (img == null) break;
            float a = Random.value * Mathf.PI * 2f;
            float spd = (80f + Random.value * 220f) * k;
            img.color = new Color(1f, 0.886f, 0.478f, 1f);
            img.gameObject.SetActive(true);
            var st = new SparkState
            {
                img = img,
                spawn = origin,
                cx = 0f,
                cy = 0f,
                cvx = Mathf.Cos(a) * spd,
                cvy = Mathf.Sin(a) * spd - 80f * k,
                life = 0.28f + Random.value * 0.18f,
                t = 0f
            };
            liveSparks.Add(st);
            ApplySparkVisual(st);
        }
    }

    void TickSparks(float dt)
    {
        if (liveSparks.Count == 0) return;
        float g = SparkGravity * ScaleK();
        for (int i = liveSparks.Count - 1; i >= 0; i--)
        {
            SparkState s = liveSparks[i];
            if (s == null || s.img == null)
            {
                liveSparks.RemoveAt(i);
                continue;
            }
            s.t += dt;
            s.cx += s.cvx * dt;
            s.cy += s.cvy * dt;
            s.cvy += g * dt;
            if (s.t >= s.life)
            {
                ReturnSpark(s.img);
                liveSparks.RemoveAt(i);
                continue;
            }
            ApplySparkVisual(s);
        }
    }

    void ApplySparkVisual(SparkState s)
    {
        float kLife = 1f - s.t / s.life;
        RectTransform rt = s.img.rectTransform;
        rt.anchoredPosition = s.spawn + new Vector2(s.cx, -s.cy);
        float px = 4.4f * kLife * ScaleK();
        rt.localScale = Vector3.one * Mathf.Max(0.04f, px / Mathf.Max(1f, rt.sizeDelta.x));
        Color col = s.img.color;
        col.a = kLife;
        s.img.color = col;
    }

    static string FlyTweenId(RectTransform rt)
    {
        return "GoldCoinFly_" + rt.GetInstanceID();
    }

    void FinishFly(Image img, bool credit)
    {
        if (img == null || !inFlight.Remove(img))
            return;
        if (credit)
        {
            PunchGoldHud();
            int note = 0;
            if (landNotes.TryGetValue(img, out int stored))
                note = stored;
            landNotes.Remove(img);
            PlayLandSfx(note);
            if (!s_suppressCredit)
                LevelScorePanel.NotifyGoldCoinArrived();
        }
        else
            landNotes.Remove(img);
        ReturnToPool(img);
        s_flying = Mathf.Max(0, s_flying - 1);
        DrainPending();
        NotifyIdleIfDone();
    }

    static bool IsIdle()
    {
        if (s_flying > 0 || s_scheduled > 0) return false;
        return instance == null || instance.pending.Count == 0;
    }

    void DrainPending()
    {
        while (pending.Count > 0)
        {
            PendingFly next = pending.Peek();
            if (!FlyOne(next.sprite, next.start, next.noteIndex))
                break;
            pending.Dequeue();
        }
    }

    void CacheMagnet()
    {
        RectTransform rt = LevelScorePanel.TryGetGoldHudIconRect()
            ?? LevelScorePanel.TryGetGoldHudRect()
            ?? LevelScorePanel.TryGetScoreBoxRect();
        magnetCached = TryHudLocal(rt, out magnetTarget);
    }

    void NotifyIdleIfDone()
    {
        if (!IsIdle())
            return;
        s_suppressCredit = false;
        System.Action cb = s_onIdle;
        s_onIdle = null;
        cb?.Invoke();
    }

    void PunchGoldHud()
    {
        if (Time.unscaledTime - lastPunchTime < 0.05f)
            return;
        lastPunchTime = Time.unscaledTime;
        RectTransform coin = LevelScorePanel.TryGetGoldHudIconRect() ?? LevelScorePanel.TryGetGoldHudRect();
        if (coin == null) return;
        coin.DOKill(false);
        coin.localScale = Vector3.one;
        coin.DOPunchScale(Vector3.one * 0.18f, 0.16f, 6, 0.55f).SetUpdate(true);
    }

    public static void PopHudPlus(int amount)
    {
        if (amount <= 0)
            return;
        if (instance == null)
            Bootstrap();
        instance.ShowHudPlus(amount);
    }

    void ShowHudPlus(int amount)
    {
        if (!EnsureLayer())
            return;
        Text label = RentPlus();
        if (label == null)
            return;

        Vector2 origin;
        RectTransform chip = LevelScorePanel.TryGetGoldHudRect()
            ?? LevelScorePanel.TryGetGoldHudIconRect();
        if (!TryHudLocalTop(chip, out origin))
        {
            CacheMagnet();
            origin = magnetTarget;
        }

        float k = ScaleK();
        plusSpawn++;
        float jx = (Random.value * 2f - 1f) * 18f * k;
        float jy = (Random.value * 2f - 1f) * 16f * k;
        Vector2 start = origin + new Vector2(jx, 6f * k + jy);
        Vector2 end = origin + new Vector2(jx + (Random.value * 2f - 1f) * 6f * k, 28f * k + jy);

        int tier = PlusTier();
        Color fill = PlusFill(tier);
        float font = PlusFont(tier) * k;

        label.text = "+" + amount;
        label.fontSize = Mathf.Max(8, Mathf.RoundToInt(font));
        label.fontStyle = FontStyle.Normal;
        UiNumberFont.Apply(label);
        label.color = fill;
        var ol = label.GetComponent<Outline>();
        if (ol != null)
        {
            ol.effectColor = new Color(0f, 0f, 0f, 0.5f);
            ol.effectDistance = new Vector2(0.6f, -0.6f);
        }
        Text glow = EnsurePlusGlow(label);
        glow.text = label.text;
        glow.fontSize = label.fontSize;
        glow.fontStyle = FontStyle.Normal;
        glow.font = label.font;
        glow.color = new Color(fill.r, fill.g, fill.b, 0.42f);
        glow.rectTransform.localScale = Vector3.one * 1.55f;
        var group = label.GetComponent<CanvasGroup>();
        if (group != null)
            group.alpha = 1f;
        RectTransform rt = label.rectTransform;
        rt.SetParent(layerRt, false);
        rt.sizeDelta = new Vector2(36f + font * 2.4f, font + 18f);
        rt.anchoredPosition = start;
        rt.localScale = Vector3.one;
        rt.SetAsLastSibling();
        label.gameObject.SetActive(true);

        Sequence seq = DOTween.Sequence().SetUpdate(true).SetId(PlusTweenId(rt));
        seq.Append(rt.DOScale(1.06f, 0.12f).SetEase(Ease.OutQuad));
        seq.Join(rt.DOAnchorPos(end, 0.7f).SetEase(Ease.OutCubic));
        if (group != null)
            seq.Insert(0.38f, group.DOFade(0f, 0.32f));
        seq.OnComplete(() => ReturnPlus(label));
    }

    static int PlusTier()
    {
        if (!ChapterUtil.IsRoguelikeEncounter)
            return 0;
        return Mathf.Clamp(Chapter2RunUpgrades.Get(Chapter2RunUpgrades.Kind.GoldRate), 0, 3);
    }

    static Color PlusFill(int tier)
    {
        if (tier <= 0) return new Color(1f, 0.9f, 0.22f, 1f);
        if (tier == 1) return new Color(0.28f, 0.95f, 0.42f, 1f);
        if (tier == 2) return new Color(0.72f, 0.42f, 1f, 1f);
        return new Color(1f, 0.42f, 0.95f, 1f);
    }

    static float PlusFont(int tier)
    {
        if (tier <= 0) return 10f;
        if (tier == 1) return 12f;
        if (tier == 2) return 14f;
        return 16f;
    }

    static Text EnsurePlusGlow(Text label)
    {
        Transform t = label.transform.Find("Glow");
        Text glow = t != null ? t.GetComponent<Text>() : null;
        if (glow != null)
            return glow;
        var go = new GameObject("Glow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(label.transform, false);
        go.transform.SetAsFirstSibling();
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        glow = go.GetComponent<Text>();
        glow.alignment = TextAnchor.MiddleCenter;
        glow.fontStyle = FontStyle.Normal;
        glow.raycastTarget = false;
        glow.horizontalOverflow = HorizontalWrapMode.Overflow;
        glow.verticalOverflow = VerticalWrapMode.Overflow;
        glow.supportRichText = false;
        return glow;
    }

    static string PlusTweenId(RectTransform rt)
    {
        return "GoldHudPlus_" + rt.GetInstanceID();
    }

    bool TryHudLocalTop(RectTransform target, out Vector2 local)
    {
        local = Vector2.zero;
        if (target == null || layerRt == null)
            return false;
        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners);
        Vector3 top = (corners[1] + corners[2]) * 0.5f;
        Camera uiCam = UiCamera();
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(uiCam, top);
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(layerRt, screen, uiCam, out local);
    }

    Text RentPlus()
    {
        while (plusFree.Count > 0)
        {
            Text t = plusFree.Dequeue();
            if (t != null)
                return t;
        }
        if (plusAll.Count >= MaxPlusOnScreen || layerRt == null)
            return null;
        var go = new GameObject("GoldHudPlus", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(Outline), typeof(CanvasGroup));
        go.transform.SetParent(layerRt, false);
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(120f, 40f);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        var label = go.GetComponent<Text>();
        label.alignment = TextAnchor.MiddleCenter;
        label.fontStyle = FontStyle.Normal;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.supportRichText = false;
        UiNumberFont.Apply(label);
        var ol = go.GetComponent<Outline>();
        ol.effectColor = new Color(0f, 0f, 0f, 0.55f);
        ol.effectDistance = new Vector2(0.8f, -0.8f);
        var group = go.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        plusAll.Add(label);
        go.SetActive(false);
        return label;
    }

    void ReturnPlus(Text label)
    {
        if (label == null)
            return;
        RectTransform rt = label.rectTransform;
        DOTween.Kill(PlusTweenId(rt));
        DOTween.Kill(rt, false);
        label.gameObject.SetActive(false);
        var group = label.GetComponent<CanvasGroup>();
        if (group != null)
            group.alpha = 1f;
        if (layerRt != null)
            label.transform.SetParent(layerRt, false);
        plusFree.Enqueue(label);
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
        RectTransform score = LevelScorePanel.TryGetGoldHudRect()
            ?? LevelScorePanel.TryGetScoreBoxRect();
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
        Transform existing = canvas.transform.Find("GoldCoinFlyLayer");
        if (existing != null)
            layerRt = existing as RectTransform;
        else
        {
            var go = new GameObject("GoldCoinFlyLayer", typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(canvas.transform, false);
            layerRt = go.GetComponent<RectTransform>();
            layerRt.anchorMin = Vector2.zero;
            layerRt.anchorMax = Vector2.one;
            layerRt.offsetMin = Vector2.zero;
            layerRt.offsetMax = Vector2.zero;
            var sub = go.GetComponent<Canvas>();
            sub.overrideSorting = true;
            sub.sortingOrder = canvas.sortingOrder + 20;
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
            Image img = all[i];
            if (img == null) continue;
            img.transform.SetParent(layerRt, false);
        }
        for (int i = 0; i < sparkAll.Count; i++)
        {
            Image img = sparkAll[i];
            if (img == null) continue;
            img.transform.SetParent(layerRt, false);
        }
        for (int i = 0; i < plusAll.Count; i++)
        {
            Text t = plusAll[i];
            if (t == null) continue;
            t.transform.SetParent(layerRt, false);
        }
    }

    void Prewarm()
    {
        if (layerRt == null) return;
        int want = Mathf.Min(PrewarmCount, MaxPoolSize);
        while (all.Count < want)
        {
            Image img = CreateCoin();
            if (img == null) break;
            free.Enqueue(img);
        }
    }

    Image Rent()
    {
        while (free.Count > 0)
        {
            Image img = free.Dequeue();
            if (img != null)
                return img;
        }
        if (all.Count >= MaxPoolSize)
            return null;
        return CreateCoin();
    }

    void ReturnToPool(Image img)
    {
        if (img == null) return;
        RectTransform rt = img.rectTransform;
        DOTween.Kill(FlyTweenId(rt));
        DOTween.Kill(rt, false);
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        img.gameObject.SetActive(false);
        if (layerRt != null)
            img.transform.SetParent(layerRt, false);
        free.Enqueue(img);
        landNotes.Remove(img);
    }

    void RecycleAll(bool credit)
    {
        DOTween.Kill(ScheduleId);
        live.Clear();
        for (int i = 0; i < liveSparks.Count; i++)
        {
            if (liveSparks[i] != null)
                ReturnSpark(liveSparks[i].img);
        }
        liveSparks.Clear();
        int queued = pending.Count + s_scheduled;
        s_scheduled = 0;
        pending.Clear();
        landNotes.Clear();
        if (inFlight.Count > 0)
        {
            var flying = new List<Image>(inFlight);
            int n = flying.Count;
            inFlight.Clear();
            for (int i = 0; i < flying.Count; i++)
            {
                Image img = flying[i];
                if (img == null) continue;
                ReturnToPool(img);
            }
            s_flying = Mathf.Max(0, s_flying - n);
            queued += n;
        }
        for (int i = 0; i < plusAll.Count; i++)
        {
            Text t = plusAll[i];
            if (t == null) continue;
            ReturnPlus(t);
        }
        plusFree.Clear();
        for (int i = 0; i < plusAll.Count; i++)
        {
            Text t = plusAll[i];
            if (t == null) continue;
            t.gameObject.SetActive(false);
            plusFree.Enqueue(t);
        }

        if (credit && queued > 0 && !s_suppressCredit)
            LevelScorePanel.NotifyGoldAdded(queued);
        NotifyIdleIfDone();

        for (int i = all.Count - 1; i >= 0; i--)
        {
            if (all[i] == null)
                all.RemoveAt(i);
        }
        free.Clear();
        for (int i = 0; i < all.Count; i++)
        {
            Image img = all[i];
            if (img == null) continue;
            img.gameObject.SetActive(false);
            free.Enqueue(img);
        }
        sparkFree.Clear();
        for (int i = sparkAll.Count - 1; i >= 0; i--)
        {
            if (sparkAll[i] == null)
                sparkAll.RemoveAt(i);
        }
        for (int i = 0; i < sparkAll.Count; i++)
        {
            Image img = sparkAll[i];
            if (img == null) continue;
            img.gameObject.SetActive(false);
            sparkFree.Enqueue(img);
        }
    }

    Image CreateCoin()
    {
        if (layerRt == null || all.Count >= MaxPoolSize)
            return null;
        var go = new GameObject("FlyCoin", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(layerRt, false);
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(52f, 52f);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        var img = go.GetComponent<Image>();
        img.preserveAspect = true;
        img.raycastTarget = false;
        go.SetActive(false);
        all.Add(img);
        return img;
    }

    static Sprite SparkSprite()
    {
        if (s_sparkSprite != null)
            return s_sparkSprite;
        var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] px = new Color[64];
        for (int y = 0; y < 8; y++)
        for (int x = 0; x < 8; x++)
        {
            float dx = (x + 0.5f - 4f) / 3.6f;
            float dy = (y + 0.5f - 4f) / 3.6f;
            float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
            px[y * 8 + x] = new Color(1f, 1f, 1f, a * a);
        }
        tex.SetPixels(px);
        tex.Apply(false, false);
        s_sparkSprite = Sprite.Create(tex, new Rect(0f, 0f, 8f, 8f), new Vector2(0.5f, 0.5f), 8f);
        s_sparkSprite.name = "gold_spark_dot";
        return s_sparkSprite;
    }

    Image RentSpark()
    {
        while (sparkFree.Count > 0)
        {
            Image img = sparkFree.Dequeue();
            if (img != null)
                return img;
        }
        if (sparkAll.Count >= MaxSparkPool || layerRt == null)
            return null;
        var go = new GameObject("GoldSpark", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(layerRt, false);
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(8f, 8f);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        var imgNew = go.GetComponent<Image>();
        imgNew.sprite = SparkSprite();
        imgNew.raycastTarget = false;
        sparkAll.Add(imgNew);
        return imgNew;
    }

    void ReturnSpark(Image img)
    {
        if (img == null) return;
        img.gameObject.SetActive(false);
        if (layerRt != null)
            img.transform.SetParent(layerRt, false);
        sparkFree.Enqueue(img);
    }

    void PlayLandSfx(int _)
    {
        EnsureDing();
        if (dingClip == null || dingSrc == null || dingSrc.Length == 0)
            return;
        float now = Time.unscaledTime;
        if (now - lastDingAt < DingMinGap)
            return;
        lastDingAt = now;
        int deg = DingScale[Mathf.Abs(dingNote) % DingScale.Length];
        dingNote++;
        AudioSource src = dingSrc[dingSrcI];
        dingSrcI = (dingSrcI + 1) % dingSrc.Length;
        if (src == null) return;
        src.pitch = Mathf.Pow(2f, deg / 12f);
        src.PlayOneShot(dingClip, 1f);
    }

    void EnsureDing()
    {
        if (dingClip == null)
            dingClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.CoinBurstDing, "gold_burst_ding_v1");
        if (dingSrc != null && dingSrc.Length == DingVoices && dingSrc[0] != null)
            return;
        dingSrc = new AudioSource[DingVoices];
        for (int i = 0; i < DingVoices; i++)
        {
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.loop = false;
            src.priority = 128;
            src.ignoreListenerPause = true;
            dingSrc[i] = src;
        }
    }
}
