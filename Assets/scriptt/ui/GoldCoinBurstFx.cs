using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 金币方块消除：在方块对应屏幕位置生成 2D 金币，飞向左下金币数；每到一枚金币 +1。
/// </summary>
public class GoldCoinBurstFx : MonoBehaviour
{
    const int CoinsPerBlock = 5;
    const int MaxOrigins = 10;
    const int MaxOriginsVictory = 20;
    const float ScatterSec = 0.18f;
    const float FlySec = 0.55f;
    const float Stagger = 0.04f;

    static GoldCoinBurstFx instance;
    static float lastBurstAt = -999f;
    static int s_flying;
    static System.Action s_onIdle;

    readonly List<Image> pool = new List<Image>(48);
    RectTransform layerRt;
    Canvas hudCanvas;
    AudioSource sfxSource;
    AudioClip coinClip;
    float lastPunchTime = -999f;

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
    }

    public static void PlayFromBlocks(IList<GameObject> blocks)
    {
        PlayFromBlocks(blocks, force: false);
    }

    public static void PlayFromBlocks(IList<GameObject> blocks, bool force)
    {
        if (blocks == null || blocks.Count == 0) return;
        var pts = new List<Vector3>(8);
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            if (!GoldLaneRound.IsStamped(b) && b.transform.Find(GoldLaneRound.FaceRootName) == null)
                continue;
            pts.Add(GoldLaneRound.VisualCenter(b.transform.position));
        }
        PlayFromWorldPoints(pts, force);
    }

    public static void PlayFromWorldPoints(IList<Vector3> worldPoints)
    {
        PlayFromWorldPoints(worldPoints, force: false);
    }

    public static void PlayFromWorldPoints(IList<Vector3> worldPoints, bool force)
    {
        if (worldPoints == null || worldPoints.Count == 0) return;
        if (!force && Time.unscaledTime - lastBurstAt < 0.12f) return;
        if (instance == null) Bootstrap();
        instance.Burst(worldPoints, force);
    }

    /// <summary>当前飞币全部落到金币数后再回调；没有在飞则立刻执行。</summary>
    public static void WaitUntilIdle(System.Action done)
    {
        if (done == null) return;
        if (s_flying <= 0)
        {
            done();
            return;
        }
        s_onIdle += done;
    }

    void Burst(IList<Vector3> worldPoints, bool force)
    {
        if (!EnsureLayer())
        {
            Debug.LogWarning("[GoldCoinBurstFx] 找不到得分栏 Canvas，无法飞金币");
            return;
        }

        Camera worldCam = Camera.main;
        if (worldCam == null)
            worldCam = Object.FindObjectOfType<Camera>();
        if (worldCam == null) return;

        Sprite sprite = GoldWallet.GetCoinSprite();
        if (sprite == null)
        {
            Debug.LogWarning("[GoldCoinBurstFx] 没有金币贴图");
            return;
        }

        RectTransform iconRt = LevelScorePanel.TryGetGoldHudIconRect()
            ?? LevelScorePanel.TryGetGoldHudRect()
            ?? LevelScorePanel.TryGetScoreBoxRect();
        if (!TryHudLocal(iconRt, out Vector2 target))
            return;

        float iconW = 32f;
        if (iconRt != null && iconRt.rect.width > 1f)
            iconW = iconRt.rect.width;

        int origins = 0;
        int flying = 0;
        int cap = Mathf.Min(worldPoints.Count, force ? MaxOriginsVictory : MaxOrigins);
        for (int i = 0; i < cap; i++)
        {
            Vector3 world = worldPoints[i];
            world.y += 0.25f;
            if (!TryWorldToHud(world, worldCam, out Vector2 start))
                continue;
            for (int k = 0; k < CoinsPerBlock; k++)
            {
                FlyOne(sprite, start, target, iconW, origins * 0.02f + k * Stagger);
                flying++;
            }
            origins++;
        }

        if (flying <= 0) return;
        lastBurstAt = Time.unscaledTime;
        PlaySfx(origins);
        Debug.Log("[GoldCoinBurstFx] 2D fly origins=" + origins + " coins=" + flying + (force ? " victory" : ""));
    }

    void FlyOne(Sprite sprite, Vector2 start, Vector2 target, float iconW, float delay)
    {
        Image img = Rent();
        img.sprite = sprite;
        img.color = Color.white;
        RectTransform rt = img.rectTransform;
        rt.SetAsLastSibling();
        rt.anchoredPosition = start;
        rt.localRotation = Quaternion.identity;
        rt.localScale = Vector3.zero;
        img.gameObject.SetActive(true);

        float coinW = Mathf.Max(1f, rt.sizeDelta.x);
        float landScale = iconW / coinW;
        float appearScale = landScale * 0.5f;

        Vector2 scatter = start + Random.insideUnitCircle * Random.Range(36f, 72f);
        float fly = FlySec + Random.Range(-0.05f, 0.08f);
        float rot = Random.Range(-220f, 220f);

        Sequence seq = DOTween.Sequence().SetUpdate(true).SetTarget(rt);
        if (delay > 0.001f)
            seq.AppendInterval(delay);
        seq.Append(rt.DOScale(appearScale, 0.14f).SetEase(Ease.OutBack));
        seq.Join(rt.DOAnchorPos(scatter, ScatterSec).SetEase(Ease.OutCubic));
        seq.Join(rt.DOLocalRotate(new Vector3(0f, 0f, rot), ScatterSec, RotateMode.FastBeyond360));
        seq.Append(rt.DOAnchorPos(target, fly).SetEase(Ease.InCubic));
        seq.Join(rt.DOScale(landScale, fly).SetEase(Ease.InQuad));
        seq.Join(rt.DOLocalRotate(Vector3.zero, fly).SetEase(Ease.InQuad));
        seq.OnComplete(() => FinishFly(img));
        seq.OnKill(() => FinishFly(img));
        s_flying++;
    }

    void FinishFly(Image img)
    {
        if (img == null || !img.gameObject.activeSelf)
            return;
        PunchGoldHud();
        LevelScorePanel.NotifyGoldCoinArrived();
        Return(img);
        s_flying = Mathf.Max(0, s_flying - 1);
        if (s_flying > 0)
            return;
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
        coin.DOPunchScale(Vector3.one * 0.28f, 0.16f, 6, 0.55f).SetUpdate(true);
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

        if (layerRt != null && hudCanvas == canvas)
            return true;

        hudCanvas = canvas;
        Transform existing = canvas.transform.Find("GoldCoinFlyLayer");
        if (existing != null)
        {
            layerRt = existing as RectTransform;
            return layerRt != null;
        }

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
        return true;
    }

    Image Rent()
    {
        for (int i = 0; i < pool.Count; i++)
        {
            Image img = pool[i];
            if (img != null && !img.gameObject.activeSelf)
                return img;
        }
        return CreateCoin();
    }

    void Return(Image img)
    {
        if (img == null) return;
        DOTween.Kill(img.rectTransform);
        img.rectTransform.localScale = Vector3.one;
        img.gameObject.SetActive(false);
    }

    Image CreateCoin()
    {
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
        pool.Add(img);
        return img;
    }

    void PlaySfx(int origins)
    {
        MitBitSfxRuntime.EnsureLoaded();
        if (sfxSource == null) return;
        float vol = Mathf.Clamp(0.52f + origins * 0.04f, 0.52f, 0.85f);
        sfxSource.pitch = Random.Range(0.98f, 1.05f);
        if (coinClip == null)
        {
            coinClip = MitBitSfxRuntime.CoinBurst;
            if (coinClip == null)
                coinClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.CoinBurst, "MitTech_coin_burst");
        }
        if (coinClip != null)
            sfxSource.PlayOneShot(coinClip, vol);
        else if (MitBitSfxRuntime.ScoreFlyPlus != null)
            sfxSource.PlayOneShot(MitBitSfxRuntime.ScoreFlyPlus, vol);
    }
}
