// SPDX-License-Identifier: MIT
using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 通关加分：中心从 0 起 → 分数飞入 → 剩余技能换成金币再飞入 → 中心数字留在最上层。
/// 成功界面落下后，该数字飞进「本局得分」。J 预览同一套（不含毛玻璃/爆炸）。
/// </summary>
public class VictoryScoreFlyFx : MonoBehaviour
{
    const int DemoScoreIfZero = 88;
    const float FlyDuration = 0.55f;
    const float RollDuration = 0.85f;
    const float HoldDuration = 0.9f;
    const float FadeDuration = 0.35f;

    static readonly Color PlusColor = new Color(1f, 0.86f, 0.28f, 1f);

    static VictoryScoreFlyFx instance;

    Canvas canvas;
    CanvasGroup rootGroup;
    RectTransform canvasRt;
    Text centerLabel;
    Text plusLabel;
    RectTransform flyNumberRt;
    Text flyNumber;
    Sequence seq;
    Text hudScoreLabel;
    Color hudScoreColor = Color.white;
    Text hudSkillRemainLabel;
    Color hudSkillRemainColor = Color.white;
    string hudSkillRemainText = "0";
    CanvasGroup flyGroup;
    CanvasGroup plusGroup;
    Action pendingReady;
    int pendingBurstBonus;
    public static int LastShownTotal { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("VictoryScoreFlyFx");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<VictoryScoreFlyFx>();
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
        HideImmediate();
    }

    void Update()
    {
        if (!WasJPressed()) return;
        PlayKeepThenShowVictory();
    }

    static bool WasJPressed()
    {
        if (Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame)
            return true;
        return Input.GetKeyDown(KeyCode.J);
    }

    /// <summary>J / 正式通关：播完加分后把中心数字留在最上层，再出成功界面。</summary>
    public static void PlayKeepThenShowVictory()
    {
        if (instance == null) Bootstrap();
        Score2Manager.Instance?.SnapDisplayToLogical();
        int add = LevelScorePanel.PeekEarnedScore();
        if (add <= 0) add = DemoScoreIfZero;
        instance.PlayInternal(add, 0, keepCenter: true, onReady: () =>
        {
            if (UIManager.Instance != null)
                UIManager.Instance.ShowOnly("victory");
        });
    }

    /// <summary>J 预览：用本局累计分；若还是 0 则用演示分数，方便看动画。</summary>
    public static void PlayPreview()
    {
        PlayKeepThenShowVictory();
    }

    /// <summary>正式通关可直接传入本局得分。</summary>
    public static void Play(int addAmount)
    {
        if (instance == null) Bootstrap();
        instance.PlayInternal(Mathf.Max(0, addAmount), 0, keepCenter: true, onReady: () =>
        {
            if (UIManager.Instance != null)
                UIManager.Instance.ShowOnly("victory");
        });
    }

    public static void PlayThenShowVictory(Action extraBeforePanel)
    {
        if (instance == null) Bootstrap();
        int total = Score2Manager.Instance != null
            ? Score2Manager.Instance.LogicalScore
            : LevelScorePanel.PeekEarnedScore();
        if (total <= 0)
            total = DemoScoreIfZero;
        instance.PlayInternal(total, 0, keepCenter: true, onReady: () =>
        {
            extraBeforePanel?.Invoke();
            if (UIManager.Instance != null)
                UIManager.Instance.ShowOnly("victory");
        });
    }

    void PlayInternal(int addAmount, int burstBonus, bool keepCenter, Action onReady)
    {
        EnsureUi();
        StopAndRestoreHud();
        pendingReady = onReady;
        pendingBurstBonus = Mathf.Max(0, burstBonus);

        canvas.sortingOrder = 32000;

        canvas.gameObject.SetActive(true);
        rootGroup.alpha = 1f;
        plusLabel.gameObject.SetActive(false);
        plusLabel.text = "+" + addAmount;
        plusLabel.color = PlusColor;
        plusGroup.alpha = 1f;
        plusLabel.rectTransform.anchoredPosition = new Vector2(130f, 70f);
        plusLabel.rectTransform.localScale = Vector3.one * 0.4f;

        centerLabel.gameObject.SetActive(true);
        centerLabel.text = "0";
        centerLabel.color = Color.white;
        centerLabel.rectTransform.anchoredPosition = Vector2.zero;
        centerLabel.rectTransform.localScale = Vector3.one * 0.45f;

        Text hudLabel = LevelScorePanel.TryGetScoreLabel();
        Vector2 startLocal = ResolveHudStartLocal(hudLabel != null ? hudLabel.rectTransform : null);
        flyNumber.fontSize = hudLabel != null ? hudLabel.fontSize : 32;
        UiNumberFont.Apply(flyNumber);
        flyNumber.text = addAmount.ToString();
        flyNumberRt.gameObject.SetActive(true);
        flyNumberRt.anchoredPosition = startLocal;
        flyNumberRt.localScale = Vector3.one;
        flyGroup.alpha = 1f;

        DimHudScoreDigits();

        int goldAdd = SkillLoadout.GetRemainingGoldValue();
        bool doSkillGold = goldAdd > 0 && LevelScorePanel.TryGetSkillRemainIconRect() != null;

        float shown = 0f;
        seq = DOTween.Sequence().SetUpdate(true);
        seq.Append(centerLabel.rectTransform.DOScale(1f, 0.28f).SetEase(Ease.OutBack));
        seq.AppendCallback(() => PlayFlySfx(FlySfx.Whoosh, false));
        seq.Append(flyNumberRt.DOAnchorPos(Vector2.zero, FlyDuration).SetEase(Ease.InOutCubic));
        seq.Join(flyNumberRt.DOScale(2.2f, FlyDuration).SetEase(Ease.OutQuad));
        seq.AppendCallback(() =>
        {
            plusLabel.gameObject.SetActive(true);
            PlayFlySfx(FlySfx.Plus, false);
        });
        seq.Append(plusLabel.rectTransform.DOScale(1f, 0.22f).SetEase(Ease.OutBack));
        seq.Join(flyGroup.DOFade(0f, 0.22f));
        seq.AppendCallback(() => PlayFlySfx(FlySfx.Roll, false));
        seq.Append(DOTween.To(
                () => shown,
                x =>
                {
                    shown = x;
                    centerLabel.text = Mathf.RoundToInt(x).ToString();
                },
                addAmount,
                RollDuration)
            .SetEase(Ease.OutCubic)
            .SetUpdate(true));
        seq.Join(plusLabel.rectTransform.DOAnchorPosY(140f, RollDuration).SetEase(Ease.OutQuad));
        seq.Join(plusGroup.DOFade(0f, RollDuration).SetEase(Ease.InQuad));
        seq.AppendCallback(() => PlayFlySfx(FlySfx.Punch, false));
        seq.Append(centerLabel.rectTransform.DOPunchScale(Vector3.one * 0.12f, 0.35f, 6, 0.6f));

        if (doSkillGold)
        {
            seq.AppendInterval(0.22f);
            seq.AppendCallback(() =>
            {
                PrepareSkillGoldFly(goldAdd);
                PlayFlySfx(FlySfx.Plus, true);
            });
            seq.Append(flyNumberRt.DOScale(1.15f, 0.22f).SetEase(Ease.OutBack));
            seq.AppendCallback(() => PlayFlySfx(FlySfx.Whoosh, true));
            seq.Append(flyNumberRt.DOAnchorPos(Vector2.zero, FlyDuration).SetEase(Ease.InOutCubic));
            seq.Join(flyNumberRt.DOScale(2.2f, FlyDuration).SetEase(Ease.OutQuad));
            seq.AppendCallback(() =>
            {
                plusLabel.DOKill();
                plusLabel.rectTransform.DOKill();
                plusGroup.DOKill();
                plusLabel.gameObject.SetActive(true);
                plusLabel.text = "+" + goldAdd;
                plusLabel.color = PlusColor;
                plusGroup.alpha = 1f;
                plusLabel.rectTransform.anchoredPosition = new Vector2(130f, 70f);
                plusLabel.rectTransform.localScale = Vector3.one * 0.4f;
                PlayFlySfx(FlySfx.Plus, true);
            });
            seq.Append(plusLabel.rectTransform.DOScale(1f, 0.22f).SetEase(Ease.OutBack));
            seq.Join(flyGroup.DOFade(0f, 0.22f));
            seq.AppendCallback(() => PlayFlySfx(FlySfx.Roll, true));
            seq.Append(DOTween.To(
                    () => shown,
                    x =>
                    {
                        shown = x;
                        centerLabel.text = Mathf.RoundToInt(x).ToString();
                    },
                    addAmount + goldAdd,
                    RollDuration)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true));
            seq.Join(plusLabel.rectTransform.DOAnchorPosY(140f, RollDuration).SetEase(Ease.OutQuad));
            seq.Join(plusGroup.DOFade(0f, RollDuration).SetEase(Ease.InQuad));
            seq.AppendCallback(() => PlayFlySfx(FlySfx.Punch, true));
            seq.Append(centerLabel.rectTransform.DOPunchScale(Vector3.one * 0.12f, 0.35f, 6, 0.6f));
        }

        LastShownTotal = addAmount + (doSkillGold ? goldAdd : 0);

        if (keepCenter)
        {
            seq.AppendInterval(0.28f);
            seq.AppendCallback(() =>
            {
                if (flyNumberRt != null)
                    flyNumberRt.gameObject.SetActive(false);
                if (plusLabel != null)
                    plusLabel.gameObject.SetActive(false);
                RestoreHudScoreDigits();
                RestoreHudSkillRemain();
                var cb = pendingReady;
                pendingReady = null;
                cb?.Invoke();
            });
        }
        else
        {
            seq.AppendInterval(HoldDuration);
            seq.Append(rootGroup.DOFade(0f, FadeDuration).SetEase(Ease.InQuad));
            seq.OnComplete(() =>
            {
                HideImmediate();
                RestoreHudScoreDigits();
                RestoreHudSkillRemain();
            });
        }

        Debug.Log($"[VictoryScoreFlyFx] 加分动画 +{addAmount}" + (doSkillGold ? $" 技能金币 +{goldAdd}" : "") + (burstBonus > 0 ? $" 爆炸剩余 +{burstBonus}" : "") + (keepCenter ? " 保留中心数字" : ""));
    }

    Vector2 ResolveHudStartLocal(RectTransform from)
    {
        if (from == null)
            return new Vector2(-760f, 420f);

        Vector3[] corners = new Vector3[4];
        from.GetWorldCorners(corners);
        Vector3 worldCenter = (corners[0] + corners[2]) * 0.5f;
        Camera cam = null;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, worldCenter);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, screen, cam, out Vector2 local);
        return local;
    }

    void PrepareSkillGoldFly(int goldAdd)
    {
        ZeroHudSkillRemain();
        Text remainLabel = LevelScorePanel.TryGetSkillRemainLabel();
        RectTransform fromRt = remainLabel != null
            ? remainLabel.rectTransform
            : LevelScorePanel.TryGetSkillRemainIconRect();
        Vector2 startLocal = ResolveHudStartLocal(fromRt) + new Vector2(0f, 42f);
        flyNumberRt.DOKill();
        flyGroup.DOKill();
        flyNumber.text = goldAdd.ToString();
        flyNumber.fontSize = 32;
        UiNumberFont.Apply(flyNumber);
        flyNumberRt.gameObject.SetActive(true);
        flyNumberRt.anchoredPosition = startLocal;
        flyNumberRt.localScale = Vector3.one * 0.4f;
        flyGroup.alpha = 1f;
    }

    void ZeroHudSkillRemain()
    {
        RestoreHudSkillRemain();
        hudSkillRemainLabel = LevelScorePanel.TryGetSkillRemainLabel();
        if (hudSkillRemainLabel == null) return;

        hudSkillRemainColor = hudSkillRemainLabel.color;
        hudSkillRemainText = hudSkillRemainLabel.text;
        hudSkillRemainLabel.DOKill();
        hudSkillRemainLabel.color = hudSkillRemainColor;
        hudSkillRemainLabel.text = "0";
    }

    void RestoreHudSkillRemain()
    {
        if (hudSkillRemainLabel == null) return;
        hudSkillRemainLabel.DOKill();
        hudSkillRemainLabel.color = hudSkillRemainColor;
        hudSkillRemainLabel.text = string.IsNullOrEmpty(hudSkillRemainText)
            ? SkillLoadout.RemainingCount.ToString()
            : hudSkillRemainText;
        hudSkillRemainLabel = null;
    }

    /// <summary>成功界面落地后，中心数字落到本局得分栏。</summary>
    public static void DropIntoScoreSlot()
    {
        if (instance == null) return;
        instance.DropIntoScoreSlotInternal();
    }

    void DropIntoScoreSlotInternal()
    {
        if (centerLabel == null || canvas == null || !canvas.gameObject.activeSelf)
        {
            ApplySlotScoreImmediate(LastShownTotal + pendingBurstBonus);
            HideImmediate();
            return;
        }

        victoryRemark remark = null;
        if (UIManager.Instance != null)
        {
            GameObject panel = UIManager.Instance.GetPanel("victory");
            if (panel != null)
                remark = panel.GetComponentInChildren<victoryRemark>(true);
        }

        RectTransform slot = remark != null && remark.SocreText != null
            ? remark.SocreText.rectTransform
            : null;
        if (slot == null)
        {
            ApplySlotScoreImmediate(LastShownTotal + pendingBurstBonus);
            HideImmediate();
            return;
        }

        if (remark.SocreText != null)
            remark.SocreText.text = "";

        Vector2 dest = ResolveHudStartLocal(slot);
        centerLabel.rectTransform.DOKill();
        PlayFlySfx(FlySfx.Drop, false);
        Sequence land = DOTween.Sequence().SetUpdate(true);
        land.Append(centerLabel.rectTransform.DOAnchorPos(dest, 0.5f).SetEase(Ease.InCubic));
        land.Join(centerLabel.rectTransform.DOScale(0.28f, 0.5f).SetEase(Ease.InQuad));
        land.OnComplete(() =>
        {
            if (remark != null)
                remark.ApplyLandedScore(LastShownTotal);
            if (centerLabel != null)
            {
                centerLabel.DOKill();
                centerLabel.rectTransform.DOKill();
                centerLabel.gameObject.SetActive(false);
            }
            if (pendingBurstBonus > 0 && remark != null)
                PlaySlotBurstAdd(remark, pendingBurstBonus);
            else
                HideImmediate();
        });
    }

    static void ApplySlotScoreImmediate(int amount)
    {
        if (UIManager.Instance == null) return;
        GameObject panel = UIManager.Instance.GetPanel("victory");
        if (panel == null) return;
        victoryRemark remark = panel.GetComponentInChildren<victoryRemark>(true);
        if (remark == null) return;
        LastShownTotal = Mathf.Max(0, amount);
        remark.ApplyLandedScore(LastShownTotal);
    }

    /// <summary>本局得分栏：过关爆炸剩余块按基数滚动加上，动画跟之前飞分同一套。</summary>
    void PlaySlotBurstAdd(victoryRemark remark, int burst)
    {
        if (remark == null || remark.SocreText == null || burst <= 0)
        {
            HideImmediate();
            return;
        }

        int from = LastShownTotal;
        int to = from + burst;
        LastShownTotal = to;
        remark.ApplyLandedScore(from);

        Vector2 dest = ResolveHudStartLocal(remark.SocreText.rectTransform);
        plusLabel.DOKill();
        plusLabel.rectTransform.DOKill();
        plusGroup.DOKill();
        plusLabel.gameObject.SetActive(true);
        plusLabel.text = "+" + burst;
        plusLabel.color = PlusColor;
        plusGroup.alpha = 1f;
        plusLabel.rectTransform.anchoredPosition = dest + new Vector2(90f, 48f);
        plusLabel.rectTransform.localScale = Vector3.one * 0.4f;
        PlayFlySfx(FlySfx.Plus, true);

        float shown = from;
        Sequence add = DOTween.Sequence().SetUpdate(true);
        add.Append(plusLabel.rectTransform.DOScale(1f, 0.22f).SetEase(Ease.OutBack));
        add.AppendCallback(() => PlayFlySfx(FlySfx.Roll, true));
        add.Append(DOTween.To(
                () => shown,
                x =>
                {
                    shown = x;
                    remark.ApplyLandedScore(Mathf.RoundToInt(x));
                },
                to,
                RollDuration)
            .SetEase(Ease.OutCubic)
            .SetUpdate(true));
        add.Join(plusLabel.rectTransform.DOAnchorPos(dest + new Vector2(90f, 110f), RollDuration)
            .SetEase(Ease.OutQuad));
        add.Join(plusGroup.DOFade(0f, RollDuration).SetEase(Ease.InQuad));
        add.AppendCallback(() => PlayFlySfx(FlySfx.Punch, true));
        add.Append(remark.SocreText.transform.DOPunchScale(Vector3.one * 0.12f, 0.35f, 6, 0.6f));
        add.OnComplete(() =>
        {
            pendingBurstBonus = 0;
            HideImmediate();
        });
    }

    void DimHudScoreDigits()
    {
        RestoreHudScoreDigits();
        hudScoreLabel = LevelScorePanel.TryGetScoreLabel();
        if (hudScoreLabel == null) return;

        hudScoreColor = hudScoreLabel.color;
        hudScoreLabel.DOKill();
        hudScoreLabel.DOFade(0f, 0.12f).SetUpdate(true);
    }

    void RestoreHudScoreDigits()
    {
        if (hudScoreLabel == null) return;
        hudScoreLabel.DOKill();
        hudScoreLabel.color = hudScoreColor;
        hudScoreLabel = null;
    }

    void StopAndRestoreHud()
    {
        if (centerLabel != null)
            centerLabel.gameObject.SetActive(true);
        pendingBurstBonus = 0;
        if (seq != null && seq.IsActive())
            seq.Kill();
        seq = null;
        RestoreHudScoreDigits();
        RestoreHudSkillRemain();
    }

    void HideImmediate()
    {
        if (centerLabel != null)
        {
            centerLabel.DOKill();
            centerLabel.rectTransform.DOKill();
            centerLabel.text = "0";
            centerLabel.gameObject.SetActive(true);
        }
        if (plusLabel != null)
        {
            plusLabel.DOKill();
            plusLabel.rectTransform.DOKill();
            plusLabel.gameObject.SetActive(false);
        }
        if (plusGroup != null)
            plusGroup.DOKill();
        if (flyNumberRt != null)
        {
            flyNumberRt.DOKill();
            flyNumberRt.gameObject.SetActive(false);
        }
        if (flyGroup != null)
            flyGroup.DOKill();
        if (rootGroup != null)
        {
            rootGroup.DOKill();
            rootGroup.alpha = 0f;
        }
        if (canvas != null)
            canvas.gameObject.SetActive(false);
    }

    void EnsureUi()
    {
        if (canvas != null) return;

        var root = new GameObject("VictoryScoreFlyCanvas");
        root.transform.SetParent(transform, false);

        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        canvas.pixelPerfect = false;

        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasRt = root.GetComponent<RectTransform>();
        rootGroup = root.AddComponent<CanvasGroup>();
        rootGroup.blocksRaycasts = false;
        rootGroup.interactable = false;

        flyNumber = BuildFlyNumber(root.transform);
        flyNumberRt = flyNumber.rectTransform;
        flyGroup = flyNumber.GetComponent<CanvasGroup>();
        centerLabel = BuildCenterLabel(root.transform);
        plusLabel = BuildPlusLabel(root.transform);
        plusGroup = plusLabel.GetComponent<CanvasGroup>();
    }

    Text BuildFlyNumber(Transform parent)
    {
        var go = new GameObject("FlyScoreNumber", typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(parent, false);
        var cg = go.GetComponent<CanvasGroup>();
        cg.blocksRaycasts = false;

        var text = go.AddComponent<Text>();
        UiNumberFont.Apply(text);
        text.fontSize = 32;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.text = "0";

        var rt = text.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(240f, 80f);
        return text;
    }

    Text BuildCenterLabel(Transform parent)
    {
        var go = new GameObject("CenterScore", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<Text>();
        UiNumberFont.Apply(text);
        text.fontSize = 96;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.text = "0";

        var outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.65f);
        outline.effectDistance = new Vector2(3f, -3f);

        var rt = text.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(640f, 220f);
        rt.anchoredPosition = Vector2.zero;
        return text;
    }

    Text BuildPlusLabel(Transform parent)
    {
        var go = new GameObject("PlusScore", typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(parent, false);
        var cg = go.GetComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        var text = go.AddComponent<Text>();
        UiNumberFont.Apply(text);
        text.fontSize = 56;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = PlusColor;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.text = "+0";

        var outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.55f);
        outline.effectDistance = new Vector2(2f, -2f);

        var rt = text.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(280f, 100f);
        return text;
    }

    enum FlySfx
    {
        Whoosh,
        Plus,
        Roll,
        Punch,
        Drop
    }

    static void PlayFlySfx(FlySfx kind, bool gold)
    {
        try
        {
            var mm = MusicManager.Instance;
            if (mm == null) return;
            switch (kind)
            {
                case FlySfx.Whoosh: mm.ScoreFlyWhoosh(gold); break;
                case FlySfx.Plus: mm.ScoreFlyPlus(gold); break;
                case FlySfx.Roll: mm.ScoreFlyRoll(gold); break;
                case FlySfx.Punch: mm.ScoreFlyPunch(gold); break;
                case FlySfx.Drop: mm.ScoreFlyDrop(); break;
            }
        }
        catch
        {
            // 音效缺失时不打断动画
        }
    }

    void OnDestroy()
    {
        StopAndRestoreHud();
        if (instance == this)
            instance = null;
    }
}
