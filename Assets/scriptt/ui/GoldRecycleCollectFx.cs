using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 消除回收方块：三角从图块飞到本局金币条，带走数字再飞向右上角总余额。
/// </summary>
public class GoldRecycleCollectFx : MonoBehaviour
{
    const float HopToHud = 1.22f;
    const float PickupHold = 0.2f;
    const float HopToBalance = 0.62f;
    const float BankFade = 0.22f;
    const float StartSize = 76f;
    const float MidSize = 88f;
    const float HudTriSize = 38f;
    const float FlyNumSize = 30f;

    static readonly Color GoldInk = new Color(1f, 0.86f, 0.34f, 1f);
    static readonly Color GlowTint = new Color(0.45f, 0.92f, 1f, 1f);

    static GoldRecycleCollectFx instance;
    static bool worldPaused;
    static Action s_onIdle;

    RectTransform layerRt;
    Canvas hudCanvas;
    RectTransform payload;
    RectTransform spinRt;
    Image glowImg;
    Image coreImg;
    Text flyNum;
    Sequence seq;
    Tween spinTween;
    int pendingCredit;
    bool credited;
    bool playing;
    bool pickupStarted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject(nameof(GoldRecycleCollectFx));
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GoldRecycleCollectFx>();
    }

    public static void PauseWorld()
    {
        worldPaused = true;
        if (instance == null)
            return;
        if (instance.seq != null && instance.seq.IsActive())
            instance.seq.Pause();
        if (instance.spinTween != null && instance.spinTween.IsActive())
            instance.spinTween.Pause();
        if (instance.payload != null)
            instance.payload.DOPause();
        DOTween.Pause("GoldRecyclePickup");
    }

    public static void ResumeWorld()
    {
        worldPaused = false;
        if (instance == null)
            return;
        if (instance.seq != null && instance.seq.IsActive())
            instance.seq.Play();
        if (instance.spinTween != null && instance.spinTween.IsActive())
            instance.spinTween.Play();
        if (instance.payload != null)
            instance.payload.DOPlay();
        DOTween.Play("GoldRecyclePickup");
    }

    public static bool IsBusy => instance != null && instance.playing;

    public static void WaitUntilIdle(Action done)
    {
        if (done == null) return;
        if (!IsBusy)
        {
            done();
            return;
        }
        s_onIdle += done;
    }

    void StopPlaying()
    {
        if (!playing)
            return;
        playing = false;
        Action cb = s_onIdle;
        s_onIdle = null;
        cb?.Invoke();
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    void OnDestroy()
    {
        GoldRecycleCollectSfx.Stop();
        StopSpin();
        CreditIfNeeded();
        if (instance == this)
            instance = null;
    }

    public static void PlayFromBlocks(IList<GameObject> blocks)
    {
        if (blocks == null || blocks.Count == 0) return;
        Vector3 world = Vector3.zero;
        int n = 0;
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            Cube cube = b.GetComponent<Cube>();
            if (cube == null || !cube.goldRecycleStamped) continue;
            world += RecycleWorld(b);
            n++;
        }
        if (n <= 0) return;
        if (instance == null) Bootstrap();
        AnalyticsManager.Instance?.NotifyRecoveryTrigger(n);
        instance.Play(world / n);
    }

    static Vector3 RecycleWorld(GameObject block)
    {
        Transform glow = block.transform.Find(GoldRecycleFace.GlowRootName);
        if (glow != null && glow.gameObject.activeInHierarchy)
            return glow.childCount > 0 ? glow.GetChild(0).position : glow.position;
        Transform core = block.transform.Find(GoldRecycleFace.RootName);
        if (core != null && core.gameObject.activeInHierarchy)
            return core.childCount > 0 ? core.GetChild(0).position : core.position;
        return GoldLaneRound.HudFlyWorld(block);
    }

    void Play(Vector3 world)
    {
        if (playing)
            CreditIfNeeded();
        KillSeq();
        GoldRecycleCollectSfx.Stop();
        pendingCredit = 0;
        credited = false;
        playing = true;
        pickupStarted = false;

        LevelScorePanel.EnsureVisible();
        if (!EnsureLayer())
        {
            StopPlaying();
            return;
        }

        Camera worldCam = Camera.main;
        if (worldCam == null || !TryWorldToHud(world, worldCam, out Vector2 from))
        {
            StopPlaying();
            return;
        }

        RectTransform hud = LevelScorePanel.TryGetGoldHudRect()
            ?? LevelScorePanel.TryGetGoldHudIconRect();
        if (hud == null || !TryHudLocal(hud, out Vector2 hudPos))
        {
            StopPlaying();
            return;
        }

        EnsurePayload();
        payload.gameObject.SetActive(true);
        payload.anchoredPosition = from;
        payload.localScale = Vector3.one * 0.72f;
        payload.localRotation = Quaternion.identity;
        SetTriSize(StartSize);
        if (flyNum != null)
            flyNum.gameObject.SetActive(false);
        StartHopSpin(HopToHud, -810f, Ease.InCubic, true);
        GoldRecycleCollectSfx.PlayFly();

        Vector2 mid = ArcMid(from, hudPos, 0.22f);
        seq = DOTween.Sequence().SetUpdate(true);
        seq.Append(payload.DOScale(1f, 0.14f).SetEase(Ease.OutBack));
        seq.Join(payload.DOAnchorPos(mid, HopToHud * 0.42f).SetEase(Ease.OutCubic));
        seq.Join(DOTween.To(() => StartSize, SetTriSize, MidSize, HopToHud * 0.42f).SetEase(Ease.OutSine));
        seq.Append(payload.DOAnchorPos(hudPos, HopToHud * 0.58f).SetEase(Ease.InCubic));
        seq.Join(DOTween.To(() => MidSize, SetTriSize, HudTriSize, HopToHud * 0.58f).SetEase(Ease.InQuad));
        seq.OnComplete(() =>
        {
            seq = null;
            StartIdleSpin();
            SchedulePickup();
        });
        if (worldPaused)
            seq.Pause();
    }

    void SchedulePickup()
    {
        GoldCoinBurstFx.WaitUntilIdle(TryPickup);
        DOVirtual.DelayedCall(2.4f, TryPickup).SetUpdate(true).SetId("GoldRecyclePickup");
    }

    void TryPickup()
    {
        if (!playing || pickupStarted)
            return;
        pickupStarted = true;
        PickupAndFlyToBalance();
    }

    void PickupAndFlyToBalance()
    {
        if (!playing) return;

        int amount = GoldWallet.TakeRun();
        LevelScorePanel.RefreshRunGoldHud();
        pendingCredit = amount;

        RectTransform hud = LevelScorePanel.TryGetGoldHudRect()
            ?? LevelScorePanel.TryGetGoldHudIconRect();
        if (hud != null)
            Punch(hud, 0.24f);
        GoldRecycleCollectSfx.PlayHud();

        if (amount <= 0)
        {
            FadeOutAndStop();
            return;
        }

        RectTransform balance = LevelScorePanel.TryGetGoldBalanceLabelRect()
            ?? LevelScorePanel.TryGetGoldBalanceRect();
        if (balance == null || !TryHudLocal(balance, out Vector2 to))
        {
            CreditIfNeeded();
            FadeOutAndStop();
            return;
        }

        Vector2 hudPos;
        if (TryHudLocal(hud, out hudPos))
            payload.anchoredPosition = hudPos;
        else
            hudPos = payload.anchoredPosition;

        ShowFlyNum(amount);

        if (seq != null && seq.IsActive())
            seq.Kill();
        seq = null;
        payload.DOKill();

        GoldRecycleCollectSfx.PlayCarry();
        StartHopSpin(HopToBalance, -420f, Ease.InQuad, false);

        seq = DOTween.Sequence().SetUpdate(true);
        seq.AppendInterval(PickupHold);
        Vector2 mid = ArcMid(hudPos, to, 0.18f);
        seq.Append(payload.DOAnchorPos(mid, HopToBalance * 0.42f).SetEase(Ease.OutCubic));
        seq.Append(payload.DOAnchorPos(to, HopToBalance * 0.58f).SetEase(Ease.InCubic));
        seq.Join(payload.DOScale(0.88f, HopToBalance * 0.58f).SetEase(Ease.InQuad));
        seq.OnComplete(() =>
        {
            seq = null;
            Punch(balance, 0.22f);
            CreditIfNeeded();
            GoldRecycleCollectSfx.PlayBank();
            GoldRecycleCollectSfx.PlayShine();
            FadeOutAndStop();
        });
        if (worldPaused)
            seq.Pause();
    }

    void FadeOutAndStop()
    {
        if (payload == null)
        {
            StopPlaying();
            return;
        }
        KillSeq();
        seq = DOTween.Sequence().SetUpdate(true);
        seq.Append(payload.DOScale(1.08f, 0.06f).SetEase(Ease.OutQuad));
        seq.Append(payload.DOScale(0.18f, BankFade).SetEase(Ease.InBack));
        if (glowImg != null)
            seq.Join(glowImg.DOFade(0f, BankFade));
        if (coreImg != null)
            seq.Join(coreImg.DOFade(0f, BankFade));
        if (flyNum != null)
            seq.Join(flyNum.DOFade(0f, BankFade));
        seq.OnComplete(() =>
        {
            if (payload != null)
                payload.gameObject.SetActive(false);
            ResetPayloadVisual();
            StopSpin();
            GoldRecycleCollectSfx.StopFly();
            StopPlaying();
        });
        if (worldPaused)
            seq.Pause();
    }

    void CreditIfNeeded()
    {
        if (credited || pendingCredit <= 0)
            return;
        credited = true;
        int n = pendingCredit;
        pendingCredit = 0;
        int from = GoldWallet.Get();
        LevelScorePanel.PlayBalanceCountUp(from, from + n, 0.72f);
        GoldWallet.AddSilent(n);
        LevelScorePanel.ShowGoldSyncBubble();
    }

    void ResetPayloadVisual()
    {
        if (glowImg != null)
        {
            Color c = GlowTint;
            c.a = 1f;
            glowImg.color = c;
        }
        if (coreImg != null)
            coreImg.color = Color.white;
        if (flyNum != null)
        {
            flyNum.color = GoldInk;
            flyNum.gameObject.SetActive(false);
        }
        if (payload != null)
            payload.localScale = Vector3.one;
    }

    void SetTriSize(float size)
    {
        if (glowImg != null)
            glowImg.rectTransform.sizeDelta = new Vector2(size, size);
        if (coreImg != null)
            coreImg.rectTransform.sizeDelta = new Vector2(size * 0.55f, size * 0.55f);
    }

    void ShowFlyNum(int amount)
    {
        if (flyNum == null) return;
        flyNum.DOKill(false);
        flyNum.gameObject.SetActive(true);
        flyNum.text = amount.ToString();
        flyNum.font = UiNumberFont.GetLegacy();
        UiNumberFont.Apply(flyNum);
        flyNum.color = GoldInk;
        RectTransform rt = flyNum.rectTransform;
        rt.DOKill(false);
        rt.localScale = Vector3.one * 0.4f;
        rt.DOScale(1f, 0.16f).SetEase(Ease.OutBack).SetUpdate(true);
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

    static void Punch(RectTransform rt, float strength = 0.16f)
    {
        if (rt == null) return;
        rt.DOKill(false);
        rt.localScale = Vector3.one;
        rt.DOPunchScale(Vector3.one * strength, 0.24f, 8, 0.5f).SetUpdate(true);
    }

    void KillSeq()
    {
        if (seq != null && seq.IsActive())
            seq.Kill();
        seq = null;
        if (payload != null)
            payload.DOKill();
    }

    void StartHopSpin(float duration, float zTurns, Ease ease, bool reset)
    {
        if (spinRt == null) return;
        if (spinTween != null && spinTween.IsActive())
            spinTween.Kill();
        if (reset)
            spinRt.localRotation = Quaternion.identity;
        spinTween = spinRt.DOLocalRotate(new Vector3(0f, 0f, zTurns), Mathf.Max(0.08f, duration), RotateMode.LocalAxisAdd)
            .SetEase(ease)
            .SetUpdate(true);
        if (worldPaused)
            spinTween.Pause();
    }

    void StartIdleSpin()
    {
        if (spinRt == null) return;
        if (spinTween != null && spinTween.IsActive())
            spinTween.Kill();
        spinTween = spinRt.DOLocalRotate(new Vector3(0f, 0f, -360f), 0.62f, RotateMode.FastBeyond360)
            .SetEase(Ease.Linear)
            .SetLoops(-1, LoopType.Incremental)
            .SetUpdate(true);
        if (worldPaused)
            spinTween.Pause();
    }

    void StopSpin()
    {
        if (spinTween != null && spinTween.IsActive())
            spinTween.Kill();
        spinTween = null;
        if (spinRt != null)
            spinRt.localRotation = Quaternion.identity;
    }

    void EnsurePayload()
    {
        if (payload != null && spinRt != null)
        {
            ResetPayloadVisual();
            return;
        }
        if (payload != null)
            Destroy(payload.gameObject);
        payload = null;
        spinRt = null;
        glowImg = null;
        coreImg = null;
        flyNum = null;

        var go = new GameObject("RecyclePayload", typeof(RectTransform));
        go.transform.SetParent(layerRt, false);
        payload = go.GetComponent<RectTransform>();
        payload.anchorMin = payload.anchorMax = payload.pivot = new Vector2(0.5f, 0.5f);
        payload.sizeDelta = new Vector2(StartSize, StartSize);

        var spinGo = new GameObject("Spin", typeof(RectTransform));
        spinGo.transform.SetParent(payload, false);
        spinRt = spinGo.GetComponent<RectTransform>();
        spinRt.anchorMin = spinRt.anchorMax = spinRt.pivot = new Vector2(0.5f, 0.5f);
        spinRt.anchoredPosition = Vector2.zero;
        spinRt.sizeDelta = new Vector2(StartSize, StartSize);

        glowImg = MakeImg("Glow", spinRt, GoldRecycleFace.GetGlowSprite(), GlowTint, StartSize);
        coreImg = MakeImg("Core", spinRt, GoldRecycleFace.GetCoreSprite(), Color.white, StartSize * 0.55f);

        var numGo = new GameObject("Num", typeof(RectTransform));
        numGo.transform.SetParent(payload, false);
        var numRt = numGo.GetComponent<RectTransform>();
        numRt.anchorMin = numRt.anchorMax = numRt.pivot = new Vector2(0.5f, 0.5f);
        numRt.anchoredPosition = new Vector2(22f, 0f);
        numRt.sizeDelta = new Vector2(120f, 36f);
        flyNum = numGo.AddComponent<Text>();
        flyNum.alignment = TextAnchor.MiddleLeft;
        flyNum.fontSize = Mathf.RoundToInt(FlyNumSize);
        flyNum.fontStyle = FontStyle.Bold;
        flyNum.color = GoldInk;
        flyNum.horizontalOverflow = HorizontalWrapMode.Overflow;
        flyNum.verticalOverflow = VerticalWrapMode.Overflow;
        flyNum.raycastTarget = false;
        flyNum.font = UiNumberFont.GetLegacy();
        UiNumberFont.Apply(flyNum);
        Outline ol = numGo.AddComponent<Outline>();
        ol.effectColor = new Color(0f, 0f, 0f, 0.75f);
        ol.effectDistance = new Vector2(1f, -1f);
        flyNum.gameObject.SetActive(false);
    }

    static Image MakeImg(string name, Transform parent, Sprite sprite, Color color, float size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(size, size);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    bool EnsureLayer()
    {
        RectTransform score = LevelScorePanel.TryGetGoldHudRect()
            ?? LevelScorePanel.TryGetGoldBalanceRect()
            ?? LevelScorePanel.TryGetScoreBoxRect();
        if (score == null) return false;
        Canvas canvas = score.GetComponentInParent<Canvas>();
        if (canvas == null) return false;

        if (layerRt != null && hudCanvas == canvas && layerRt.gameObject != null)
            return true;

        hudCanvas = canvas;
        Transform existing = canvas.transform.Find("GoldRecycleFlyLayer");
        if (existing != null)
            layerRt = existing as RectTransform;
        else
        {
            var go = new GameObject("GoldRecycleFlyLayer", typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(canvas.transform, false);
            layerRt = go.GetComponent<RectTransform>();
            layerRt.anchorMin = Vector2.zero;
            layerRt.anchorMax = Vector2.one;
            layerRt.offsetMin = Vector2.zero;
            layerRt.offsetMax = Vector2.zero;
            var sub = go.GetComponent<Canvas>();
            sub.overrideSorting = true;
            sub.sortingOrder = canvas.sortingOrder + 40;
        }
        if (payload != null)
            payload.SetParent(layerRt, false);
        return layerRt != null;
    }

    bool TryWorldToHud(Vector3 world, Camera worldCam, out Vector2 local)
    {
        local = Vector2.zero;
        if (layerRt == null) return false;
        Vector3 screen = worldCam.WorldToScreenPoint(world);
        if (screen.z < 0f)
            screen.z = 0.1f;
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(layerRt, screen, UiCamera(), out local);
    }

    bool TryHudLocal(RectTransform target, out Vector2 local)
    {
        local = Vector2.zero;
        if (target == null || layerRt == null) return false;
        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners);
        Vector3 mid = (corners[0] + corners[2]) * 0.5f;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(UiCamera(), mid);
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(layerRt, screen, UiCamera(), out local);
    }

    Camera UiCamera()
    {
        if (hudCanvas == null) return null;
        if (hudCanvas.renderMode == RenderMode.ScreenSpaceOverlay) return null;
        return hudCanvas.worldCamera != null ? hudCanvas.worldCamera : Camera.main;
    }
}
