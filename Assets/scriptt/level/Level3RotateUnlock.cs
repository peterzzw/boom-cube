// SPDX-License-Identifier: MIT
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 第 3 关：第一次消除结束后右转视角，再弹窗解锁左右旋转。
/// 解锁前只出竖板；解锁后 3–5 个竖板、再 3–5 个侧墙，循环。
/// </summary>
public static class Level3RotateUnlock
{
    const string TweenId = "Level3RotateUnlock";
    static readonly float[] BeforeUnlockWeights = { 0f, 1f, 0f };
    const int AxisPlate = 2;
    const int AxisWall = 3;

    public static bool Unlocked { get; private set; }
    public static bool IsBlocking { get; private set; }

    static bool sawClear;
    static bool started;
    static int streakAxis;
    static int streakLeft;

    public static void Reset()
    {
        DOTween.Kill(TweenId);
        Unlocked = false;
        IsBlocking = false;
        sawClear = false;
        started = false;
        streakAxis = 0;
        streakLeft = 0;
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
        if (!Unlocked)
        {
            weights = BeforeUnlockWeights;
            return true;
        }
        if (streakLeft <= 0)
        {
            streakAxis = streakAxis == AxisPlate ? AxisWall : AxisPlate;
            streakLeft = Random.Range(3, 6);
        }
        forcedAxis = streakAxis;
        streakLeft--;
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
        streakAxis = 0;
        streakLeft = 0;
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
