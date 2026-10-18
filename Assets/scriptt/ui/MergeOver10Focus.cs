// SPDX-License-Identifier: MIT
using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 普通分数块合并面值大于 50：数字高亮后飞到 Y=15 晃一下再弹局内升级（金币块不触发）；
/// 确定后飞回、加绿框且不再被吸走，继续本局，不进关卡页。其它块不隐藏。
/// </summary>
public static class MergeOver10Focus
{
    public const string TweenId = "MergeOver10";
    public const int Threshold = 50;
    const float FlyY = 15f;
    const float FlyAccelSec = 0.72f;
    const float FlyBrakeSec = 0.28f;
    const float FlyOvershoot = 1.2f;
    const float ShakeSec = 1f;
    const float FlyHomeSec = 0.42f;

    public static bool IsHolding { get; private set; }

    static readonly List<GameObject> hotBlocks = new List<GameObject>();
    static readonly Dictionary<GameObject, Vector3> homePos = new Dictionary<GameObject, Vector3>();
    static Action pendingContinue;

    public static bool TryPlay(
        IList<GameObject> cores,
        Dictionary<GameObject, int> absorbByCore,
        Action onContinue)
    {
        if (IsHolding || onContinue == null)
            return false;
        if (!ChapterUtil.UsesClearHpPresets)
            return false;
        if (Chapter2SectionComplete.IsOpen || Chapter2UpgradeUi.IsOpen)
            return false;

        var hot = CollectHot(cores, absorbByCore);
        if (hot.Count == 0)
            return false;

        IsHolding = true;
        pendingContinue = onContinue;
        StatusContant.GAMESTATUS = 2;
        DOTween.Kill("LandingFallback");
        DOTween.Kill(TweenId);
        CaptureHomes(hot);
        HintOverlayAudio.Pause();
        BlockFaceDigit.SetOver10GlowPeak(hot);

        Sequence seq = DOTween.Sequence().SetUpdate(true).SetId(TweenId);
        seq.AppendCallback(MergeOver10Sfx.PlayFlyUp);
        seq.Append(FlyToPeak());
        seq.Append(ShakeAtPeak());
        seq.AppendCallback(() => Chapter2UpgradeUi.ShowInRun(FlyHomeThenFinish));
        return true;
    }

    static void CaptureHomes(List<GameObject> hot)
    {
        hotBlocks.Clear();
        homePos.Clear();
        for (int i = 0; i < hot.Count; i++)
        {
            GameObject b = hot[i];
            if (b == null)
                continue;
            hotBlocks.Add(b);
            homePos[b] = b.transform.position;
        }
    }

    static Vector3 PeakPos(GameObject b)
    {
        Vector3 p = homePos.TryGetValue(b, out Vector3 home) ? home : b.transform.position;
        return new Vector3(p.x, FlyY, p.z);
    }

    static Tween FlyToPeak()
    {
        Sequence fly = DOTween.Sequence().SetUpdate(true);
        bool any = false;
        for (int i = 0; i < hotBlocks.Count; i++)
        {
            GameObject b = hotBlocks[i];
            if (b == null)
                continue;
            any = true;
            Transform t = b.transform;
            DOTween.Kill(t, false);
            Vector3 peak = PeakPos(b);
            Vector3 overshoot = peak + Vector3.up * FlyOvershoot;
            Sequence one = DOTween.Sequence().SetUpdate(true);
            one.Append(t.DOMove(overshoot, FlyAccelSec).SetEase(Ease.InCubic).SetUpdate(true));
            one.Append(t.DOMove(peak, FlyBrakeSec).SetEase(Ease.OutBack).SetUpdate(true));
            fly.Join(one);
        }
        if (!any)
            fly.AppendInterval(0.01f);
        return fly;
    }

    static Tween ShakeAtPeak()
    {
        Sequence shake = DOTween.Sequence().SetUpdate(true);
        bool any = false;
        for (int i = 0; i < hotBlocks.Count; i++)
        {
            GameObject b = hotBlocks[i];
            if (b == null)
                continue;
            any = true;
            Transform t = b.transform;
            Vector3 peak = PeakPos(b);
            t.position = peak;
            shake.Join(
                t.DOShakePosition(ShakeSec, new Vector3(0.38f, 0.16f, 0.38f), 20, 90f, false, true)
                    .SetUpdate(true)
                    .OnComplete(() =>
                    {
                        if (b != null)
                            b.transform.position = peak;
                    }));
        }
        if (!any)
            shake.AppendInterval(0.01f);
        return shake;
    }

    static void FlyHomeThenFinish()
    {
        DOTween.Kill(TweenId);
        MergeOver10Sfx.PlayFlyHome();
        Sequence seq = DOTween.Sequence().SetUpdate(true).SetId(TweenId);
        bool any = false;
        for (int i = 0; i < hotBlocks.Count; i++)
        {
            GameObject b = hotBlocks[i];
            if (b == null || !homePos.TryGetValue(b, out Vector3 home))
                continue;
            any = true;
            Transform t = b.transform;
            DOTween.Kill(t, false);
            seq.Join(t.DOMove(home, FlyHomeSec).SetEase(Ease.InCubic).SetUpdate(true));
        }
        if (!any)
            seq.AppendInterval(0.01f);
        seq.OnComplete(FinishHold);
    }

    static void SnapHomes()
    {
        for (int i = 0; i < hotBlocks.Count; i++)
        {
            GameObject b = hotBlocks[i];
            if (b == null || !homePos.TryGetValue(b, out Vector3 home))
                continue;
            DOTween.Kill(b.transform, false);
            b.transform.position = home;
        }
    }

    static List<GameObject> CollectHot(IList<GameObject> cores, Dictionary<GameObject, int> absorbByCore)
    {
        var hot = new List<GameObject>();
        var seen = new HashSet<GameObject>();
        if (absorbByCore != null)
        {
            foreach (var kv in absorbByCore)
            {
                if (kv.Key == null || kv.Value <= Threshold || !IsOrdinaryScoreCore(kv.Key) || !seen.Add(kv.Key))
                    continue;
                hot.Add(kv.Key);
            }
        }
        if (cores == null)
            return hot;
        for (int i = 0; i < cores.Count; i++)
        {
            GameObject b = cores[i];
            if (b == null || !seen.Add(b))
                continue;
            Cube cube = b.GetComponent<Cube>();
            if (cube != null && cube.faceDigit > Threshold && IsOrdinaryScoreCore(b))
                hot.Add(b);
        }
        return hot;
    }

    static bool IsOrdinaryScoreCore(GameObject b)
    {
        if (b == null || GameUtils.IsGoldClearBlock(b))
            return false;
        Cube cube = b.GetComponent<Cube>();
        if (cube == null || cube.mergeLocked)
            return false;
        if (cube.goldCoinStamped || cube.houseStamped || cube.goldRecycleStamped)
            return false;
        return true;
    }

    static void FinishHold()
    {
        SnapHomes();
        BlockFaceDigit.RestoreOver10Glow(hotBlocks);
        BlockFaceDigit.ApplyMergeLock(hotBlocks);
        HintOverlayAudio.Resume();
        Action done = pendingContinue;
        pendingContinue = null;
        hotBlocks.Clear();
        homePos.Clear();
        IsHolding = false;
        done?.Invoke();
    }

    public static void Abort()
    {
        if (!IsHolding)
            return;
        DOTween.Kill(TweenId);
        MergeOver10Sfx.Stop();
        BlockFaceDigit.KillOver10Glow();
        SnapHomes();
        BlockFaceDigit.RestoreOver10Glow(hotBlocks);
        pendingContinue = null;
        hotBlocks.Clear();
        homePos.Clear();
        IsHolding = false;
        Chapter2UpgradeUi.AbortInRun();
        HintOverlayAudio.Resume();
    }
}
