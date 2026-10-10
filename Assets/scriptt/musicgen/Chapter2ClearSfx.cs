// SPDX-License-Identifier: MIT
using UnityEngine;

/// <summary>
/// 第二章小节过关：达线播 NO.2 过关展开；金币动画结束、升级弹窗出现播 NO.3 赛博开窗。
/// </summary>
public static class Chapter2ClearSfx
{
    const int ClipVersion = 1;
    static int builtVersion = -1;
    static AudioSource src;
    static AudioClip goalClip;
    static AudioClip popupClip;
    static GameObject host;

    static void Ensure()
    {
        if (host == null)
        {
            host = new GameObject("Chapter2ClearSfx");
            Object.DontDestroyOnLoad(host);
            src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.loop = false;
            src.ignoreListenerPause = true;
            src.priority = 74;
        }

        if (builtVersion != ClipVersion || goalClip == null || popupClip == null)
        {
            goalClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.Chapter2GoalClear, "chapter2_goal_clear_v" + ClipVersion);
            popupClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.Chapter2UpgradePopup, "chapter2_upgrade_popup_v" + ClipVersion);
            builtVersion = ClipVersion;
        }
    }

    public static void PlayGoal()
    {
        Ensure();
        if (src == null || goalClip == null)
            return;
        src.pitch = 1f;
        src.PlayOneShot(goalClip, 0.88f);
    }

    public static void PlayPopup()
    {
        Ensure();
        if (src == null || popupClip == null)
            return;
        src.pitch = 1f;
        src.PlayOneShot(popupClip, 0.86f);
    }
}
