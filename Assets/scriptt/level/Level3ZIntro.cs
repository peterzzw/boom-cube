// SPDX-License-Identifier: MIT
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 第三关：前三块用 Z 字型依次引导三种朝向。
/// 引导结束后不再打断，每种朝向连续 5 块，形状在田字和长条之间随机，然后换下一种朝向。
/// 第四关没有类型引导，多数仍是田字和长条，大约五块里有一块换成 L、T 或 Z。
/// </summary>
public static class Level3ZIntro
{
    const int GuideCount = 3;
    const int PerType = 5;
    /// <summary>第四关：大约五块里有一块不是田字或长条。</summary>
    const float Level4ExtraShapeChance = 0.2f;
    static readonly BlockType[] Level4ExtraShapes =
    {
        BlockType.TYPE_L,
        BlockType.TYPE_T,
        BlockType.TYPE_Z,
    };
    /// <summary>GetRandomFirstArray：1 躺地 / 2 竖板 / 3 侧墙。</summary>
    static readonly int[] Axes = { 1, 2, 3 };

    static readonly string[] HintKeys =
    {
        "Info_yindi_Level3ZFlat",
        "Info_yindi_Level3ZPlate",
        "Info_yindi_Level3ZWall",
    };

    static readonly string[] HintFallback =
    {
        "这是 Z 字型方块的躺地型。它平贴在地面上。",
        "这是 Z 字型方块的竖板型。它立在左右方向上。",
        "这是 Z 字型方块的侧墙型。它立在前后方向上。",
    };

    static int generated;
    static readonly Queue<int> pendingGuides = new Queue<int>();
    static bool holding;

    public static bool BlocksOtherHints =>
        !EndlessMode.Active && ChapterUtil.IsChapter1Level4;

    static bool ShowsTypeGuide =>
        !EndlessMode.Active && StatusContant.levelIndex == ChapterUtil.TeachFlatLevelId;

    public static void Reset()
    {
        generated = 0;
        pendingGuides.Clear();
        if (!holding)
            return;
        holding = false;
        Level2ClearHintUi.Hide();
    }

    /// <summary>前三块是 Z 的三种朝向。之后每种朝向连续 5 块，形状在田字和长条里随机。</summary>
    public static bool TryForceNext(out int axis, out BlockType blockType)
    {
        axis = 0;
        blockType = BlockType.TYPE_Z;
        if (EndlessMode.Active || !ChapterUtil.IsChapter1Level4)
            return false;

        int index = generated;
        generated++;
        if (ShowsTypeGuide && index < GuideCount)
        {
            axis = Axes[index];
            blockType = BlockType.TYPE_Z;
            pendingGuides.Enqueue(axis);
            return true;
        }

        int normal = ShowsTypeGuide ? index - GuideCount : index;
        axis = Axes[(normal / PerType) % Axes.Length];
        bool level4Extra = !ShowsTypeGuide && Random.value < Level4ExtraShapeChance;
        blockType = level4Extra
            ? Level4ExtraShapes[Random.Range(0, Level4ExtraShapes.Length)]
            : (Random.value < 0.5f ? BlockType.TYPE_O : BlockType.TYPE_I);
        return true;
    }

    /// <summary>只有前三块在下落前停住并出引导。</summary>
    public static bool TryHoldFalling(PlayerController pc)
    {
        if (EndlessMode.Active || !ShowsTypeGuide || pendingGuides.Count == 0)
            return false;

        int axis = pendingGuides.Dequeue();
        int phase = axis == 2 ? 1 : axis == 3 ? 2 : 0;
        holding = true;
        if (pc != null)
            pc.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);
        Level2ClearHintUi.Show(Release, HintKeys[phase], HintFallback[phase]);
        return true;
    }

    static void Release()
    {
        holding = false;
        PlayerController pc = PlayerController.Instance;
        if (pc != null)
        {
            pc.clearTutorialPauseAutoFall = false;
            pc.SuppressDropUntilKeyRelease();
        }
        InputStatus.SetAll(true);
    }
}
