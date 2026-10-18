// SPDX-License-Identifier: MIT
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 第 4 关（旋转教学）：第一次消除结束后右转视角，再弹窗解锁左右旋转。
/// 解锁前只出竖板（X）。旋转结束后下一块立刻改成侧墙（Z），
/// 之后每次消除链结束再在 X / Z 之间换一次。
/// </summary>
public static class Level3RotateUnlock
{
    const string TweenId = "Level3RotateUnlock";
    const int AxisPlate = 2;
    const int AxisWall = 3;

    public static bool Unlocked { get; private set; }
    public static bool IsBlocking { get; private set; }

    static bool sawClear;
    static bool started;
    static int spawnAxis;

    public static void Reset()
    {
        DOTween.Kill(TweenId);
        Unlocked = false;
        IsBlocking = false;
        sawClear = false;
        started = false;
        spawnAxis = 0;
    }

    /// <summary>已解锁后，一次消除链结束就切换下一块的朝向。</summary>
    public static void AdvanceAxisAfterClear()
    {
        if (!ChapterUtil.IsChapter1Level3 || !Unlocked)
            return;
        spawnAxis = spawnAxis == AxisWall ? AxisPlate : AxisWall;
    }

    public static void NotifyLineClear()
    {
        if (!ChapterUtil.IsChapter1Level3 || Unlocked)
            return;
        sawClear = true;
    }

    /// <summary>消除链结束：拦截下一块生成，先右转再弹窗。</summary>
    public static bool TryBeginAfterClear()
    {
        if (!ChapterUtil.IsChapter1Level3 || Unlocked || started || !sawClear)
            return false;
        if (StatusContant.FLAG == 2 || StatusContant.UPDATEFLAG == 2)
            return false;
        started = true;
        IsBlocking = true;
        InputStatus.SetAll(false);
        PlayerController pc = PlayerController.Instance;
        if (pc != null)
            pc.clearTutorialPauseAutoFall = true;
        if (pc != null)
            pc.RotateViewRight(ShowHint);
        else
            ShowHint();
        return true;
    }

    public static bool TryGetSpawn(out int forcedAxis, out float[] weights)
    {
        forcedAxis = 0;
        weights = null;
        if (!ChapterUtil.IsChapter1Level3)
            return false;
        forcedAxis = Unlocked ? spawnAxis : AxisPlate;
        if (forcedAxis != AxisPlate && forcedAxis != AxisWall)
            forcedAxis = AxisPlate;
        return true;
    }

    static void ShowHint()
    {
        Level2ClearHintUi.Show(
            OnHintClosed,
            "Level3_Rotate_Body",
            "按 {0} {1} 左右旋转平台，方便摆放侧墙型方块。",
            true,
            0.4f,
            "roteleft", "roteright");
    }

    static void OnHintClosed()
    {
        Level2KeysIntroUi.AppendRotateKeys(Finish);
        DOVirtual.DelayedCall(1.4f, () =>
        {
            if (IsBlocking && !Unlocked)
                Finish();
        }).SetUpdate(true).SetId(TweenId);
    }

    static void Finish()
    {
        if (Unlocked)
            return;
        Unlocked = true;
        spawnAxis = AxisWall;
        IsBlocking = false;
        InputStatus.SetAll(true);
        Level2KeysIntroUi.ShowSettingsGear();
        PlayerController pc = PlayerController.Instance;
        if (pc != null)
        {
            pc.clearTutorialPauseAutoFall = false;
            pc.SpawnNextFallingGroup();
        }
    }
}
