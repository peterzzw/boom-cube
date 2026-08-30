// SPDX-License-Identifier: MIT
using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 通关金币：中心从 0 起 → 本场金币飞入 → 剩余技能换成金币再飞入 → 中心数字留在最上层。
/// 成功界面落下后，该数字飞进「获得金币」；落地后加进总余额并变灰。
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
    Text hudSkillRemainLabel;
    Color hudSkillRemainColor = Color.white;
    string hudSkillRemainText = "0";
    Text hudGoldLabel;
    Color hudGoldColor = Color.white;
    CanvasGroup flyGroup;
    CanvasGroup plusGroup;
    Action pendingReady;
    int pendingSkillGold;
    bool pendingCommit;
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

    /// <summary>J / 正式通关：播完金币结算后把中心数字留在最上层，再出成功界面。</summary>
    public static void PlayKeepThenShowVictory()
    {
        if (instance == null) Bootstrap();
        int runGold = GoldWallet.GetRun();
        int skillGold = SkillLoadout.GetRemainingGoldValue();
        if (runGold <= 0 && skillGold <= 0)
            runGold = DemoScoreIfZero;
        instance.PlayInternal(runGold, skillGold, keepCenter: true, commitOnLand: false, onReady: () =>
        {
            if (UIManager.Instance != null)
                UIManager.Instance.ShowOnly("victory");
        });
    }

    /// <summary>J 预览：用本场金币；若还是 0 则用演示数，方便看动画。</summary>
    public static void PlayPreview()
    {
        PlayKeepThenShowVictory();
    }

    public static void PlayThenShowVictory(Action extraBeforePanel)
    {
        if (instance == null) Bootstrap();
        int runGold = GoldWallet.GetRun();
        int skillGold = EndlessMode.Active ? 0 : SkillLoadout.GetRemainingGoldValue();
        instance.PlayInternal(runGold, skillGold, keepCenter: true, commitOnLand: !EndlessMode.Active, onReady: () =>
        {
            extraBeforePanel?.Invoke();
            if (UIManager.Instance != null)
                UIManager.Instance.ShowOnly("victory");
        });
    }

    void PlayInternal(int runGold, int skillGold, bool keepCenter, bool commitOnLand, Action onReady)
    {
        EnsureUi();
        StopAndRestoreHud();
        pendingReady = onReady;
        pendingSkillGold = Mathf.Max(0, skillGold);
        pendingCommit = commitOnLand;
        runGold = Mathf.Max(0, runGold);
        skillGold = pendingSkillGold;
        int earned = runGold + skillGold;

        canvas.sortingOrder = 32000;

        canvas.gameObject.SetActive(true);
        rootGroup.alpha = 1f;
        plusLabel.gameObject.SetActive(false);
        plusLabel.text = "+" + (runGold > 0 ? runGold : skillGold);
        plusLabel.color = PlusColor;
        plusGroup.alpha = 1f;
        plusLabel.rectTransform.anchoredPosition = new Vector2(130f, 70f);
        plusLabel.rectTransform.localScale = Vector3.one * 0.4f;

        centerLabel.gameObject.SetActive(true);
        centerLabel.text = "0";
        centerLabel.color = Color.white;
        centerLabel.rectTransform.anchoredPosition = Vector2.zero;
        centerLabel.rectTransform.localScale = Vector3.one * 0.45f;

        bool doRunGold = runGold > 0;
        bool doSkillGold = skillGold > 0;

        Text goldLabel = LevelScorePanel.TryGetGoldHudLabel();
        RectTransform goldFrom = goldLabel != null
            ? goldLabel.rectTransform
            : LevelScorePanel.TryGetGoldHudIconRect();
        Vector2 startLocal = ResolveHudStartLocal(goldFrom);
        flyNumber.fontSize = goldLabel != null ? goldLabel.fontSize : 32;
        UiNumberFont.Apply(flyNumber);
        flyNumber.text = runGold.ToString();
        flyNumberRt.gameObject.SetActive(doRunGold);
        flyNumberRt.anchoredPosition = startLocal;
        flyNumberRt.localScale = Vector3.one;
        flyGroup.alpha = doRunGold ? 1f : 0f;

        DimHudGoldDigits();

        float shown = 0f;
        seq = DOTween.Sequence().SetUpdate(true);
        seq.Append(centerLabel.rectTransform.DOScale(1f, 0.28f).SetEase(Ease.OutBack));

        if (doRunGold)
        {
            seq.AppendCallback(() => PlayFlySfx(FlySfx.Whoosh, true));
            seq.Append(flyNumberRt.DOAnchorPos(Vector2.zero, FlyDuration).SetEase(Ease.InOutCubic));
            seq.Join(flyNumberRt.DOScale(2.2f, FlyDuration).SetEase(Ease.OutQuad));
            seq.AppendCallback(() =>
            {
                plusLabel.gameObject.SetActive(true);
                plusLabel.text = "+" + runGold;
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
                    runGold,
                    RollDuration)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true));
            seq.Join(plusLabel.rectTransform.DOAnchorPosY(140f, RollDuration).SetEase(Ease.OutQuad));
            seq.Join(plusGroup.DOFade(0f, RollDuration).SetEase(Ease.InQuad));
            seq.AppendCallback(() => PlayFlySfx(FlySfx.Punch, true));
            seq.Append(centerLabel.rectTransform.DOPunchScale(Vector3.one * 0.12f, 0.35f, 6, 0.6f));
        }

        if (doSkillGold)
        {
            seq.AppendInterval(0.22f);
            seq.AppendCallback(() =>
            {
                PrepareSkillGoldFly(skillGold);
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
                plusLabel.text = "+" + skillGold;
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
                    earned,
                    RollDuration)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true));
            seq.Join(plusLabel.rectTransform.DOAnchorPosY(140f, RollDuration).SetEase(Ease.OutQuad));
            seq.Join(plusGroup.DOFade(0f, RollDuration).SetEase(Ease.InQuad));
            seq.AppendCallback(() => PlayFlySfx(FlySfx.Punch, true));
            seq.Append(centerLabel.rectTransform.DOPunchScale(Vector3.one * 0.12f, 0.35f, 6, 0.6f));
        }

        LastShownTotal = earned;

        if (keepCenter)
        {
            seq.AppendInterval(0.28f);
            seq.AppendCallback(() =>
            {
                if (flyNumberRt != null)
                    flyNumberRt.gameObject.SetActive(false);
                if (plusLabel != null)
                    plusLabel.gameObject.SetActive(false);
                RestoreHudGoldDigits();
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
                RestoreHudGoldDigits();
                RestoreHudSkillRemain();
            });
        }

        Debug.Log($"[VictoryScoreFlyFx] 金币结算 本场={runGold} 技能={skillGold} 合计={earned} commit={commitOnLand}");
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

    /// <summary>成功界面落地后，中心数字落到「获得金币」栏。</summary>
    public static void DropIntoScoreSlot()
    {
        if (instance == null) return;
        instance.DropIntoScoreSlotInternal();
    }

    void DropIntoScoreSlotInternal()
    {
        if (centerLabel == null || canvas == null || !canvas.gameObject.activeSelf)
        {
            ApplySlotGoldImmediate(LastShownTotal);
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
            ApplySlotGoldImmediate(LastShownTotal);
            HideImmediate();
            return;
        }

        if (remark.SocreText != null)
            remark.SocreText.text = "";

        Vector2 dest = ResolveHudStartLocal(slot);
        centerLabel.rectTransform.DOKill();
        PlayFlySfx(FlySfx.Drop, true);
        Sequence land = DOTween.Sequence().SetUpdate(true);
        land.Append(centerLabel.rectTransform.DOAnchorPos(dest, 0.5f).SetEase(Ease.InCubic));
        land.Join(centerLabel.rectTransform.DOScale(0.28f, 0.5f).SetEase(Ease.InQuad));
        land.Append(centerLabel.rectTransform.DOPunchScale(Vector3.one * 0.1f, 0.16f, 4, 0.55f));
        land.OnComplete(() =>
        {
            FinishGoldLand(remark);
            if (centerLabel != null)
            {
                centerLabel.DOKill();
                centerLabel.rectTransform.DOKill();
                centerLabel.gameObject.SetActive(false);
            }
            HideImmediate();
        });
    }

    static void ApplySlotGoldImmediate(int amount)
    {
        if (UIManager.Instance == null) return;
        GameObject panel = UIManager.Instance.GetPanel("victory");
        if (panel == null) return;
        victoryRemark remark = panel.GetComponentInChildren<victoryRemark>(true);
        if (remark == null) return;
        LastShownTotal = Mathf.Max(0, amount);
        FinishGoldLand(remark);
    }

    static void FinishGoldLand(victoryRemark remark)
    {
        if (remark != null)
            remark.ApplyLandedScore(LastShownTotal);

        if (instance != null && instance.pendingCommit)
        {
            instance.pendingCommit = false;
            GoldWallet.CommitRunWithBonus(instance.pendingSkillGold);
            VictoryPanelStyle.RefreshGoldBalance(GoldWallet.Get());
        }

        if (remark != null && remark.SocreText != null)
        {
            TextMeshProUGUI earned = remark.SocreText;
            DOVirtual.DelayedCall(0.12f, () => VictoryPanelStyle.GrayEarnedGold(earned)).SetUpdate(true);
        }
    }

    void DimHudGoldDigits()
    {
        RestoreHudGoldDigits();
        hudGoldLabel = LevelScorePanel.TryGetGoldHudLabel();
        if (hudGoldLabel == null) return;

        hudGoldColor = hudGoldLabel.color;
        hudGoldLabel.DOKill();
        hudGoldLabel.DOFade(0f, 0.12f).SetUpdate(true);
    }

    void RestoreHudGoldDigits()
    {
        if (hudGoldLabel == null) return;
        hudGoldLabel.DOKill();
        hudGoldLabel.color = hudGoldColor;
        hudGoldLabel = null;
    }

    void StopAndRestoreHud()
    {
        if (centerLabel != null)
            centerLabel.gameObject.SetActive(true);
        if (seq != null && seq.IsActive())
            seq.Kill();
        seq = null;
        RestoreHudGoldDigits();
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
