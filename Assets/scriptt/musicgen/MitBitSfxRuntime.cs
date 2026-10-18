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
    public static AudioClip MoveOuter { get; private set; }
    public static AudioClip Clear { get; private set; }
    public static AudioClip ClearChord { get; private set; }
    public static AudioClip ClearGain { get; private set; }
    public static AudioClip Wall { get; private set; }
    public static AudioClip Ui { get; private set; }
    public static AudioClip UiClick { get; private set; }
    public static AudioClip UiClickTap { get; private set; }
    public static AudioClip GuideChime { get; private set; }
    public static AudioClip GuideChimeRise { get; private set; }
    public static AudioClip RowUnlock { get; private set; }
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
    public static AudioClip CoinBurst { get; private set; }
    public static AudioClip ScoreHudLand { get; private set; }
    public static AudioClip ScoreHudLandGreen { get; private set; }
    public static AudioClip ScoreHudLandPurple { get; private set; }
    public static AudioClip ScoreHudHop { get; private set; }
    public static AudioClip ScoreDeduct { get; private set; }
    public static AudioClip CoinHudLand { get; private set; }
    public static AudioClip CoinBurstDing { get; private set; }
    public static AudioClip BigClearScore { get; private set; }

    public static void EnsureCountdownClips()
    {
        if (CountdownTick == null)
            CountdownTick = Gen(MitBitSfxGen.Kind.CountdownTick, "countdown_tick");
        if (CountdownGo == null)
            CountdownGo = Gen(MitBitSfxGen.Kind.CountdownGo, "countdown_go");
    }

    public static void EnsureLoaded()
    {
        if (ready && ClipNamed(VictoryWhoosh, "whoosh_v2") && ClipNamed(VictoryJoy, "joy_v2")
            && FrostFlash != null && CubeBurst != null
            && CollapseQuake != null && CollapseFall != null
            && CountdownTick != null && CountdownGo != null
            && WaterScaleDrum != null
            && ScoreFlyWhoosh != null && ScoreFlyPlus != null
            && ScoreFlyRoll != null && ScoreFlyPunch != null
            && ClipNamed(ScoreFlyDrop, "drop_v2") && AchievementStamp != null
            && ClipNamed(ScoreFlyWhoosh, "whoosh_v2")
            && ClipNamed(ScoreHudLand, "white_v1") && ClipNamed(ScoreHudLandGreen, "green_v1")
            && ClipNamed(ScoreHudLandPurple, "purple_v1") && ClipNamed(ScoreHudHop, "zip_v1")
            && ClipNamed(ScoreDeduct, "echo_v2")
            && ClipNamed(CoinHudLand, "sparkle_v9")
            && ClipNamed(CoinBurstDing, "ding_v1")
            && ClipNamed(Ui, "ui_soft") && ClipNamed(UiClick, "ui_soft")
            && ClipNamed(Move, "move_mid_tick")
            && ClipNamed(MoveOuter, "move_slide")
            && ClipNamed(GuideChime, "chime") && ClipNamed(GuideChimeRise, "chime")
            && ClipNamed(RowUnlock, "unlock_v1"))
            return;

        if (!ready)
        {
            Land = Gen(MitBitSfxGen.Kind.Land, "land");
            Transform = Gen(MitBitSfxGen.Kind.Transform, "transform");
            Move = Gen(MitBitSfxGen.Kind.Move, "move_mid_tick_v1");
            MoveOuter = Gen(MitBitSfxGen.Kind.MoveOuter, "move_slide_v1");
            Clear = Gen(MitBitSfxGen.Kind.Clear, "clear");
            ClearChord = Gen(MitBitSfxGen.Kind.ClearChord, "clear_chord");
            ClearGain = Gen(MitBitSfxGen.Kind.ClearGain, "clear_gain");
            Wall = Gen(MitBitSfxGen.Kind.Wall, "wall");
            Ui = Gen(MitBitSfxGen.Kind.Ui, "ui_soft_select_v1");
            UiClick = Gen(MitBitSfxGen.Kind.UiClick, "ui_soft_click_v1");
        }
        if (Ui == null || !ClipNamed(Ui, "ui_soft"))
            Ui = Gen(MitBitSfxGen.Kind.Ui, "ui_soft_select_v1");
        if (UiClick == null || !ClipNamed(UiClick, "ui_soft"))
            UiClick = Gen(MitBitSfxGen.Kind.UiClick, "ui_soft_click_v1");
        if (UiClickTap == null || !ClipNamed(UiClickTap, "tap"))
            UiClickTap = Gen(MitBitSfxGen.Kind.UiClickTap, "ui_click_tap_v1");
        if (GuideChime == null || !ClipNamed(GuideChime, "chime"))
            GuideChime = Gen(MitBitSfxGen.Kind.GuideChime, "guide_chime_v1");
        if (GuideChimeRise == null || !ClipNamed(GuideChimeRise, "chime"))
            GuideChimeRise = Gen(MitBitSfxGen.Kind.GuideChimeRise, "guide_chime_rise_v1");
        if (RowUnlock == null || !ClipNamed(RowUnlock, "unlock_v1"))
            RowUnlock = Gen(MitBitSfxGen.Kind.RowUnlock, "row_unlock_v1");
        if (Move == null || !ClipNamed(Move, "move_mid_tick"))
            Move = Gen(MitBitSfxGen.Kind.Move, "move_mid_tick_v1");
        if (MoveOuter == null || !ClipNamed(MoveOuter, "move_slide"))
            MoveOuter = Gen(MitBitSfxGen.Kind.MoveOuter, "move_slide_v1");

        if (CountdownTick == null)
            CountdownTick = Gen(MitBitSfxGen.Kind.CountdownTick, "countdown_tick");
        if (CountdownGo == null)
            CountdownGo = Gen(MitBitSfxGen.Kind.CountdownGo, "countdown_go");
        if (VictoryWhoosh == null || !ClipNamed(VictoryWhoosh, "whoosh_v2"))
            VictoryWhoosh = Gen(MitBitSfxGen.Kind.VictoryWhoosh, "victory_whoosh_v2");
        if (VictoryJoy == null || !ClipNamed(VictoryJoy, "joy_v2"))
            VictoryJoy = Gen(MitBitSfxGen.Kind.VictoryJoy, "victory_joy_v2");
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
        if (ScoreFlyWhoosh == null || !ClipNamed(ScoreFlyWhoosh, "whoosh_v2"))
            ScoreFlyWhoosh = Gen(MitBitSfxGen.Kind.ScoreFlyWhoosh, "score_fly_whoosh_v2");
        if (ScoreFlyPlus == null)
            ScoreFlyPlus = Gen(MitBitSfxGen.Kind.ScoreFlyPlus, "score_fly_plus");
        if (ScoreFlyRoll == null)
            ScoreFlyRoll = Gen(MitBitSfxGen.Kind.ScoreFlyRoll, "score_fly_roll");
        if (ScoreFlyPunch == null)
            ScoreFlyPunch = Gen(MitBitSfxGen.Kind.ScoreFlyPunch, "score_fly_punch");
        if (ScoreFlyDrop == null || !ClipNamed(ScoreFlyDrop, "drop_v2"))
            ScoreFlyDrop = Gen(MitBitSfxGen.Kind.ScoreFlyDrop, "score_fly_drop_v2");
        if (AchievementStamp == null)
            AchievementStamp = Gen(MitBitSfxGen.Kind.AchievementStamp, "achievement_stamp");
        if (ScoreHudLand == null || !ClipNamed(ScoreHudLand, "white_v1"))
            ScoreHudLand = Gen(MitBitSfxGen.Kind.ScoreHudLand, "score_pop_white_v1");
        if (ScoreHudLandGreen == null || !ClipNamed(ScoreHudLandGreen, "green_v1"))
            ScoreHudLandGreen = Gen(MitBitSfxGen.Kind.ScoreHudLandGreen, "score_pop_green_v1");
        if (ScoreHudLandPurple == null || !ClipNamed(ScoreHudLandPurple, "purple_v1"))
            ScoreHudLandPurple = Gen(MitBitSfxGen.Kind.ScoreHudLandPurple, "score_pop_purple_v1");
        if (ScoreHudHop == null || !ClipNamed(ScoreHudHop, "zip_v1"))
            ScoreHudHop = Gen(MitBitSfxGen.Kind.ScoreHudHop, "score_fly_zip_v1");
        if (ScoreDeduct == null || !ClipNamed(ScoreDeduct, "echo_v2"))
            ScoreDeduct = Gen(MitBitSfxGen.Kind.ScoreDeduct, "score_deduct_echo_v2");
        if (CoinHudLand == null || !ClipNamed(CoinHudLand, "sparkle_v9"))
            CoinHudLand = Gen(MitBitSfxGen.Kind.CoinHudLand, "coin_sparkle_v9");
        if (CoinBurstDing == null || !ClipNamed(CoinBurstDing, "ding_v1"))
            CoinBurstDing = Gen(MitBitSfxGen.Kind.CoinBurstDing, "gold_burst_ding_v1");
        if (BigClearScore == null || !ClipNamed(BigClearScore, "punch_v1"))
            BigClearScore = Gen(MitBitSfxGen.Kind.BigClearScore, "big_clear_score_punch_v1");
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
        CoinBurst = null;
        ScoreHudLand = null;
        ScoreHudLandGreen = null;
        ScoreHudLandPurple = null;
        ScoreHudHop = null;
        ScoreDeduct = null;
        CoinHudLand = null;
        CoinBurstDing = null;
        BigClearScore = null;
        GuideChime = null;
        GuideChimeRise = null;
        RowUnlock = null;
        EnsureLoaded();
    }

    /// <summary>仅刷新通关演出相关音色（改生成器后立刻生效）。</summary>
    public static void ReloadVictoryFx()
    {
        FrostFlash = Gen(MitBitSfxGen.Kind.FrostFlash, "frost_flash");
        CubeBurst = Gen(MitBitSfxGen.Kind.CubeBurst, "cube_burst");
        VictoryWhoosh = Gen(MitBitSfxGen.Kind.VictoryWhoosh, "victory_whoosh_v2");
        VictoryJoy = Gen(MitBitSfxGen.Kind.VictoryJoy, "victory_joy_v2");
        ScoreFlyDrop = Gen(MitBitSfxGen.Kind.ScoreFlyDrop, "score_fly_drop_v2");
    }

    /// <summary>飞分飞币升调上限：大六度（约 1.68×）。再高短叮会破、发尖。</summary>
    const int HudFlyMaxSemitones = 9;
    static readonly int[] HudFlyScale = { 0, 2, 4, 7, 9 };

    /// <summary>同一轮落地：五声音阶从前往后升调，到顶停住不再叠八度。</summary>
    public static float RisingLandPitch(int index)
    {
        int i = Mathf.Clamp(index, 0, HudFlyScale.Length - 1);
        int semi = Mathf.Min(HudFlyScale[i], HudFlyMaxSemitones);
        return Mathf.Pow(2f, semi / 12f);
    }

    static int s_hudFlyNote;
    static AudioSource[] s_hudFlySrc;
    static int s_hudFlySrcI;
    const int HudFlyVoiceCount = 8;
    const int HudFlyPriority = 192;
    const float CoinPopMinGap = 0.032f;
    const int CoinPopMaxBurst = 16;
    const float CoinPopBurstWindow = 0.7f;
    static float s_lastCoinPopAt = -10f;
    static float s_coinPopBurstStart = -10f;
    static int s_coinPopBurstCount;

    /// <summary>方块落地/消除链结束：下一轮飞分飞币从第一声开始。</summary>
    public static void ResetHudFlyNoteRound()
    {
        s_hudFlyNote = 0;
        s_scorePopBurstCount = 0;
        s_lastScorePopAt = -10f;
        s_scorePopBurstStart = -10f;
        s_coinPopBurstCount = 0;
        s_lastCoinPopAt = -10f;
        s_coinPopBurstStart = -10f;
        s_lastScoreHopAt = -10f;
        s_scoreHopBurstStart = -10f;
        s_scoreHopBurstCount = 0;
    }

    public static void StopAll()
    {
        if (s_hudFlySrc == null) return;
        for (int i = 0; i < s_hudFlySrc.Length; i++)
        {
            if (s_hudFlySrc[i] != null)
                s_hudFlySrc[i].Stop();
        }
    }

    public static int NextHudFlyNote()
    {
        int n = s_hudFlyNote;
        if (s_hudFlyNote < HudFlyScale.Length - 1)
            s_hudFlyNote++;
        return n;
    }

    /// <summary>哆来咪发索拉西哆，再倒着下来，循环。与 sfx-lab demo 一致。</summary>
    static readonly int[] CoinScaleCycle = { 0, 2, 4, 5, 7, 9, 11, 12, 11, 9, 7, 5, 4, 2, 0 };

    /// <summary>飞分落地：金币同款叮，固定音高不升调。</summary>
    const float ScorePopMinGap = 0.02f;
    const float ScorePopBurstWindow = 0.7f;
    const int ScorePopMaxBurst = 16;
    static float s_lastScorePopAt = -10f;
    static float s_scorePopBurstStart = -10f;
    static int s_scorePopBurstCount;
    static float s_lastScoreHopAt = -10f;
    static float s_scoreHopBurstStart = -10f;
    static int s_scoreHopBurstCount;
    const float ScoreHopMinGap = 0.07f;
    const float ScoreHopBurstWindow = 0.7f;
    const int ScoreHopMaxBurst = 4;

    public static void PlayScoreHopCarry(int amount)
    {
        EnsureLoaded();
        if (ScoreHudHop == null) return;
        if (AudioListener.pause) return;

        float now = Time.unscaledTime;
        if (now - s_scoreHopBurstStart >= ScoreHopBurstWindow)
        {
            s_scoreHopBurstStart = now;
            s_scoreHopBurstCount = 0;
        }
        if (now - s_lastScoreHopAt < ScoreHopMinGap)
            return;
        if (s_scoreHopBurstCount >= ScoreHopMaxBurst)
            return;

        float pitch = 1f;
        float vol = 0.28f;
        if (amount >= 5)
        {
            pitch = 1.04f;
            vol = 0.34f;
        }
        else if (amount >= 2)
        {
            pitch = 1.02f;
            vol = 0.31f;
        }
        float fade = Mathf.Lerp(1f, 0.5f, s_scoreHopBurstCount / (float)Mathf.Max(1, ScoreHopMaxBurst - 1));
        PlayHudFlyOneShot(ScoreHudHop, pitch, vol * fade);
        s_scoreHopBurstCount++;
        s_lastScoreHopAt = now;
    }

    public static void PlayScoreHudLand(float volume = 0.9f)
    {
        EnsureLoaded();
        PlayScoreHudLandClip(CoinBurstDing != null ? CoinBurstDing : ScoreHudLand, volume);
    }

    public static void PlayBigClearScore(float volume = 1f)
    {
        EnsureLoaded();
        if (BigClearScore == null) return;
        if (AudioListener.pause) return;
        PlayHudFlyOneShot(BigClearScore, 1f, volume);
    }

    /// <summary>飞分落地：金币三角叮，固定音高。</summary>
    public static void PlayScoreHudLandForAmount(int amount, float volume = 0.9f)
    {
        PlayScoreHudLand(volume);
    }

    static void PlayScoreHudLandClip(AudioClip clip, float volume)
    {
        EnsureLoaded();
        if (clip == null) clip = CoinBurstDing != null ? CoinBurstDing : ScoreHudLand;
        if (clip == null) return;
        if (AudioListener.pause) return;

        float now = Time.unscaledTime;
        if (now - s_scorePopBurstStart >= ScorePopBurstWindow)
        {
            s_scorePopBurstStart = now;
            s_scorePopBurstCount = 0;
        }
        if (now - s_lastScorePopAt < ScorePopMinGap)
            return;
        if (s_scorePopBurstCount >= ScorePopMaxBurst)
            return;

        PlayHudFlyOneShot(clip, 1f, volume);

        s_scorePopBurstCount++;
        s_lastScorePopAt = now;
    }

    public static void PlayCoinHudFlyLand(AudioClip clip, int noteIndex, float volume)
    {
        if (clip == null) return;

        float now = Time.unscaledTime;
        if (now - s_coinPopBurstStart >= CoinPopBurstWindow)
        {
            s_coinPopBurstStart = now;
            s_coinPopBurstCount = 0;
        }
        if (now - s_lastCoinPopAt < CoinPopMinGap)
            return;
        if (s_coinPopBurstCount >= CoinPopMaxBurst)
            return;

        int deg = CoinScaleCycle[Mathf.Abs(noteIndex) % CoinScaleCycle.Length];
        float pitch = Mathf.Pow(2f, deg / 12f);
        PlayHudFlyOneShot(clip, pitch, volume);

        s_coinPopBurstCount++;
        s_lastCoinPopAt = now;
    }

    public static void PlayHudFlyLand(AudioClip clip, int noteIndex, float volume)
    {
        if (clip == null) return;
        if (AudioListener.pause) return;
        PlayHudFlyOneShot(clip, RisingLandPitch(noteIndex), volume);
    }

    static void PlayHudFlyOneShot(AudioClip clip, float pitch, float volume)
    {
        EnsureHudFlySources();
        AudioSource src = s_hudFlySrc[s_hudFlySrcI];
        s_hudFlySrcI = (s_hudFlySrcI + 1) % s_hudFlySrc.Length;
        if (src == null) return;
        src.pitch = Mathf.Clamp(pitch, 0.5f, 2.5f);
        src.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    static void EnsureHudFlySources()
    {
        if (s_hudFlySrc != null && s_hudFlySrc.Length == HudFlyVoiceCount && s_hudFlySrc[0] != null)
            return;
        if (s_hudFlySrc != null)
        {
            GameObject host = null;
            for (int i = 0; i < s_hudFlySrc.Length; i++)
            {
                if (s_hudFlySrc[i] != null)
                {
                    host = s_hudFlySrc[i].gameObject;
                    break;
                }
            }
            if (host != null && host.name == "HudFlyLandSfx")
                Object.Destroy(host);
            s_hudFlySrc = null;
        }
        var go = new GameObject("HudFlyLandSfx");
        Object.DontDestroyOnLoad(go);
        s_hudFlySrc = new AudioSource[HudFlyVoiceCount];
        for (int i = 0; i < s_hudFlySrc.Length; i++)
        {
            AudioSource src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.loop = false;
            src.priority = HudFlyPriority;
            src.ignoreListenerPause = true;
            s_hudFlySrc[i] = src;
        }
    }

    static AudioSource s_scoreDeductSrc;
    static AudioSource s_rowUnlockSrc;

    /// <summary>扣分：独立声道，不和飞分抢同一个 OneShot 池。</summary>
    public static void PlayScoreDeduct(float volume = 0.92f)
    {
        EnsureLoaded();
        if (ScoreDeduct == null)
            return;
        if (s_scoreDeductSrc == null)
        {
            var go = new GameObject("ScoreDeductSfx");
            Object.DontDestroyOnLoad(go);
            s_scoreDeductSrc = go.AddComponent<AudioSource>();
            s_scoreDeductSrc.playOnAwake = false;
            s_scoreDeductSrc.spatialBlend = 0f;
            s_scoreDeductSrc.loop = false;
            s_scoreDeductSrc.priority = 28;
            s_scoreDeductSrc.ignoreListenerPause = true;
        }
        s_scoreDeductSrc.pitch = 1f;
        s_scoreDeductSrc.PlayOneShot(ScoreDeduct, Mathf.Clamp01(volume));
    }

    /// <summary>解锁一排：独立声道，不和飞分抢同一个 OneShot 池。</summary>
    public static void PlayRowUnlock()
    {
        EnsureLoaded();
        if (RowUnlock == null)
            return;
        if (s_rowUnlockSrc == null)
        {
            var go = new GameObject("RowUnlockSfx");
            Object.DontDestroyOnLoad(go);
            s_rowUnlockSrc = go.AddComponent<AudioSource>();
            s_rowUnlockSrc.playOnAwake = false;
            s_rowUnlockSrc.spatialBlend = 0f;
            s_rowUnlockSrc.loop = false;
            s_rowUnlockSrc.priority = 32;
            s_rowUnlockSrc.ignoreListenerPause = true;
        }
        s_rowUnlockSrc.pitch = 1f;
        s_rowUnlockSrc.PlayOneShot(RowUnlock, 1f);
    }

    static bool ClipNamed(AudioClip clip, string token)
    {
        return clip != null && clip.name.IndexOf(token, System.StringComparison.Ordinal) >= 0;
    }

    static AudioClip Gen(MitBitSfxGen.Kind kind, string fileName)
    {
        return MitBitSfxGen.GenerateClip(kind, "MitTech_" + fileName);
    }
}
