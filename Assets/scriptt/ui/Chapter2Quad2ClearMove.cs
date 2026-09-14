// SPDX-License-Identifier: MIT
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 消除时主相机子 Quad 的 local Z 与镜头同步：推到 60，停住后再回到 80。
/// 第三章静图关动 Quad2；无限模式动 Quad3（曲线画布）。
/// </summary>
public static class Chapter2Quad2ClearMove
{
    const string MoveId = "Ch2Quad2ClearMove";
    const string HoldId = "Ch2Quad2ClearHold";
    const float NearZ = 60f;
    const float FarZ = 80f;

    public static void PunchIn(float moveDur, float overshoot)
    {
        Transform quad = FindActiveQuad();
        if (quad == null) return;
        DOTween.Kill(HoldId);
        TweenZ(quad, NearZ, moveDur, overshoot);
    }

    public static void ReturnHome(float returnDur, float overshoot)
    {
        Transform quad = FindActiveQuad();
        if (quad == null) return;
        DOTween.Kill(HoldId);
        TweenZ(quad, FarZ, returnDur, overshoot);
    }

    static Transform FindActiveQuad()
    {
        string quadName = ResolveQuadName();
        if (string.IsNullOrEmpty(quadName))
            return null;
        return FindNamedQuad(quadName);
    }

    public static void KillAndSnapHome()
    {
        DOTween.Kill(HoldId);
        DOTween.Kill(MoveId);
        SnapZ("Quad2");
        SnapZ("Quad3");
    }

    static string ResolveQuadName()
    {
        if (EndlessMode.Active) return "Quad3";
        if (LevelAtmosphereGate.UsesLevel5PhotoAtmosphere) return "Quad2";
        if (ChapterUtil.IsChapter2) return "Quad2";
        return null;
    }

    static void SnapZ(string quadName)
    {
        Transform quad = FindNamedQuad(quadName);
        if (quad == null) return;
        Vector3 p = quad.localPosition;
        quad.localPosition = new Vector3(p.x, p.y, FarZ);
    }

    static void TweenZ(Transform quad, float z, float duration, float overshoot)
    {
        DOTween.Kill(MoveId);
        quad.DOLocalMoveZ(z, duration)
            .SetEase(Ease.OutBack, overshoot)
            .SetId(MoveId)
            .SetUpdate(true);
    }

    static Transform FindNamedQuad(string quadName)
    {
        Camera cam = Camera.main;
        if (cam == null) return null;
        return FindChildNamed(cam.transform, quadName);
    }

    static Transform FindChildNamed(Transform root, string name)
    {
        if (root == null) return null;
        Transform direct = root.Find(name);
        if (direct != null) return direct;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform nested = FindChildNamed(root.GetChild(i), name);
            if (nested != null) return nested;
        }
        return null;
    }
}
