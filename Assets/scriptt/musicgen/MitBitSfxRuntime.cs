// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 科技风 SFX 运行时缓存；始终用生成器，避免旧 8-bit Resources 盖掉新音色。
/// </summary>
public static class MitBitSfxRuntime
{
    static bool ready;
    public static AudioClip Land { get; private set; }
    public static AudioClip Transform { get; private set; }
    public static AudioClip Move { get; private set; }
    public static AudioClip Clear { get; private set; }
    public static AudioClip ClearChord { get; private set; }
    public static AudioClip ClearGain { get; private set; }
    public static AudioClip Wall { get; private set; }
    public static AudioClip Ui { get; private set; }
    public static AudioClip CountdownTick { get; private set; }
    public static AudioClip CountdownGo { get; private set; }
    public static AudioClip VictoryWhoosh { get; private set; }
    public static AudioClip VictoryJoy { get; private set; }
    public static AudioClip FrostFlash { get; private set; }
    public static AudioClip CubeBurst { get; private set; }

    public static AudioClip SoftDropWhoosh { get; private set; }
    public static AudioClip CollapseQuake { get; private set; }
    public static AudioClip CollapseFall { get; private set; }
    public static AudioClip WaterScaleDrum { get; private set; }
    public static AudioClip ScoreFlyWhoosh { get; private set; }
    public static AudioClip ScoreFlyPlus { get; private set; }
    public static AudioClip ScoreFlyRoll { get; private set; }
    public static AudioClip ScoreFlyPunch { get; private set; }
    public static AudioClip ScoreFlyDrop { get; private set; }
    public static AudioClip AchievementStamp { get; private set; }

    public static void EnsureLoaded()
    {
        if (ready && VictoryWhoosh != null && VictoryJoy != null
            && FrostFlash != null && CubeBurst != null
            && CollapseQuake != null && CollapseFall != null
            && CountdownTick != null && CountdownGo != null
            && WaterScaleDrum != null
            && ScoreFlyWhoosh != null && ScoreFlyPlus != null
            && ScoreFlyRoll != null && ScoreFlyPunch != null
            && ScoreFlyDrop != null && AchievementStamp != null)
            return;

        if (!ready)
        {
            Land = Gen(MitBitSfxGen.Kind.Land, "land");
            Transform = Gen(MitBitSfxGen.Kind.Transform, "transform");
            Move = Gen(MitBitSfxGen.Kind.Move, "move");
            Clear = Gen(MitBitSfxGen.Kind.Clear, "clear");
            ClearChord = Gen(MitBitSfxGen.Kind.ClearChord, "clear_chord");
            ClearGain = Gen(MitBitSfxGen.Kind.ClearGain, "clear_gain");
            Wall = Gen(MitBitSfxGen.Kind.Wall, "wall");
            Ui = Gen(MitBitSfxGen.Kind.Ui, "ui_focus_v2");
        }
        else if (Ui == null || Ui.name.IndexOf("ui_focus_v2", System.StringComparison.Ordinal) < 0)
        {
            // 强制刷新菜单焦点音，避免沿用旧的廉价短叮
            Ui = Gen(MitBitSfxGen.Kind.Ui, "ui_focus_v2");
        }

        if (CountdownTick == null)
            CountdownTick = Gen(MitBitSfxGen.Kind.CountdownTick, "countdown_tick");
        if (CountdownGo == null)
            CountdownGo = Gen(MitBitSfxGen.Kind.CountdownGo, "countdown_go");
        if (VictoryWhoosh == null)
            VictoryWhoosh = Gen(MitBitSfxGen.Kind.VictoryWhoosh, "victory_whoosh");
        if (VictoryJoy == null)
            VictoryJoy = Gen(MitBitSfxGen.Kind.VictoryJoy, "victory_joy");
        if (FrostFlash == null)
            FrostFlash = Gen(MitBitSfxGen.Kind.FrostFlash, "frost_flash");
        if (CubeBurst == null)
            CubeBurst = Gen(MitBitSfxGen.Kind.CubeBurst, "cube_burst");
        if (SoftDropWhoosh == null)
            SoftDropWhoosh = Gen(MitBitSfxGen.Kind.SoftDropWhoosh, "soft_drop_whoosh");
        if (CollapseQuake == null)
            CollapseQuake = Gen(MitBitSfxGen.Kind.CollapseQuake, "collapse_quake");
        if (CollapseFall == null)
            CollapseFall = Gen(MitBitSfxGen.Kind.CollapseFall, "collapse_fall");
        if (WaterScaleDrum == null)
            WaterScaleDrum = Gen(MitBitSfxGen.Kind.WaterScaleDrum, "water_scale_drum");
        if (ScoreFlyWhoosh == null)
            ScoreFlyWhoosh = Gen(MitBitSfxGen.Kind.ScoreFlyWhoosh, "score_fly_whoosh");
        if (ScoreFlyPlus == null)
            ScoreFlyPlus = Gen(MitBitSfxGen.Kind.ScoreFlyPlus, "score_fly_plus");
        if (ScoreFlyRoll == null)
            ScoreFlyRoll = Gen(MitBitSfxGen.Kind.ScoreFlyRoll, "score_fly_roll");
        if (ScoreFlyPunch == null)
            ScoreFlyPunch = Gen(MitBitSfxGen.Kind.ScoreFlyPunch, "score_fly_punch");
        if (ScoreFlyDrop == null)
            ScoreFlyDrop = Gen(MitBitSfxGen.Kind.ScoreFlyDrop, "score_fly_drop");
        if (AchievementStamp == null)
            AchievementStamp = Gen(MitBitSfxGen.Kind.AchievementStamp, "achievement_stamp");
        ready = true;
    }

    public static void Reload()
    {
        ready = false;
        VictoryWhoosh = null;
        VictoryJoy = null;
        FrostFlash = null;
        CubeBurst = null;
        SoftDropWhoosh = null;
        CollapseQuake = null;
        CollapseFall = null;
        CountdownTick = null;
        CountdownGo = null;
        WaterScaleDrum = null;
        ScoreFlyWhoosh = null;
        ScoreFlyPlus = null;
        ScoreFlyRoll = null;
        ScoreFlyPunch = null;
        ScoreFlyDrop = null;
        AchievementStamp = null;
        EnsureLoaded();
    }

    /// <summary>仅刷新通关演出相关音色（改生成器后立刻生效）。</summary>
    public static void ReloadVictoryFx()
    {
        FrostFlash = Gen(MitBitSfxGen.Kind.FrostFlash, "frost_flash");
        CubeBurst = Gen(MitBitSfxGen.Kind.CubeBurst, "cube_burst");
    }

    static AudioClip Gen(MitBitSfxGen.Kind kind, string fileName)
    {
        return MitBitSfxGen.GenerateClip(kind, "MitTech_" + fileName);
    }
}
