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
    public static AudioClip UiClick { get; private set; }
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
    public static AudioClip CoinHudLand { get; private set; }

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
            && ClipNamed(ScoreHudLand, "white_v1") && ClipNamed(ScoreHudLandGreen, "green_v1")
            && ClipNamed(ScoreHudLandPurple, "purple_v1") && ClipNamed(CoinHudLand, "sparkle_v9")
            && ClipNamed(Ui, "ui_soft") && ClipNamed(UiClick, "ui_soft"))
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
            Ui = Gen(MitBitSfxGen.Kind.Ui, "ui_soft_select_v1");
            UiClick = Gen(MitBitSfxGen.Kind.UiClick, "ui_soft_click_v1");
        }
        if (Ui == null || !ClipNamed(Ui, "ui_soft"))
            Ui = Gen(MitBitSfxGen.Kind.Ui, "ui_soft_select_v1");
        if (UiClick == null || !ClipNamed(UiClick, "ui_soft"))
            UiClick = Gen(MitBitSfxGen.Kind.UiClick, "ui_soft_click_v1");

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
        if (ScoreFlyWhoosh == null)
            ScoreFlyWhoosh = Gen(MitBitSfxGen.Kind.ScoreFlyWhoosh, "score_fly_whoosh");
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
        if (CoinHudLand == null || !ClipNamed(CoinHudLand, "sparkle_v9"))
            CoinHudLand = Gen(MitBitSfxGen.Kind.CoinHudLand, "coin_sparkle_v9");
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
        CoinHudLand = null;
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
        s_scorePopStep = 0;
        s_scorePopBurstCount = 0;
        s_lastScorePopAt = -10f;
        s_scorePopBurstStart = -10f;
        s_coinPopBurstCount = 0;
        s_lastCoinPopAt = -10f;
        s_coinPopBurstStart = -10f;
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

    /// <summary>得分「啪叮」：连消只做极轻升调，不走音阶，避免听成旋律。</summary>
    static readonly float[] ScorePopPitches = { 1f, 1.03f, 1.06f, 1.09f, 1.12f };
    const float ScorePopMinGap = 0.042f;
    const float ScorePopIdleReset = 0.32f;
    const float ScorePopBurstWindow = 0.52f;
    const int ScorePopMaxBurst = 12;
    static float s_lastScorePopAt = -10f;
    static float s_scorePopBurstStart = -10f;
    static int s_scorePopBurstCount;
    static int s_scorePopStep;

    public static void PlayScoreHudLand(float volume = 0.46f)
    {
        PlayScoreHudLandClip(ScoreHudLand, volume);
    }

    /// <summary>飞分落地：+1 白轻啪，+2～4 绿亮叮，+5 起紫和弦。</summary>
    public static void PlayScoreHudLandForAmount(int amount, float volume = 0.46f)
    {
        EnsureLoaded();
        AudioClip clip = ScoreHudLand;
        if (amount >= 5)
        {
            clip = ScoreHudLandPurple;
            volume *= 1.08f;
        }
        else if (amount >= 2)
            clip = ScoreHudLandGreen;
        PlayScoreHudLandClip(clip, volume);
    }

    static void PlayScoreHudLandClip(AudioClip clip, float volume)
    {
        EnsureLoaded();
        if (clip == null) clip = ScoreHudLand;
        if (clip == null) return;
        if (AudioListener.pause) return;

        float now = Time.unscaledTime;
        if (now - s_lastScorePopAt >= ScorePopIdleReset)
            s_scorePopStep = 0;
        if (now - s_scorePopBurstStart >= ScorePopBurstWindow)
        {
            s_scorePopBurstStart = now;
            s_scorePopBurstCount = 0;
        }
        if (now - s_lastScorePopAt < ScorePopMinGap)
            return;
        if (s_scorePopBurstCount >= ScorePopMaxBurst)
            return;

        int step = Mathf.Clamp(s_scorePopStep, 0, ScorePopPitches.Length - 1);
        float pitch = ScorePopPitches[step] + Random.Range(-0.01f, 0.01f);
        if (!PlayHudFlyOnFreeVoice(clip, pitch, volume))
            return;

        s_scorePopStep = Mathf.Min(s_scorePopStep + 1, ScorePopPitches.Length - 1);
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
        if (!PlayHudFlyOnFreeVoice(clip, pitch, volume))
            return;

        s_coinPopBurstCount++;
        s_lastCoinPopAt = now;
    }

    public static void PlayHudFlyLand(AudioClip clip, int noteIndex, float volume)
    {
        if (clip == null) return;
        if (AudioListener.pause) return;
        PlayHudFlyOnFreeVoice(clip, RisingLandPitch(noteIndex), volume);
    }

    static bool PlayHudFlyOnFreeVoice(AudioClip clip, float pitch, float volume)
    {
        EnsureHudFlySources();
        AudioSource src = null;
        for (int n = 0; n < s_hudFlySrc.Length; n++)
        {
            int i = (s_hudFlySrcI + n) % s_hudFlySrc.Length;
            AudioSource cand = s_hudFlySrc[i];
            if (cand == null) continue;
            if (cand.isPlaying) continue;
            src = cand;
            s_hudFlySrcI = (i + 1) % s_hudFlySrc.Length;
            break;
        }
        if (src == null)
            return false;

        src.Stop();
        src.clip = clip;
        src.pitch = Mathf.Clamp(pitch, 0.5f, 2.5f);
        src.volume = Mathf.Clamp01(volume);
        src.Play();
        return true;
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
            if (host != null)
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

    static bool ClipNamed(AudioClip clip, string token)
    {
        return clip != null && clip.name.IndexOf(token, System.StringComparison.Ordinal) >= 0;
    }

    static AudioClip Gen(MitBitSfxGen.Kind kind, string fileName)
    {
        return MitBitSfxGen.GenerateClip(kind, "MitTech_" + fileName);
    }
}
