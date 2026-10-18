// SPDX-License-Identifier: MIT
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 第 1 关：开局只露前排；达到 30 分且消除/连消结束后，第二排墙高亮再砸落，然后弹窗教前后移动。
/// 第 3 关：每消除 10 个方块解锁一排（连消累计）；第三排打开时俯仰到 30° 并弹窗教俯视/仰视。
/// </summary>
public static class Level2StageReveal
{
    public const int UnlockScore = 30;
    public const int AllRowsScoreCap = 100;
    public const int CubesPerWall = 10;
    public const float ThirdRowPitch = 30f;
    const float DepthPad = 0.55f;
    const int BoardMin = -4;
    const int BoardMax = 5;
    const int MaxPlayRows = 10;
    const string TweenId = "Level2StageReveal";

    public static bool ForwardBackUnlocked { get; private set; }
    public static bool LookUnlocked { get; private set; }
    public static bool IsBlocking { get; private set; }
    public static float VisibleRowsAnim { get; private set; } = 1f;

    /// <summary>第一关 30 分解锁第二排前：连消/多消封顶，避免一次过关。</summary>
    public static bool CapsScoreUntilSecondRow =>
        ChapterUtil.IsChapter1Level1 && !ForwardBackUnlocked;

    /// <summary>第三关：墙还在砸落时先记下通关，等最后一面墙动画完再结算。</summary>
    public static bool ShouldHoldVictory =>
        ChapterUtil.IsChapter1Level2Only
        && (rowDropBusy || pendingUnlocks > 0 || Level2RowWalls.HasRemaining());

    public static int ActiveScoreCap =>
        ChapterUtil.IsChapter1Level2Only ? AllRowsScoreCap : UnlockScore;

    public static bool AllRowsUnlocked =>
        Mathf.RoundToInt(VisibleRowsAnim) >= MaxPlayRows
        || !Level2RowWalls.HasRemaining();

    public static int ClampPreUnlockGain(int current, int gained)
    {
        if (!CapsScoreUntilSecondRow || gained <= 0)
            return gained;
        int room = ActiveScoreCap - current;
        if (room <= 0)
            return 0;
        return Mathf.Min(gained, room);
    }

    /// <summary>封顶前连消会超过上限时，去掉连消倍数，只记普通消除。</summary>
    public static int ResolvePreUnlockCombo(int combo, int current, int comboGained)
    {
        if (!CapsScoreUntilSecondRow || combo <= 1)
            return combo;
        if (current >= ActiveScoreCap)
            return combo;
        if (current + Mathf.Max(0, comboGained) > ActiveScoreCap)
            return 1;
        return combo;
    }

    static bool started;
    static bool hintShown;
    static bool pendingDrop;
    static bool lookHintShown;
    static bool lookUnlockBusy;
    static bool rowDropBusy;
    static bool unlockedThisChain;
    static int pendingUnlocks;
    static int pendingCubes;
    static int lastClearRowFromFront;
    static bool hasClearRow;

    public static void Reset()
    {
        DOTween.Kill(TweenId);
        DOTween.Kill(TweenId + "Hint");
        Level2RowWalls.Clear();
        ForwardBackUnlocked = false;
        LookUnlocked = false;
        IsBlocking = false;
        started = false;
        hintShown = false;
        pendingDrop = false;
        lookHintShown = false;
        lookUnlockBusy = false;
        rowDropBusy = false;
        unlockedThisChain = false;
        pendingUnlocks = 0;
        pendingCubes = 0;
        lastClearRowFromFront = 0;
        hasClearRow = false;
        VisibleRowsAnim = 1f;
    }

    public static void BeginForLevel()
    {
        Reset();
        if (!ChapterUtil.IsChapter1Level2)
            return;
        VisibleRowsAnim = 1f;
        if (ChapterUtil.IsChapter1Level2Only)
            ForwardBackUnlocked = true;
    }

    public static void NotifyScore(int score)
    {
        if (!ChapterUtil.IsChapter1Level1 || started)
            return;
        if (score < UnlockScore)
            return;
        if (Level2KeysIntroUi.IsBlocking)
            return;
        if (StatusContant.FLAG == 2 || StatusContant.UPDATEFLAG == 2)
            return;
        started = true;
        pendingDrop = true;
        if (!IsClearBusy())
            BeginUnlock();
    }

    public static void NotifyLineClear(IList<GameObject> blocks)
    {
        if (!ChapterUtil.IsChapter1Level2Only)
            return;
        if (StatusContant.UPDATEFLAG == 2)
            return;
        if (StatusContant.FLAG == 2 && !ShouldHoldVictory)
            return;

        int n = 0;
        if (blocks != null)
        {
            for (int i = 0; i < blocks.Count; i++)
            {
                if (blocks[i] != null)
                    n++;
            }
        }
        pendingCubes += n;
        int add = pendingCubes / CubesPerWall;
        pendingCubes %= CubesPerWall;
        pendingUnlocks += add;

        int row = RowFromBlocks(blocks);
        if (row >= 0)
        {
            lastClearRowFromFront = row;
            hasClearRow = true;
        }
    }

    /// <summary>消除链（含连消）结束后：第一关砸第二排墙；第三关按每 10 块解锁。</summary>
    public static void OnClearChainEnded()
    {
        if (ChapterUtil.IsChapter1Level2Only)
        {
            BeginLevel2UnlockQueue();
            return;
        }
        if (!ChapterUtil.IsChapter1Level1 || !pendingDrop || hintShown)
            return;
        if (IsBlocking)
            return;
        if (StatusContant.FLAG == 2 || StatusContant.UPDATEFLAG == 2)
            return;
        BeginUnlock();
    }

    static bool IsClearBusy()
    {
        PlayerController pc = PlayerController.Instance;
        if (pc != null && pc.IsInClearFallChain)
            return true;
        return StatusContant.GAMESTATUS == 2;
    }

    static void BeginUnlock()
    {
        if (!pendingDrop || hintShown)
            return;
        pendingDrop = false;
        IsBlocking = true;
        InputStatus.SetAll(false);
        PlayerController pc = PlayerController.Instance;
        if (pc != null)
            pc.clearTutorialPauseAutoFall = true;

        DOTween.Kill(TweenId);
        VisibleRowsAnim = 1f;
        Level2RowWalls.PlaySecondRowUnlock(() =>
        {
            if (!started || hintShown)
                return;
            VisibleRowsAnim = 2f;
            PlayerController.Instance?.SnapFallingPieceToSecondRow();
            ShowFrontBackHint();
        });
        DOVirtual.DelayedCall(2.4f, () =>
        {
            if (IsBlocking && !hintShown)
            {
                VisibleRowsAnim = 2f;
                PlayerController.Instance?.SnapFallingPieceToSecondRow();
                ShowFrontBackHint();
            }
        }).SetUpdate(true).SetId(TweenId + "Hint");
    }

    static void BeginLevel2UnlockQueue()
    {
        if (rowDropBusy || lookUnlockBusy)
            return;
        if (Level2ClearHintUi.IsVisible)
            return;
        if (StatusContant.UPDATEFLAG == 2)
            return;
        if (ScoreReachedGoal())
            pendingUnlocks = Mathf.Max(pendingUnlocks, RemainingWallCount());
        if (pendingUnlocks <= 0)
        {
            if (IsBlocking)
                FinishLevel2Queue();
            else
                TryFlushHeldVictory();
            return;
        }
        if (StatusContant.FLAG == 2 && !ScoreReachedGoal())
            return;
        unlockedThisChain = false;
        int nextWall = Mathf.RoundToInt(VisibleRowsAnim);
        if (nextWall >= MaxPlayRows || !Level2RowWalls.HasRow(nextWall))
        {
            pendingUnlocks = 0;
            FinishLevel2Queue();
            return;
        }
        PausePlay();
        UnlockNextLevel2Row();
    }

    static int RemainingWallCount()
    {
        int n = 0;
        int row = Mathf.RoundToInt(VisibleRowsAnim);
        while (row < MaxPlayRows && Level2RowWalls.HasRow(row))
        {
            n++;
            row++;
        }
        return n;
    }

    static bool ScoreReachedGoal()
    {
        if (Score2Manager.Instance == null)
            return false;
        if (Score2Manager.Instance.HasPendingVictory)
            return true;
        int goal = LevelGoalUtil.GetTargetScore();
        return goal > 0 && Score2Manager.Instance.LogicalScore >= goal;
    }

    static void TryFlushHeldVictory()
    {
        if (!ChapterUtil.IsChapter1Level2Only)
            return;
        if (rowDropBusy || pendingUnlocks > 0 || Level2RowWalls.HasRemaining())
            return;
        Score2Manager.Instance?.FlushPendingVictory();
    }

    static void UnlockNextLevel2Row()
    {
        if (rowDropBusy)
            return;
        int nextWall = Mathf.RoundToInt(VisibleRowsAnim);
        if (pendingUnlocks <= 0 || nextWall >= MaxPlayRows || !Level2RowWalls.HasRow(nextWall))
        {
            pendingUnlocks = 0;
            FinishLevel2Queue();
            return;
        }

        pendingUnlocks--;
        bool thirdRow = nextWall == 2 && !lookHintShown;
        rowDropBusy = true;
        Level2RowWalls.DropRow(nextWall, () =>
        {
            if (!rowDropBusy)
                return;
            rowDropBusy = false;
            unlockedThisChain = true;
            VisibleRowsAnim = nextWall + 1;
            if (thirdRow)
                BeginLookUnlock();
            else
                UnlockNextLevel2Row();
        });
        DOVirtual.DelayedCall(2.4f, () =>
        {
            if (!rowDropBusy)
                return;
            rowDropBusy = false;
            unlockedThisChain = true;
            VisibleRowsAnim = nextWall + 1;
            if (thirdRow)
                BeginLookUnlock();
            else
                UnlockNextLevel2Row();
        }).SetUpdate(true).SetId(TweenId);
    }

    static void FinishLevel2Queue()
    {
        if (unlockedThisChain)
            ApplyClearedSpawnRow();
        if (Level2ClearHintUi.IsVisible || lookUnlockBusy)
            return;
        ResumePlay();
        TryFlushHeldVictory();
    }

    static void BeginLookUnlock()
    {
        if (LookUnlocked)
        {
            UnlockNextLevel2Row();
            return;
        }
        if (lookUnlockBusy)
            return;
        lookUnlockBusy = true;
        lookHintShown = true;
        if (unlockedThisChain)
            ApplyClearedSpawnRow();
        PlayerController pc = PlayerController.Instance;
        if (pc != null)
        {
            pc.AnimateViewPitchTo(ThirdRowPitch, 0.35f, ShowLookHint);
            return;
        }
        ShowLookHint();
    }

    static void ShowLookHint()
    {
        if (LookUnlocked)
        {
            UnlockNextLevel2Row();
            return;
        }
        Level2ClearHintUi.Show(
            OnLookHintClosed,
            "Level2_Look_Body",
            "按 {0} {1} 切换俯视和仰视。",
            true,
            0.4f,
            "lookdown", "lookup");
    }

    static void OnLookHintClosed()
    {
        Level2KeysIntroUi.AppendLookKeys(() => FinishLookUnlock());
        DOVirtual.DelayedCall(1.4f, () =>
        {
            if (IsBlocking && !LookUnlocked)
                FinishLookUnlock();
        }).SetUpdate(true).SetId(TweenId);
    }

    static void FinishLookUnlock()
    {
        LookUnlocked = true;
        lookUnlockBusy = false;
        UnlockNextLevel2Row();
    }

    static void PausePlay()
    {
        IsBlocking = true;
        InputStatus.SetAll(false);
        PlayerController pc = PlayerController.Instance;
        if (pc != null)
            pc.clearTutorialPauseAutoFall = true;
    }

    static void ResumePlay()
    {
        IsBlocking = false;
        InputStatus.SetAll(true);
        PlayerController pc = PlayerController.Instance;
        if (pc != null)
            pc.clearTutorialPauseAutoFall = false;
    }

    static void ApplyClearedSpawnRow()
    {
        if (!hasClearRow)
            return;
        PlayerController.Instance?.SnapFallingPieceToRow(lastClearRowFromFront, true);
    }

    static int RowFromBlocks(IList<GameObject> blocks)
    {
        Camera cam = Camera.main;
        if (cam == null || blocks == null || blocks.Count == 0)
            return -1;
        Vector3 fwd = cam.transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.0001f)
            return -1;
        fwd.Normalize();
        bool alongZ = Mathf.Abs(fwd.z) >= Mathf.Abs(fwd.x);
        int front = FrontGridCoord(cam, alongZ);
        int sum = 0;
        int n = 0;
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null)
                continue;
            Vector3 p = b.transform.position;
            int coord = Mathf.RoundToInt(alongZ ? p.z : p.x);
            sum += Mathf.Abs(coord - front);
            n++;
        }
        if (n <= 0)
            return -1;
        return Mathf.Max(0, Mathf.RoundToInt(sum / (float)n));
    }

    static void ShowFrontBackHint()
    {
        if (!started || hintShown || ForwardBackUnlocked)
            return;
        if (!ChapterUtil.IsChapter1Level1)
        {
            FinishUnlock(false);
            return;
        }
        hintShown = true;

        Level2ClearHintUi.Show(
            OnFrontBackHintClosed,
            "Level2_FrontBack_Body",
            "按 {0} {1} 前后换排。第二排已经打开。",
            true,
            0.4f,
            "moveforward", "movebackward");
    }

    static void OnFrontBackHintClosed()
    {
        Level2KeysIntroUi.AppendFrontBackKeys(() => FinishUnlock(true));
        DOVirtual.DelayedCall(1.4f, () =>
        {
            if (IsBlocking)
                FinishUnlock(true);
        }).SetUpdate(true).SetId(TweenId);
    }

    static void FinishUnlock(bool enableForwardBack)
    {
        if (!IsBlocking && ForwardBackUnlocked)
            return;
        ForwardBackUnlocked = enableForwardBack;
        IsBlocking = false;
        InputStatus.SetAll(true);
        PlayerController pc = PlayerController.Instance;
        if (pc != null)
            pc.clearTutorialPauseAutoFall = false;
    }

    public static bool TryGetVisibleDepthBand(Camera cam, out float minDepth, out float maxDepth)
    {
        minDepth = 0f;
        maxDepth = 0f;
        if (!ChapterUtil.IsChapter1Level2 || cam == null)
            return false;

        float front = FrontBoardDepth(cam);
        float rows = Mathf.Max(1f, VisibleRowsAnim);
        minDepth = front - DepthPad;
        maxDepth = front + (rows - 1f) + DepthPad;
        return true;
    }

    /// <summary>当前已打开的那几排（按方块格子，不跟镜头推近走）不允许整排隐藏。</summary>
    public static bool IsVisiblePlayRow(Vector3 world, Camera cam)
    {
        if (!ChapterUtil.IsChapter1Level2 || cam == null)
            return false;
        Vector3 fwd = cam.transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.0001f)
            return true;
        fwd.Normalize();
        bool alongZ = Mathf.Abs(fwd.z) >= Mathf.Abs(fwd.x);
        int front = FrontGridCoord(cam, alongZ);
        int coord = Mathf.RoundToInt(alongZ ? world.z : world.x);
        int row = Mathf.Abs(coord - front);
        return row < Mathf.Max(1, Mathf.RoundToInt(VisibleRowsAnim));
    }

    public static bool AllowsDisplacement(IList<GameObject> clones, Vector3 delta)
    {
        if (!ChapterUtil.IsChapter1Level2 || !ForwardBackUnlocked)
            return true;
        Camera cam = Camera.main;
        if (cam == null || clones == null)
            return true;
        float front = FrontBoardDepth(cam);
        int maxRow = Mathf.Max(0, Mathf.RoundToInt(VisibleRowsAnim) - 1);
        for (int i = 0; i < clones.Count; i++)
        {
            GameObject c = clones[i];
            if (c == null)
                continue;
            Vector3 p = c.transform.position + delta;
            int row = Mathf.RoundToInt(PlanarCamDepth(cam, p) - front);
            if (row < 0 || row > maxRow)
                return false;
        }
        return true;
    }

    static float FrontBoardDepth(Camera cam)
    {
        float best = float.PositiveInfinity;
        for (int x = BoardMin; x <= BoardMax; x++)
        {
            for (int z = BoardMin; z <= BoardMax; z++)
            {
                float d = PlanarCamDepth(cam, new Vector3(x, 0f, z));
                if (d < best)
                    best = d;
            }
        }
        return best;
    }

    static int FrontGridCoord(Camera cam, bool alongZ)
    {
        float best = float.PositiveInfinity;
        int coord = BoardMin;
        for (int x = BoardMin; x <= BoardMax; x++)
        {
            for (int z = BoardMin; z <= BoardMax; z++)
            {
                float d = PlanarCamDepth(cam, new Vector3(x, 0f, z));
                if (d < best)
                {
                    best = d;
                    coord = alongZ ? z : x;
                }
            }
        }
        return coord;
    }

    static float PlanarCamDepth(Camera cam, Vector3 world)
    {
        Vector3 fwd = cam.transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.0001f)
            fwd = cam.transform.forward;
        else
            fwd.Normalize();
        Vector3 origin = cam.transform.position;
        Vector3 planar = new Vector3(world.x - origin.x, 0f, world.z - origin.z);
        return Vector3.Dot(planar, fwd);
    }
}
