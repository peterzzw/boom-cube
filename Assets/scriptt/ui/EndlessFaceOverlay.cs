using UnityEngine;

/// <summary>无限模式方块表面贴图：数字 或 禁止符贴图。</summary>
public enum EndlessFaceOverlayMode
{
    Digit = 0,
    Indestructible = 1
}

/// <summary>
/// 管理无限模式方块表面贴图模式；切模式时刷新场上/预览/下落件。
/// 两种模式都贴在同一四面位置；禁止符模式仍可消除。
/// </summary>
public static class EndlessFaceOverlay
{
    public static EndlessFaceOverlayMode Mode { get; private set; } = EndlessFaceOverlayMode.Digit;

    public static void SetMode(EndlessFaceOverlayMode mode)
    {
        if (Mode == mode)
        {
            EndlessFaceOverlayUi.Refresh();
            return;
        }

        Mode = mode;
        RefreshAllBlocks();
        EndlessFaceOverlayUi.Refresh();
        Debug.Log("[EndlessFaceOverlay] mode=" + Mode);
    }

    public static void ApplyToBlock(GameObject block)
    {
        if (block == null || !EndlessMode.Active) return;

        try
        {
            GameUtils.ShowBlockVisual(block.transform);

            switch (Mode)
            {
                case EndlessFaceOverlayMode.Indestructible:
                    BlockFaceDigit.ApplyIndestructibleIcon(block);
                    break;

                case EndlessFaceOverlayMode.Digit:
                default:
                    BlockFaceDigit.ApplyRandom(block);
                    break;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[EndlessFaceOverlay] ApplyToBlock 失败: " + e.Message);
        }
    }

    public static void ClearFromBlock(GameObject block)
    {
        BlockFaceDigit.Clear(block);
    }

    /// <summary>兼容旧调用：禁止符已改为表面贴图，不再替换整块 an 网格。</summary>
    public static bool UsesIndestructibleLook => false;

    public static void RefreshAllBlocks()
    {
        if (!EndlessMode.Active) return;
        var pc = PlayerController.Instance;
        if (pc == null) return;

        RefreshList(pc.blocks);
        RefreshList(pc.clones);
        RefreshList(pc.PreviewBlocks);
    }

    static void RefreshList(System.Collections.Generic.IList<GameObject> list)
    {
        if (list == null) return;
        for (int i = 0; i < list.Count; i++)
        {
            GameObject b = list[i];
            if (b == null) continue;
            ApplyToBlock(b);
            if (EndlessMode.UsesSchemeBlockColor)
                GameUtils.ForceSetBlockVisualColor(b.transform, EndlessMode.CurrentBlockColor, 0f);
        }
    }
}
