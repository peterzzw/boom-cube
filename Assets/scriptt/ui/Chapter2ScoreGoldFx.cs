// SPDX-License-Identifier: MIT
using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 第二章小节过关：本节分数 1:1 折成金币，从左上分数飞向左下本局金币栏，加完再出弹窗。
/// </summary>
public class Chapter2ScoreGoldFx : MonoBehaviour
{
    const int CanvasSort = 9000;
    const float FlyDur = 0.72f;
    static readonly Color GoldInk = new Color(1f, 0.86f, 0.34f, 1f);

    static Chapter2ScoreGoldFx instance;

    Canvas canvas;
    RectTransform canvasRt;
    Text flyLabel;
    CanvasGroup flyGroup;
    Image flash;
    Sequence seq;
    Action pendingDone;
    bool playing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => Ensure();

    public static Chapter2ScoreGoldFx Ensure()
    {
        if (instance != null) return instance;
        var go = new GameObject(nameof(Chapter2ScoreGoldFx));
        DontDestroyOnLoad(go);
        instance = go.AddComponent<Chapter2ScoreGoldFx>();
        return instance;
    }

    public static void Play(int scoreGold, bool commit, Action onDone)
    {
        Ensure().PlayInternal(scoreGold, commit, onDone);
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        EnsureUi();
    }

    void PlayInternal(int scoreGold, bool commit, Action onDone)
    {
        scoreGold = Mathf.Max(0, scoreGold);
        if (playing)
            Finish(false);
        pendingDone = onDone;
        if (scoreGold <= 0)
        {
            pendingDone = null;
            onDone?.Invoke();
            return;
        }

        playing = true;
        LevelScorePanel.EnsureVisible();
        EnsureUi();

        int from = GoldWallet.GetRun();
        if (commit)
        {
            GoldWallet.AddRun(scoreGold, "other");
            Score2Manager.Instance?.ZeroHudForGoldConvert();
        }

        RectTransform scoreRt = LevelScorePanel.TryGetScoreBoxRect()
            ?? LevelScorePanel.TryGetScoreLabel()?.rectTransform;
        RectTransform goldRt = LevelScorePanel.TryGetGoldHudIconRect()
            ?? LevelScorePanel.TryGetGoldHudRect();
        if (scoreRt == null || goldRt == null || canvasRt == null)
        {
            Finish(true);
            return;
        }

        Vector2 fromLocal = ToLocal(scoreRt);
        Vector2 toLocal = ToLocal(goldRt);
        Vector2 mid = (fromLocal + toLocal) * 0.5f + new Vector2(-40f, 90f);

        canvas.gameObject.SetActive(true);
        if (flash != null)
        {
            flash.color = new Color(1f, 0.92f, 0.45f, 0f);
            flash.DOKill();
            flash.DOFade(0.22f, 0.08f).SetUpdate(true).SetLoops(2, LoopType.Yoyo);
        }

        flyLabel.text = "+" + scoreGold;
        UiNumberFont.Apply(flyLabel);
        flyLabel.fontSize = 52;
        flyLabel.color = GoldInk;
        flyGroup.alpha = 0f;
        flyLabel.rectTransform.anchoredPosition = fromLocal;
        flyLabel.rectTransform.localScale = Vector3.one * 0.45f;

        Punch(scoreRt, 0.22f);
        MitBitSfxRuntime.PlayScoreHopCarry(Mathf.Max(2, scoreGold));

        int coins = Mathf.Clamp(10 + scoreGold / 8, 12, 28);
        GoldCoinBurstFx.PlayFromHudRect(scoreRt, coins, visualOnly: true);
        LevelScorePanel.PlayRunGoldCountUp(from, from + scoreGold, 0.9f);

        seq?.Kill();
        seq = DOTween.Sequence().SetUpdate(true);
        seq.Append(flyGroup.DOFade(1f, 0.12f));
        seq.Join(flyLabel.rectTransform.DOScale(1.15f, 0.18f).SetEase(Ease.OutBack));
        seq.Append(flyLabel.rectTransform.DOAnchorPos(mid, FlyDur * 0.42f).SetEase(Ease.OutCubic));
        seq.Append(flyLabel.rectTransform.DOAnchorPos(toLocal, FlyDur * 0.58f).SetEase(Ease.InCubic));
        seq.Join(flyLabel.rectTransform.DOScale(0.42f, FlyDur * 0.58f).SetEase(Ease.InQuad));
        seq.Join(flyGroup.DOFade(0.15f, FlyDur * 0.58f).SetEase(Ease.InQuad));
        seq.AppendCallback(() =>
        {
            Punch(goldRt, 0.28f);
            MitBitSfxRuntime.PlayScoreHudLand(1f);
        });
        seq.AppendInterval(0.12f);
        seq.OnComplete(() => GoldCoinBurstFx.WaitUntilIdle(() => Finish(true)));

        DOVirtual.DelayedCall(2.4f, () => Finish(true)).SetUpdate(true).SetId("Chapter2ScoreGoldFx.Safety");
    }

    void Finish(bool invoke)
    {
        if (!playing)
            return;
        playing = false;
        DOTween.Kill("Chapter2ScoreGoldFx.Safety");
        if (seq != null && seq.IsActive())
            seq.Kill();
        seq = null;
        if (flyGroup != null)
            flyGroup.alpha = 0f;
        if (canvas != null)
            canvas.gameObject.SetActive(false);
        Action done = pendingDone;
        pendingDone = null;
        if (invoke)
            done?.Invoke();
    }

    static void Punch(RectTransform rt, float punch)
    {
        if (rt == null) return;
        rt.DOKill(false);
        rt.localScale = Vector3.one;
        rt.DOPunchScale(Vector3.one * punch, 0.28f, 7, 0.6f).SetUpdate(true);
    }

    Vector2 ToLocal(RectTransform target)
    {
        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners);
        Vector3 mid = (corners[0] + corners[2]) * 0.5f;
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, mid);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, screen, cam, out Vector2 local);
        return local;
    }

    void EnsureUi()
    {
        if (canvas != null) return;
        var root = new GameObject("Chapter2ScoreGoldCanvas", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = CanvasSort;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasRt = root.GetComponent<RectTransform>();

        var flashGo = new GameObject("Flash", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        flashGo.transform.SetParent(root.transform, false);
        flash = flashGo.GetComponent<Image>();
        flash.color = new Color(1f, 0.92f, 0.45f, 0f);
        flash.raycastTarget = false;
        var flashRt = flash.rectTransform;
        flashRt.anchorMin = Vector2.zero;
        flashRt.anchorMax = Vector2.one;
        flashRt.offsetMin = Vector2.zero;
        flashRt.offsetMax = Vector2.zero;

        var flyGo = new GameObject("FlyGold", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(CanvasGroup), typeof(Shadow));
        flyGo.transform.SetParent(root.transform, false);
        flyLabel = flyGo.GetComponent<Text>();
        flyLabel.alignment = TextAnchor.MiddleCenter;
        flyLabel.fontSize = 52;
        flyLabel.fontStyle = FontStyle.Bold;
        flyLabel.color = GoldInk;
        flyLabel.raycastTarget = false;
        flyLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        flyLabel.verticalOverflow = VerticalWrapMode.Overflow;
        UiNumberFont.Apply(flyLabel);
        var sh = flyGo.GetComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.55f);
        sh.effectDistance = new Vector2(0f, -3f);
        flyGroup = flyGo.GetComponent<CanvasGroup>();
        flyGroup.blocksRaycasts = false;
        flyGroup.interactable = false;
        var rt = flyGo.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(420f, 90f);
        canvas.gameObject.SetActive(false);
    }
}
