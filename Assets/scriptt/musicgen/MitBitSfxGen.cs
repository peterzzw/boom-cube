// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 科技风 SFX：干净正弦 / 三角 / 轻 FM / 数字扫频。
/// 落地 / 变换 / 移动 / 撞墙 / 消除脉冲 / 和弦 / 增益爆音。
/// </summary>
public static class MitBitSfxGen
{
    public enum Kind
    {
        Land = 0,
        Transform = 1,
        Move = 2,
        Clear = 3,
        Wall = 4,
        ClearChord = 5,
        ClearGain = 6,
        Ui = 7,
        /// <summary>成功窗口上弹：贴 OutCubic 0.52s 的上行空气扫</summary>
        VictoryWhoosh = 8,
        /// <summary>窗口落稳：短促卡位，不是号角</summary>
        VictoryJoy = 9,
        /// <summary>通关毛玻璃闪烁：水晶闪一下</summary>
        FrostFlash = 10,
        /// <summary>方块炸成粒子：短促爆裂</summary>
        CubeBurst = 11,
        /// <summary>长按加速下落：起手 whoosh</summary>
        SoftDropWhoosh = 12,
        /// <summary>长按加速下落：循环风噪</summary>
        SoftDropLoop = 13,
        /// <summary>多排消除：震地隆鸣</summary>
        CollapseQuake = 14,
        /// <summary>多排消除后：悬空块崩落</summary>
        CollapseFall = 15,
        /// <summary>开局倒计时 3/2/1：咚</summary>
        CountdownTick = 16,
        /// <summary>开局倒计时 GO：丁</summary>
        CountdownGo = 17,
        /// <summary>水波伴随：可调音高的柔和鼓点（音阶用）</summary>
        WaterScaleDrum = 18,
        /// <summary>分数数字 hop 飞入：对齐回收金币数字 0.62s 上扫</summary>
        ScoreFlyWhoosh = 19,
        /// <summary>中心弹出 +N：金币叮</summary>
        ScoreFlyPlus = 20,
        /// <summary>中心数字滚动：上行计数叮</summary>
        ScoreFlyRoll = 21,
        /// <summary>滚动结束一击：收束亮音</summary>
        ScoreFlyPunch = 22,
        /// <summary>中心数字落入本局得分栏：InCubic 加速扫 + 终点卡位</summary>
        ScoreFlyDrop = 23,
        /// <summary>过关成就盖章：砸印 + 纸面啪</summary>
        AchievementStamp = 24,
        /// <summary>金币方块消除：一串金属叮</summary>
        CoinBurst = 25,
        /// <summary>范围爆炸蓄力：与方块放大缩小同拍的循环嗡鸣</summary>
        RangeBlastLoop = 26,
        /// <summary>方块合并吸合：静电磁铁嗡鸣 + 静电嘶声</summary>
        MagnetPull = 27,
        MagnetLoop = 28,
        MagnetSnap = 29,
        /// <summary>多方位消除：三轴扫开 + 脆裂</summary>
        OmniClear = 30,
        /// <summary>多方位消除：提示框铺开</summary>
        OmniClearPreview = 31,
        /// <summary>飞分数字落到 HUD：白档轻啪（+1）</summary>
        ScoreHudLand = 32,
        /// <summary>金币落到 HUD：脆金属叮，播放时按哆来咪音阶升降</summary>
        CoinHudLand = 33,
        /// <summary>第二章小节完成：短促电子确认，约 1 秒，不是通关号角</summary>
        SectionComplete = 34,
        /// <summary>飞币落到 HUD：对齐 gold-burst demo 的三角上滑叮</summary>
        CoinBurstDing = 35,
        /// <summary>房子补给弹窗：从小放大的空气扫 + 回弹卡位，约 0.3s</summary>
        HouseSupplyPop = 36,
        /// <summary>局内买到技能：升级装备般的上行喜悦，约 0.72s</summary>
        SkillUpgrade = 37,
        /// <summary>技能槽已满：短促拒绝，约 0.22s</summary>
        SkillDenied = 38,
        /// <summary>房子图标飞向中心：空气上扫，约 0.5s</summary>
        HouseSupplyFly = 39,
        /// <summary>房子落到中心：水晶闪光，眼前一亮</summary>
        HouseSupplySpark = 40,
        /// <summary>菜单选中：软确认轻音，约 0.08s</summary>
        UiClick = 41,
        /// <summary>飞分落地绿档：+2～4 玻璃轻点</summary>
        ScoreHudLandGreen = 42,
        /// <summary>飞分落地紫档：+5 起玻璃轻和弦</summary>
        ScoreHudLandPurple = 43,
        /// <summary>智能填充：闪烁循环，0.36s 对齐高亮 yoyo</summary>
        SmartFillPulse = 44,
        /// <summary>智能填充：选中锁定，短晶叮</summary>
        SmartFillArm = 45,
        /// <summary>智能填充：拆开飞出 whoosh</summary>
        SmartFillFly = 46,
        /// <summary>智能填充：落到格点卡位</summary>
        SmartFillLand = 47,
        /// <summary>回收三角飞向本局金币：约 1.2s 吸入上扫 + 加速旋叮</summary>
        RecycleCollectFly = 48,
        /// <summary>接到本局金币数字：金币吸入叮</summary>
        RecycleCollectHud = 49,
        /// <summary>带着数字飞向总余额：约 0.62s 上扫</summary>
        RecycleCollectCarry = 50,
        /// <summary>落入总余额：落袋 + 亮叮</summary>
        RecycleCollectBank = 51,
        /// <summary>回收入账后：约 3s 眼前一亮的成就短曲</summary>
        RecycleCollectShine = 52,
        /// <summary>飞分 hop 起飞：短促上滑，跟落地轻啪同族，不是回收上扫</summary>
        ScoreHudHop = 53,
        /// <summary>引导切弹窗：极短点击，避免被下一层蒙层截断</summary>
        UiClickTap = 54,
        /// <summary>引导弹窗：两音提示，高→低，像经典通知叮咚</summary>
        GuideChime = 55,
        /// <summary>引导飞入键位：两音提示，低→高</summary>
        GuideChimeRise = 56,
        /// <summary>解锁一排：明亮上行三音，和飞分叮/whoosh 错开频段</summary>
        RowUnlock = 57,
        /// <summary>第 8 关出墙加速：厚风一口，demo NO.4</summary>
        Level8AccelWhoosh = 58,
        /// <summary>扣分：demo NO.5 回声否，约 0.46s</summary>
        ScoreDeduct = 59,
        /// <summary>第二章小节升级：demo NO.3 爬升琶音，约 0.42s</summary>
        Chapter2Upgrade = 60,
        /// <summary>仓库不足警示：demo NO.8 轻提示，约 0.70s 循环</summary>
        Chapter2WarehouseLow = 61,
        /// <summary>第二章达过关分：popup-sfx demo NO.2 过关展开，约 0.46s</summary>
        Chapter2GoalClear = 62,
        /// <summary>升级弹窗出现：popup-sfx demo NO.3 赛博开窗，约 0.36s</summary>
        Chapter2UpgradePopup = 63,
        /// <summary>第二章征途失败：defeat-sfx demo NO.5 心跳停住，约 5s</summary>
        Chapter2Defeat = 64,
        /// <summary>同批消除 ≥40：右侧放大瞬间的短促大奖音，约 0.22s</summary>
        BigClearScore = 65,
        /// <summary>合并大于 10：飞到 Y=15 再晃，约 2s，空气加速扫 + 刹车晶闪 + 轻晃，不是落地</summary>
        MergeOver10FlyUp = 66,
        /// <summary>合并大于 10：弹窗关后飞回原位，约 0.5s 下行空气收，不是落地撞击</summary>
        MergeOver10FlyHome = 67,
        /// <summary>移动：10×10 外圈，demo NO.10 下滑一格</summary>
        MoveOuter = 68
    }

    const int SampleRate = 44100;

    public static AudioClip GenerateClip(Kind kind, string name = null)
    {
        float[] pcm = GeneratePcm(kind);
        string clipName = name ?? ("MitTech_" + kind);
        var clip = AudioClip.Create(clipName, pcm.Length, 1, SampleRate, false);
        clip.SetData(pcm, 0);
        return clip;
    }

    public static float[] GeneratePcm(Kind kind)
    {
        switch (kind)
        {
            case Kind.Land: return BuildLand();
            case Kind.Transform: return BuildTransform();
            case Kind.Move: return BuildMove();
            case Kind.Clear: return BuildClearPulse();
            case Kind.Wall: return BuildWall();
            case Kind.ClearChord: return BuildClearChord();
            case Kind.ClearGain: return BuildClearGain();
            case Kind.Ui: return BuildUi();
            case Kind.VictoryWhoosh: return BuildVictoryWhoosh();
            case Kind.VictoryJoy: return BuildVictoryJoy();
            case Kind.FrostFlash: return BuildFrostFlash();
            case Kind.CubeBurst: return BuildCubeBurst();
            case Kind.SoftDropWhoosh: return BuildSoftDropWhoosh();
            case Kind.SoftDropLoop: return BuildSoftDropLoop();
            case Kind.CollapseQuake: return BuildCollapseQuake();
            case Kind.CollapseFall: return BuildCollapseFall();
            case Kind.CountdownTick: return BuildCountdownTick();
            case Kind.CountdownGo: return BuildCountdownGo();
            case Kind.WaterScaleDrum: return BuildWaterScaleDrum();
            case Kind.ScoreFlyWhoosh: return BuildScoreFlyWhoosh();
            case Kind.ScoreFlyPlus: return BuildScoreFlyPlus();
            case Kind.ScoreFlyRoll: return BuildScoreFlyRoll();
            case Kind.ScoreFlyPunch: return BuildScoreFlyPunch();
            case Kind.ScoreFlyDrop: return BuildScoreFlyDrop();
            case Kind.AchievementStamp: return BuildAchievementStamp();
            case Kind.CoinBurst: return BuildCoinBurst();
            case Kind.RangeBlastLoop: return BuildRangeBlastLoop();
            case Kind.MagnetPull: return BuildMagnetPull();
            case Kind.MagnetLoop: return BuildMagnetLoop();
            case Kind.MagnetSnap: return BuildMagnetSnap();
            case Kind.OmniClear: return BuildOmniClear();
            case Kind.OmniClearPreview: return BuildOmniClearPreview();
            case Kind.ScoreHudLand: return BuildScoreHudLandWhite();
            case Kind.ScoreHudLandGreen: return BuildScoreHudLandGreen();
            case Kind.ScoreHudLandPurple: return BuildScoreHudLandPurple();
            case Kind.CoinHudLand: return BuildCoinHudLand();
            case Kind.SectionComplete: return BuildSectionComplete();
            case Kind.CoinBurstDing: return BuildCoinBurstDing();
            case Kind.HouseSupplyPop: return BuildHouseSupplyPop();
            case Kind.SkillUpgrade: return BuildSkillUpgrade();
            case Kind.SkillDenied: return BuildSkillDenied();
            case Kind.HouseSupplyFly: return BuildHouseSupplyFly();
            case Kind.HouseSupplySpark: return BuildHouseSupplySpark();
            case Kind.UiClick: return BuildUiClick();
            case Kind.UiClickTap: return BuildUiClickTap();
            case Kind.GuideChime: return BuildGuideChime(false);
            case Kind.GuideChimeRise: return BuildGuideChime(true);
            case Kind.RowUnlock: return BuildRowUnlock();
            case Kind.Level8AccelWhoosh: return BuildLevel8AccelWhoosh();
            case Kind.SmartFillPulse: return BuildSmartFillPulse();
            case Kind.SmartFillArm: return BuildSmartFillArm();
            case Kind.SmartFillFly: return BuildSmartFillFly();
            case Kind.SmartFillLand: return BuildSmartFillLand();
            case Kind.RecycleCollectFly: return BuildRecycleCollectFly();
            case Kind.RecycleCollectHud: return BuildRecycleCollectHud();
            case Kind.RecycleCollectCarry: return BuildRecycleCollectCarry();
            case Kind.RecycleCollectBank: return BuildRecycleCollectBank();
            case Kind.RecycleCollectShine: return BuildRecycleCollectShine();
            case Kind.ScoreHudHop: return BuildScoreHudHop();
            case Kind.ScoreDeduct: return BuildScoreDeduct();
            case Kind.Chapter2Upgrade: return BuildChapter2Upgrade();
            case Kind.Chapter2WarehouseLow: return BuildChapter2WarehouseLow();
            case Kind.Chapter2GoalClear: return BuildChapter2GoalClear();
            case Kind.Chapter2UpgradePopup: return BuildChapter2UpgradePopup();
            case Kind.Chapter2Defeat: return BuildChapter2Defeat();
            case Kind.BigClearScore: return BuildBigClearScore();
            case Kind.MergeOver10FlyUp: return BuildMergeOver10FlyUp();
            case Kind.MergeOver10FlyHome: return BuildMergeOver10FlyHome();
            case Kind.MoveOuter: return BuildMoveOuter();
            default: return BuildClearPulse();
        }
    }

    public static int GetSampleRate() => SampleRate;

    static float Sine(float phase01) => Mathf.Sin(phase01 * Mathf.PI * 2f);

    static float Tri(float phase01)
    {
        float p = phase01 - Mathf.Floor(phase01);
        return p < 0.5f ? p * 4f - 1f : 3f - p * 4f;
    }

    static float Noise(int i, int seed)
    {
        int n = (i * 1103515245 + seed * 12345) & 0x7fffffff;
        return (n / (float)0x7fffffff) * 2f - 1f;
    }

    static float[] Alloc(float seconds)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt(SampleRate * seconds));
        return new float[n];
    }

    static float EnvFade(int i, int len, bool fadeOut, float attackSec = 0.004f)
    {
        float attack = Mathf.Max(1, SampleRate * attackSec);
        float a = Mathf.Min(1f, i / attack);
        float r = fadeOut ? 1f - i / (float)Mathf.Max(1, len) : a * (1f - i / (float)Mathf.Max(1, len));
        return a * r;
    }

    static void WriteTone(float[] buf, int start, int len, float freq, float amp, bool fadeOut, bool triangle = false, float fmHz = 0f, float fmDepth = 0f)
    {
        for (int i = 0; i < len; i++)
        {
            int idx = start + i;
            if (idx < 0 || idx >= buf.Length) break;
            float t = i / (float)SampleRate;
            float env = EnvFade(i, len, fadeOut);
            float phase = freq * t;
            if (fmHz > 0.01f)
                phase += fmDepth * Sine(fmHz * t);
            float s = triangle ? Tri(phase) : Sine(phase);
            buf[idx] += s * amp * env;
        }
    }

    static void WriteSweepFast(float[] buf, int start, int len, float f0, float f1, float amp, bool triangle = false)
    {
        float phase = 0f;
        for (int i = 0; i < len; i++)
        {
            int idx = start + i;
            if (idx < 0 || idx >= buf.Length) break;
            float u = i / (float)Mathf.Max(1, len - 1);
            float env = EnvFade(i, len, true, 0.002f);
            float freq = Mathf.Lerp(f0, f1, u);
            phase += freq / SampleRate;
            float s = triangle ? Tri(phase) : Sine(phase);
            buf[idx] += s * amp * env;
        }
    }

    /// <summary>短促上扬正弦：尾部才抬一点音高，不当旋律。</summary>
    static void WriteChirp(float[] buf, int start, int len, float f0, float f1, float amp, float attackSec, float decay)
    {
        float phase = 0f;
        float attack = Mathf.Max(1f, SampleRate * attackSec);
        for (int i = 0; i < len; i++)
        {
            int idx = start + i;
            if (idx < 0 || idx >= buf.Length) break;
            float u = i / (float)Mathf.Max(1, len - 1);
            float t = i / (float)SampleRate;
            float env = Mathf.Min(1f, i / attack) * Mathf.Exp(-t * decay);
            float freq = Mathf.Lerp(f0, f1, u * u);
            phase += freq / SampleRate;
            buf[idx] += Sine(phase) * amp * env;
        }
    }

    static void WriteToneExp(float[] buf, int start, int len, float freq, float amp, float decay, bool triangle = false)
    {
        float attack = Mathf.Max(1f, SampleRate * 0.005f);
        for (int i = 0; i < len; i++)
        {
            int idx = start + i;
            if (idx < 0 || idx >= buf.Length) break;
            float t = i / (float)SampleRate;
            float env = Mathf.Min(1f, i / attack) * Mathf.Exp(-t * decay);
            float s = triangle ? Tri(freq * t) : Sine(freq * t);
            buf[idx] += s * amp * env;
        }
    }

    static void WriteChirpLin(float[] buf, int start, int len, float f0, float f1, float amp, float decay)
    {
        float phase = 0f;
        float attack = Mathf.Max(1f, SampleRate * 0.003f);
        for (int i = 0; i < len; i++)
        {
            int idx = start + i;
            if (idx < 0 || idx >= buf.Length) break;
            float u = i / (float)Mathf.Max(1, len - 1);
            float t = i / (float)SampleRate;
            float env = Mathf.Min(1f, i / attack) * Mathf.Exp(-t * decay);
            phase += Mathf.Lerp(f0, f1, u) / SampleRate;
            buf[idx] += Sine(phase) * amp * env;
        }
    }

    static void WriteAdsr(float[] buf, int start, int len, float freq, float amp, float attackSec, float releaseSec, bool triangle = false)
    {
        float a = Mathf.Max(1f, SampleRate * attackSec);
        float r = Mathf.Max(1f, SampleRate * releaseSec);
        for (int i = 0; i < len; i++)
        {
            int idx = start + i;
            if (idx < 0 || idx >= buf.Length) break;
            float g = 1f;
            if (i < a) g = i / a;
            int remain = len - i;
            if (remain < r) g *= remain / r;
            float s = triangle ? Tri(freq * i / (float)SampleRate) : Sine(freq * i / (float)SampleRate);
            buf[idx] += s * amp * g;
        }
    }

    static void WriteSweepAdsr(float[] buf, int start, int len, float f0, float f1, float amp, float attackSec, float releaseSec, bool triangle = false)
    {
        float phase = 0f;
        float a = Mathf.Max(1f, SampleRate * attackSec);
        float r = Mathf.Max(1f, SampleRate * releaseSec);
        int n = Mathf.Max(1, len);
        for (int i = 0; i < n; i++)
        {
            int idx = start + i;
            if (idx < 0 || idx >= buf.Length) break;
            float g = 1f;
            if (i < a) g = i / a;
            int remain = n - i;
            if (remain < r) g *= remain / r;
            phase += Mathf.Lerp(f0, f1, i / (float)Mathf.Max(1, n - 1)) / SampleRate;
            float s = triangle ? Tri(phase) : Sine(phase);
            buf[idx] += s * amp * g;
        }
    }

    static void WriteNoiseBurst(float[] buf, int start, int len, float amp, float attackSec, float releaseSec, int seed)
    {
        float a = Mathf.Max(1f, SampleRate * attackSec);
        float r = Mathf.Max(1f, SampleRate * releaseSec);
        for (int i = 0; i < len; i++)
        {
            int idx = start + i;
            if (idx < 0 || idx >= buf.Length) break;
            float g = 1f;
            if (i < a) g = i / a;
            int remain = len - i;
            if (remain < r) g *= remain / r;
            buf[idx] += Noise(i, seed) * amp * g;
        }
    }

    /// <summary>线性下滑持音：正弦+三角，给失落回声用，不像 chirp 那么尖。</summary>
    static void WriteHeld(float[] buf, int start, int len, float f0, float f1, float amp, float attackSec, float decay)
    {
        float phase = 0f;
        float attack = Mathf.Max(1f, SampleRate * attackSec);
        for (int i = 0; i < len; i++)
        {
            int idx = start + i;
            if (idx < 0 || idx >= buf.Length) break;
            float u = i / (float)Mathf.Max(1, len - 1);
            float t = i / (float)SampleRate;
            float env = Mathf.Min(1f, i / attack) * Mathf.Exp(-t * decay);
            float freq = Mathf.Lerp(f0, f1, u);
            phase += freq / SampleRate;
            buf[idx] += (Sine(phase) * 0.7f + Tri(phase) * 0.3f) * amp * env;
        }
    }

    static void HighpassSimple(float[] buf, float cutoffHz)
    {
        float rc = 1f / (2f * Mathf.PI * Mathf.Max(20f, cutoffHz));
        float dt = 1f / SampleRate;
        float a = rc / (rc + dt);
        float prevX = 0f;
        float prevY = 0f;
        for (int i = 0; i < buf.Length; i++)
        {
            float x = buf[i];
            float y = a * (prevY + x - prevX);
            prevX = x;
            prevY = y;
            buf[i] = y;
        }
    }

    static void SoftClip(float[] buf, float drive = 1f)
    {
        for (int i = 0; i < buf.Length; i++)
        {
            float x = (float)System.Math.Tanh(buf[i] * drive);
            buf[i] = Mathf.Clamp(x, -1f, 1f);
        }
    }

    static void NormalizePeak(float[] buf, float peak = 0.9f)
    {
        float m = 0.0001f;
        for (int i = 0; i < buf.Length; i++)
            m = Mathf.Max(m, Mathf.Abs(buf[i]));
        float g = peak / m;
        for (int i = 0; i < buf.Length; i++)
            buf[i] *= g;
    }

    /// <summary>落地：单次低频科技撞击（避免双层听成两声）</summary>
    static float[] BuildLand()
    {
        float[] buf = Alloc(0.09f);
        WriteTone(buf, 0, (int)(SampleRate * 0.045f), 125f, 0.62f, true, false, 55f, 0.55f);
        WriteTone(buf, 0, (int)(SampleRate * 0.028f), 95f, 0.28f, true, false, 70f, 0.4f);
        SoftClip(buf, 1.2f);
        NormalizePeak(buf, 0.84f);
        return buf;
    }

    /// <summary>变换：干净上行数字琶音扫频</summary>
    static float[] BuildTransform()
    {
        float[] buf = Alloc(0.2f);
        float[] freqs = { 330f, 392f, 494f, 587f, 740f };
        int step = (int)(SampleRate * 0.03f);
        for (int i = 0; i < freqs.Length; i++)
        {
            WriteTone(buf, i * step, step + (int)(SampleRate * 0.015f), freqs[i], 0.32f, true, false, 6f, 0.15f);
            WriteTone(buf, i * step, step, freqs[i] * 2f, 0.12f, true, true);
        }
        SoftClip(buf, 1.15f);
        NormalizePeak(buf, 0.86f);
        return buf;
    }

    /// <summary>10×10 内移动：demo NO.2 中频嘀。</summary>
    static float[] BuildMove()
    {
        float[] buf = Alloc(0.04f);
        WriteSweepFast(buf, 0, buf.Length, 660f, 620f, 0.55f);
        NormalizePeak(buf, 0.4f);
        return buf;
    }

    /// <summary>10×10 外移动：demo NO.10 下滑一格。</summary>
    static float[] BuildMoveOuter()
    {
        float[] buf = Alloc(0.048f);
        WriteSweepFast(buf, 0, buf.Length, 920f, 520f, 0.5f);
        NormalizePeak(buf, 0.4f);
        return buf;
    }

    /// <summary>撞墙：闷击 thrud，避免尖锐扫频/高频刺耳</summary>
    static float[] BuildWall()
    {
        float[] buf = Alloc(0.13f);
        // 低频主体撞击（略加重，保证能听见）
        WriteTone(buf, 0, (int)(SampleRate * 0.06f), 88f, 0.72f, true, false, 48f, 0.55f);
        WriteTone(buf, (int)(SampleRate * 0.006f), (int)(SampleRate * 0.045f), 160f, 0.32f, true, false, 40f, 0.35f);
        // 短促噪声尾
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            buf[i] += Noise(i, 91) * 0.07f * Mathf.Exp(-t * 36f);
        }
        SoftClip(buf, 1.15f);
        NormalizePeak(buf, 0.9f);
        return buf;
    }

    /// <summary>单层消除：科技单脉冲确认音</summary>
    static float[] BuildClearPulse()
    {
        float[] buf = Alloc(0.1f);
        WriteTone(buf, 0, (int)(SampleRate * 0.04f), 520f, 0.55f, true, false, 30f, 0.35f);
        WriteTone(buf, (int)(SampleRate * 0.018f), (int)(SampleRate * 0.05f), 780f, 0.28f, true, true);
        WriteSweepFast(buf, (int)(SampleRate * 0.03f), (int)(SampleRate * 0.05f), 1200f, 600f, 0.18f);
        SoftClip(buf, 1.2f);
        NormalizePeak(buf, 0.88f);
        return buf;
    }

    /// <summary>连击 3+：科技叠和弦（纯五/大三清晰）</summary>
    static float[] BuildClearChord()
    {
        float[] buf = Alloc(0.24f);
        float[] freqs = { 262f, 330f, 392f, 523f }; // C major-ish tech stack
        float[] amps = { 0.42f, 0.34f, 0.3f, 0.22f };
        int len = (int)(SampleRate * 0.18f);
        for (int i = 0; i < freqs.Length; i++)
        {
            int start = (int)(SampleRate * 0.01f * i);
            WriteTone(buf, start, len, freqs[i], amps[i], true, false, 4f + i, 0.12f);
            WriteTone(buf, start, (int)(SampleRate * 0.1f), freqs[i] * 2f, amps[i] * 0.2f, true, true);
        }
        SoftClip(buf, 1.2f);
        NormalizePeak(buf, 0.88f);
        return buf;
    }

    /// <summary>连击结尾：短促能量增益爆音</summary>
    static float[] BuildClearGain()
    {
        float[] buf = Alloc(0.13f);
        WriteSweepFast(buf, 0, (int)(SampleRate * 0.06f), 180f, 980f, 0.55f, false);
        WriteTone(buf, (int)(SampleRate * 0.02f), (int)(SampleRate * 0.07f), 440f, 0.45f, true, true, 55f, 0.6f);
        WriteTone(buf, (int)(SampleRate * 0.04f), (int)(SampleRate * 0.06f), 880f, 0.25f, true, false);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            float gain = t < 0.03f
                ? 1f + 1.6f * (t / 0.03f)
                : Mathf.Exp(-(t - 0.03f) * 26f) * 2.4f;
            buf[i] *= gain;
            buf[i] += Noise(i, 17) * 0.06f * Mathf.Exp(-t * 22f);
        }
        SoftClip(buf, 1.6f);
        NormalizePeak(buf, 0.92f);
        return buf;
    }

    /// <summary>菜单选中：偏暖软叮，贴 demo「软确认」。</summary>
    static float[] BuildUi()
    {
        float[] buf = Alloc(0.1f);
        WriteSoftTone(buf, 0.08f, 820f, 980f, 0.07f);
        WriteSoftTone(buf, 0.06f, 1470f, 1470f, 0.03f);
        NormalizePeak(buf, 0.58f);
        return buf;
    }

    /// <summary>菜单点击：圆一点的确认，贴 demo「软确认」。</summary>
    static float[] BuildUiClick()
    {
        float[] buf = Alloc(0.14f);
        WriteSoftTone(buf, 0.09f, 240f, 196f, 0.1f);
        WriteSoftTone(buf, 0.12f, 440f, 523f, 0.1f);
        WriteSoftTone(buf, 0.1f, 784f, 784f, 0.06f);
        NormalizePeak(buf, 0.76f);
        return buf;
    }

    /// <summary>极短确认：约 45ms，尾巴干脆，给马上切弹窗的按钮用。</summary>
    static float[] BuildUiClickTap()
    {
        float[] buf = Alloc(0.048f);
        WriteSoftTone(buf, 0.016f, 1960f, 1480f, 0.18f);
        WriteSoftTone(buf, 0.022f, 880f, 620f, 0.14f);
        int n = buf.Length;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            buf[i] += Noise(i, 21) * 0.2f * Mathf.Exp(-t * 110f);
        }
        NormalizePeak(buf, 0.74f);
        return buf;
    }

    /// <summary>两音木琴/玻璃叮：rise=false 高→低，rise=true 低→高。</summary>
    static float[] BuildGuideChime(bool rise)
    {
        const float hi = 1318.5f;
        const float lo = 1046.5f;
        float a = rise ? lo : hi;
        float b = rise ? hi : lo;
        float[] buf = Alloc(0.48f);
        WriteGuideMallet(buf, 0f, a, 0.78f);
        WriteGuideMallet(buf, 0.132f, b, 0.7f);
        NormalizePeak(buf, 0.82f);
        return buf;
    }

    static void WriteGuideMallet(float[] buf, float startSec, float freq, float amp)
    {
        int start = Mathf.RoundToInt(startSec * SampleRate);
        int len = Mathf.RoundToInt(0.3f * SampleRate);
        float attack = SampleRate * 0.0035f;
        float p1 = 0f, p2 = 0f, p3 = 0f;
        for (int i = 0; i < len; i++)
        {
            int idx = start + i;
            if (idx < 0 || idx >= buf.Length) break;
            float t = i / (float)SampleRate;
            float env = i < attack
                ? i / attack
                : Mathf.Exp(-t * 13.5f);
            p1 += freq / SampleRate;
            p2 += freq * 2.003f / SampleRate;
            p3 += freq * 4.02f / SampleRate;
            float s = Sine(p1) * 0.7f + Sine(p2) * 0.22f + Sine(p3) * 0.08f;
            if (t < 0.012f)
                s += Noise(i, 17) * 0.08f * (1f - t / 0.012f);
            buf[idx] += s * amp * env;
        }
    }

    /// <summary>
    /// 解锁一排：低音一记确认 + 三音上行木琴。音区比飞分叮低、比 whoosh 更乐音，叠在一起也能听出来。
    /// </summary>
    static float[] BuildRowUnlock()
    {
        float[] buf = Alloc(0.62f);
        int s = SampleRate;
        WriteTone(buf, 0, (int)(s * 0.09f), 98f, 0.42f, true, false, 18f, 0.28f);
        WriteTone(buf, 0, (int)(s * 0.07f), 196f, 0.18f, true, false, 10f, 0.16f);
        WriteGuideMallet(buf, 0.028f, 392f, 0.92f);
        WriteGuideMallet(buf, 0.118f, 523.25f, 1f);
        WriteGuideMallet(buf, 0.228f, 659.25f, 1.08f);
        WriteTone(buf, (int)(s * 0.24f), (int)(s * 0.28f), 783.99f, 0.22f, true, false, 7f, 0.1f);
        SoftClip(buf, 1.18f);
        NormalizePeak(buf, 0.96f);
        return buf;
    }

    static void WriteSoftTone(float[] buf, float dur, float f0, float f1, float amp)
    {
        int len = Mathf.Clamp((int)(SampleRate * dur), 1, buf.Length);
        float phase = 0f;
        float attack = Mathf.Max(1f, SampleRate * 0.006f);
        float fStart = Mathf.Max(40f, f0);
        float fEnd = Mathf.Max(40f, f1);
        for (int i = 0; i < len; i++)
        {
            float u = i / (float)Mathf.Max(1, len - 1);
            float env;
            if (i < attack)
                env = Mathf.Lerp(0.0001f, 1f, i / attack);
            else
                env = Mathf.Exp(Mathf.Log(0.0001f) * ((i - attack) / Mathf.Max(1f, len - attack)));
            float freq = fStart * Mathf.Pow(fEnd / fStart, u);
            phase += freq / SampleRate;
            buf[i] += Sine(phase) * amp * env;
        }
    }

    /// <summary>倒计时 3/2/1：短促「咚」——中低频钝击</summary>
    static float[] BuildCountdownTick()
    {
        float[] buf = Alloc(0.14f);
        // 闷击底
        WriteTone(buf, 0, (int)(SampleRate * 0.08f), 180f, 0.55f, true, false, 28f, 0.25f);
        WriteTone(buf, 0, (int)(SampleRate * 0.06f), 320f, 0.35f, true, false, 22f, 0.2f);
        // 短金属壳
        WriteTone(buf, (int)(SampleRate * 0.004f), (int)(SampleRate * 0.04f), 640f, 0.22f, true, true, 0f, 0f);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            buf[i] += Noise(i, 9) * 0.12f * Mathf.Exp(-t * 40f);
        }
        SoftClip(buf, 1.25f);
        NormalizePeak(buf, 0.9f);
        return buf;
    }

    /// <summary>倒计时 GO：清脆「丁」——偏高叮一声</summary>
    static float[] BuildCountdownGo()
    {
        float[] buf = Alloc(0.22f);
        WriteTone(buf, 0, (int)(SampleRate * 0.16f), 880f, 0.42f, true, false, 6f, 0.2f);
        WriteTone(buf, 0, (int)(SampleRate * 0.12f), 1320f, 0.28f, true, false, 8f, 0.15f);
        WriteTone(buf, (int)(SampleRate * 0.01f), (int)(SampleRate * 0.08f), 1760f, 0.18f, true, true);
        WriteTone(buf, 0, (int)(SampleRate * 0.05f), 440f, 0.2f, true, false, 20f, 0.3f);
        SoftClip(buf, 1.2f);
        NormalizePeak(buf, 0.92f);
        return buf;
    }

    /// <summary>水波音阶鼓：柔和定音调鼓（基准约 C3=130Hz，靠 pitch 走音阶）</summary>
    static float[] BuildWaterScaleDrum()
    {
        float[] buf = Alloc(0.28f);
        // 皮鼓膜：中低频体鸣
        WriteTone(buf, 0, (int)(SampleRate * 0.12f), 130.81f, 0.55f, true, false, 18f, 0.45f);
        WriteTone(buf, 0, (int)(SampleRate * 0.09f), 196.0f, 0.28f, true, false, 12f, 0.3f);
        // 泛音壳
        WriteTone(buf, (int)(SampleRate * 0.004f), (int)(SampleRate * 0.05f), 261.63f, 0.16f, true, true, 0f, 0f);
        // 敲击瞬态噪
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            buf[i] += Noise(i, 23) * 0.14f * Mathf.Exp(-t * 55f);
            buf[i] += Noise(i, 61) * 0.06f * Mathf.Exp(-t * 28f);
        }
        SoftClip(buf, 1.15f);
        NormalizePeak(buf, 0.86f);
        return buf;
    }

    /// <summary>窗口从下往上弹：能量贴 OutCubic（开头冲、末端收），0.52s。</summary>
    static float[] BuildVictoryWhoosh()
    {
        const float dur = 0.52f;
        float[] buf = Alloc(dur);
        float phase = 0f;
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            float u = Mathf.Clamp01(t / dur);
            float speed = (1f - u) * (1f - u);
            float env = speed * (0.22f + 0.78f * (1f - u * 0.35f));
            if (t < 0.012f)
                env *= t / 0.012f;

            float freq = Mathf.Lerp(280f, 760f, 1f - speed);
            phase += freq / SampleRate;
            buf[i] += Sine(phase) * 0.4f * env;
            buf[i] += Tri(phase * 1.35f) * 0.12f * env;
            buf[i] += Noise(i, 44) * Sine(160f * t) * 0.2f * env;
            buf[i] += Noise(i, 81) * 0.07f * env * speed;
        }
        WriteTone(buf, 0, (int)(SampleRate * 0.1f), 132f, 0.26f, true, false, 16f, 0.28f);
        SoftClip(buf, 1.16f);
        NormalizePeak(buf, 0.88f);
        return buf;
    }

    /// <summary>窗口卡进画面：短体感 + 轻 UI 扣，贴 0.22s 回落。</summary>
    static float[] BuildVictoryJoy()
    {
        float[] buf = Alloc(0.24f);
        WriteTone(buf, 0, (int)(SampleRate * 0.07f), 96f, 0.5f, true, false, 20f, 0.38f);
        WriteTone(buf, 0, (int)(SampleRate * 0.048f), 184f, 0.22f, true, false, 8f, 0.18f);
        WriteSweepFast(buf, 0, (int)(SampleRate * 0.055f), 380f, 140f, 0.2f, false);
        WriteTone(buf, (int)(SampleRate * 0.01f), (int)(SampleRate * 0.08f), 698.46f, 0.14f, true, true);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            buf[i] += Noise(i, 33) * 0.09f * Mathf.Exp(-t * 40f);
        }
        SoftClip(buf, 1.14f);
        NormalizePeak(buf, 0.86f);
        return buf;
    }

    /// <summary>
    /// 毛玻璃闪 v3：暗冷数字玻璃——低频脉冲 + 窄带下行扫，无尖“叮”。
    /// </summary>
    static float[] BuildFrostFlash()
    {
        float[] buf = Alloc(0.22f);

        // 暗基座（像能量罩启动）
        WriteTone(buf, 0, (int)(SampleRate * 0.12f), 190f, 0.35f, true, false, 12f, 0.35f);
        WriteTone(buf, 0, (int)(SampleRate * 0.16f), 285f, 0.18f, true, false, 5f, 0.2f);
        // 冷金属扫频：中频下行，故意避开 2k+ 卡通区
        WriteSweepFast(buf, (int)(SampleRate * 0.01f), (int)(SampleRate * 0.14f), 980f, 220f, 0.28f, false);
        WriteSweepFast(buf, (int)(SampleRate * 0.02f), (int)(SampleRate * 0.1f), 720f, 160f, 0.14f, false);
        // 极短数字门：方波感用三角代替，量很小
        WriteTone(buf, (int)(SampleRate * 0.015f), (int)(SampleRate * 0.035f), 540f, 0.1f, true, true, 0f, 0f);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            float env = Mathf.Exp(-t * 14f);
            // 滤波粉噪（× 低频正弦）= 玻璃雾，不是沙沙卡通噪
            buf[i] += Noise(i, 51) * Sine(240f * t) * 0.045f * env;
            buf[i] *= 1f + 0.06f * Sine(t * 6.5f);
        }

        SoftClip(buf, 1.08f);
        NormalizePeak(buf, 0.82f);
        return buf;
    }

    /// <summary>
    /// 方块爆粒子 v4：脆裂——短促瞬态 + 高频数字碎，少闷 thrud。
    /// </summary>
    static float[] BuildCubeBurst()
    {
        float[] buf = Alloc(0.11f);

        // 极短脆击（像晶体/数据碎开的第一下）
        WriteTone(buf, 0, (int)(SampleRate * 0.018f), 420f, 0.42f, true, false, 80f, 0.55f);
        WriteTone(buf, 0, (int)(SampleRate * 0.014f), 880f, 0.32f, true, true, 0f, 0f);
        // 高频脆响扫开（核心“脆”感）
        WriteSweepFast(buf, 0, (int)(SampleRate * 0.055f), 3200f, 700f, 0.4f, false);
        WriteSweepFast(buf, (int)(SampleRate * 0.004f), (int)(SampleRate * 0.04f), 2400f, 1100f, 0.22f, true);
        // 很轻的低频只点一下，不拖泥
        WriteTone(buf, 0, (int)(SampleRate * 0.025f), 110f, 0.18f, true, false, 0f, 0f);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            // 更快衰减 = 更脆
            float env = Mathf.Exp(-t * 55f);
            float crackEnv = Mathf.Exp(-t * 90f);
            // 高频窄带碎裂颗粒
            float band = Sine(1800f * t) * 0.5f + Sine(2600f * t) * 0.35f;
            buf[i] += Noise(i, 29) * band * 0.16f * crackEnv;
            // 细碎数字台阶
            float q = Mathf.Round(Noise(i / 3, 61) * 5f) / 5f;
            buf[i] += q * 0.055f * env;
        }

        SoftClip(buf, 1.25f);
        NormalizePeak(buf, 0.9f);
        return buf;
    }

    /// <summary>加速下落：短、暗、赛博下行（少尖锐高频）。</summary>
    static float[] BuildSoftDropWhoosh()
    {
        // ~90ms：冷金属下行扫 + 低频脉冲，刻意避开 2k+ 尖刺
        float[] buf = Alloc(0.09f);

        // 暗基座
        WriteTone(buf, 0, (int)(SampleRate * 0.05f), 140f, 0.28f, true, false, 18f, 0.35f);
        WriteTone(buf, 0, (int)(SampleRate * 0.04f), 210f, 0.14f, true, false, 8f, 0.2f);
        // 中频下行扫（赛博感，不刺耳）
        WriteSweepFast(buf, 0, (int)(SampleRate * 0.075f), 780f, 180f, 0.32f, false);
        WriteSweepFast(buf, (int)(SampleRate * 0.008f), (int)(SampleRate * 0.055f), 520f, 120f, 0.14f, false);
        // 很轻的数字门
        WriteTone(buf, (int)(SampleRate * 0.006f), (int)(SampleRate * 0.02f), 360f, 0.08f, true, true, 0f, 0f);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            float env = Mathf.Exp(-t * 18f);
            // 粉噪 × 低频正弦 = 雾感，不是沙沙刺音
            buf[i] += Noise(i, 47) * Sine(180f * t) * 0.04f * env;
        }

        SoftClip(buf, 1.08f);
        NormalizePeak(buf, 0.72f);
        return buf;
    }

    /// <summary>出墙加速：无缝循环的下行风噪，整数周波。</summary>
    static float[] BuildSoftDropLoop()
    {
        const float loopSec = 0.4f;
        float[] buf = Alloc(loopSec);
        int n = buf.Length;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float u = i / (float)n;
            float swell = 0.62f + 0.38f * (0.5f - 0.5f * Mathf.Cos(u * Mathf.PI * 2f));
            float rush = 0.5f - 0.5f * Mathf.Cos(u * Mathf.PI * 4f);
            buf[i] += Sine((32f / loopSec) * t) * 0.16f * swell;
            buf[i] += Sine((48f / loopSec) * t) * 0.10f * swell;
            buf[i] += Sine((72f / loopSec) * t) * 0.05f * rush;
            buf[i] += Noise(i, 47) * Sine((20f / loopSec) * t) * 0.10f * swell;
            buf[i] += Noise(i / 2, 31) * 0.045f * rush;
        }
        SoftClip(buf, 1.1f);
        NormalizePeak(buf, 0.64f);
        return buf;
    }

    /// <summary>第 8 关出墙：厚风呼——，对齐 demo NO.4，0.32s 不循环。</summary>
    static float[] BuildLevel8AccelWhoosh()
    {
        const float dur = 0.32f;
        const float atk = 0.03f;
        const float q = 0.7f;
        float[] buf = Alloc(dur);
        float brown = 0f;
        float lp = 0f;
        float bp = 0f;
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            float u = Mathf.Clamp01(t / dur);
            float env = Mathf.Min(1f, t / atk) * Mathf.Pow(1f - u, 1.05f);
            float w = WhiteLcg(i, 41);
            brown = (brown + w * 0.05f) * 0.986f;
            float hz = Mathf.Lerp(780f, 90f, u);
            float g = Mathf.Min(0.85f, (2f * Mathf.PI * hz) / SampleRate);
            bp += g * (brown - lp - q * bp);
            lp += g * bp;
            buf[i] = (lp * 1.2f + bp * 0.7f + brown * 0.45f) * env;
        }
        NormalizePeak(buf, 0.72f);
        return buf;
    }

    static float WhiteLcg(int i, int seed)
    {
        unchecked
        {
            uint n = (uint)(i + 1) * 1664525u + (uint)seed * 1013904223u;
            return n / 4294967295f * 2f - 1f;
        }
    }

    /// <summary>多排震地：低频隆鸣 + 冷金属颤，不尖。</summary>
    static float[] BuildCollapseQuake()
    {
        float[] buf = Alloc(0.32f);
        // 地脉低频
        WriteTone(buf, 0, (int)(SampleRate * 0.22f), 58f, 0.55f, true, false, 12f, 0.5f);
        WriteTone(buf, 0, (int)(SampleRate * 0.18f), 92f, 0.32f, true, false, 8f, 0.35f);
        // 两次闷击
        WriteTone(buf, 0, (int)(SampleRate * 0.06f), 130f, 0.4f, true, false, 40f, 0.45f);
        WriteTone(buf, (int)(SampleRate * 0.09f), (int)(SampleRate * 0.07f), 110f, 0.32f, true, false, 35f, 0.4f);
        // 冷中频颤
        WriteSweepFast(buf, (int)(SampleRate * 0.02f), (int)(SampleRate * 0.14f), 420f, 160f, 0.16f, false);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            float env = Mathf.Exp(-t * 6.5f);
            // 慢抖：像地面颤
            buf[i] *= 1f + 0.12f * Sine(t * 18f);
            buf[i] += Noise(i, 63) * Sine(70f * t) * 0.06f * env;
        }

        SoftClip(buf, 1.2f);
        NormalizePeak(buf, 0.9f);
        return buf;
    }

    /// <summary>悬空崩落：下行空气扫 + 落地闷击层。</summary>
    static float[] BuildCollapseFall()
    {
        float[] buf = Alloc(0.38f);
        WriteSweepFast(buf, 0, (int)(SampleRate * 0.28f), 720f, 90f, 0.38f, false);
        WriteSweepFast(buf, (int)(SampleRate * 0.04f), (int)(SampleRate * 0.22f), 480f, 70f, 0.18f, false);
        WriteTone(buf, 0, (int)(SampleRate * 0.12f), 160f, 0.22f, true, false, 20f, 0.3f);
        // 错落落地闷响
        WriteTone(buf, (int)(SampleRate * 0.16f), (int)(SampleRate * 0.08f), 100f, 0.38f, true, false, 30f, 0.4f);
        WriteTone(buf, (int)(SampleRate * 0.22f), (int)(SampleRate * 0.07f), 85f, 0.3f, true, false, 25f, 0.35f);
        WriteTone(buf, (int)(SampleRate * 0.28f), (int)(SampleRate * 0.08f), 70f, 0.34f, true, false, 20f, 0.4f);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            float env = Mathf.Exp(-t * 4.5f);
            buf[i] += Noise(i, 41) * 0.08f * env;
        }

        SoftClip(buf, 1.18f);
        NormalizePeak(buf, 0.88f);
        return buf;
    }

    /// <summary>分数 hop 飞入：贴回收金币数字 0.62s 上扫，更亮一点更好接落地。</summary>
    static float[] BuildScoreFlyWhoosh()
    {
        const float dur = 0.62f;
        float[] buf = Alloc(dur);
        int s = SampleRate;
        WriteSweepFast(buf, 0, (int)(s * 0.56f), 280f, 1980f, 0.42f, false);
        WriteSweepFast(buf, (int)(s * 0.03f), (int)(s * 0.46f), 440f, 2460f, 0.16f, true);
        WriteTone(buf, 0, (int)(s * 0.14f), 392f, 0.14f, true, false, 9f, 0.14f);
        WriteTone(buf, (int)(s * 0.2f), (int)(s * 0.24f), 784f, 0.12f, true, false, 5f, 0.1f);
        WriteTone(buf, (int)(s * 0.38f), (int)(s * 0.22f), 1568f, 0.11f, true, true);
        WriteChirp(buf, (int)(s * 0.44f), (int)(s * 0.16f), 988f, 1976f, 0.16f, 0.004f, 16f);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)s;
            float u = Mathf.Clamp01(t / dur);
            float air = Mathf.Sin(Mathf.PI * u) * (0.32f + 0.68f * u);
            buf[i] += Noise(i, 67) * Sine(240f * t) * 0.05f * air;
        }
        SoftClip(buf, 1.12f);
        NormalizePeak(buf, 0.88f);
        return buf;
    }

    /// <summary>+N 弹出：金币晶叮。</summary>
    static float[] BuildScoreFlyPlus()
    {
        float[] buf = Alloc(0.28f);
        WriteTone(buf, 0, (int)(SampleRate * 0.18f), 988f, 0.42f, true, false, 8f, 0.18f);
        WriteTone(buf, (int)(SampleRate * 0.006f), (int)(SampleRate * 0.14f), 1480f, 0.26f, true, false, 6f, 0.12f);
        WriteTone(buf, (int)(SampleRate * 0.01f), (int)(SampleRate * 0.1f), 1976f, 0.12f, true, true);
        WriteSweepFast(buf, 0, (int)(SampleRate * 0.07f), 720f, 1680f, 0.22f, false);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            buf[i] += Noise(i, 19) * 0.04f * Mathf.Exp(-t * 36f);
        }
        SoftClip(buf, 1.12f);
        NormalizePeak(buf, 0.88f);
        return buf;
    }

    /// <summary>数字滚动：一串上行计数叮，贴 0.85s。</summary>
    static float[] BuildScoreFlyRoll()
    {
        float[] buf = Alloc(0.88f);
        float[] freqs = { 523.25f, 587.33f, 659.25f, 698.46f, 783.99f, 880f, 987.77f, 1046.5f, 1174.7f };
        int step = (int)(SampleRate * 0.086f);
        for (int i = 0; i < freqs.Length; i++)
        {
            int start = i * step;
            float amp = 0.3f - i * 0.012f;
            WriteTone(buf, start, (int)(SampleRate * 0.11f), freqs[i], amp, true, false, 7f, 0.1f);
            WriteTone(buf, start, (int)(SampleRate * 0.05f), freqs[i] * 2f, amp * 0.28f, true, true);
        }
        WriteSweepFast(buf, 0, (int)(SampleRate * 0.82f), 360f, 1280f, 0.07f, false);
        SoftClip(buf, 1.08f);
        NormalizePeak(buf, 0.82f);
        return buf;
    }

    /// <summary>滚动收束：短亮和弦一击。</summary>
    static float[] BuildScoreFlyPunch()
    {
        float[] buf = Alloc(0.32f);
        WriteTone(buf, 0, (int)(SampleRate * 0.2f), 523.25f, 0.38f, true, false, 10f, 0.16f);
        WriteTone(buf, 0, (int)(SampleRate * 0.16f), 784f, 0.3f, true, false, 8f, 0.12f);
        WriteTone(buf, (int)(SampleRate * 0.008f), (int)(SampleRate * 0.12f), 1046.5f, 0.2f, true, true);
        WriteSweepFast(buf, 0, (int)(SampleRate * 0.1f), 520f, 1500f, 0.22f, false);
        SoftClip(buf, 1.18f);
        NormalizePeak(buf, 0.9f);
        return buf;
    }

    /// <summary>归位：0.5s InCubic 加速下行，落点卡在终点，不是提前砸地。</summary>
    static float[] BuildScoreFlyDrop()
    {
        const float fly = 0.5f;
        float[] buf = Alloc(0.64f);
        float phase = 0f;
        int flyLen = (int)(SampleRate * fly);
        for (int i = 0; i < flyLen && i < buf.Length; i++)
        {
            float u = i / (float)Mathf.Max(1, flyLen - 1);
            float speed = u * u;
            float env = speed * 0.95f;
            if (u < 0.08f)
                env *= u / 0.08f;

            float freq = Mathf.Lerp(980f, 170f, u * u * u);
            phase += freq / SampleRate;
            buf[i] += Sine(phase) * 0.4f * env;
            buf[i] += Noise(i, 47) * Sine(80f + 160f * u) * 0.08f * env;
        }

        int hit = flyLen;
        WriteTone(buf, hit, (int)(SampleRate * 0.075f), 156f, 0.44f, true, false, 22f, 0.3f);
        WriteTone(buf, hit, (int)(SampleRate * 0.05f), 312f, 0.18f, true, true);
        WriteTone(buf, hit + (int)(SampleRate * 0.004f), (int)(SampleRate * 0.065f), 830f, 0.13f, true, true);
        for (int i = hit; i < buf.Length; i++)
        {
            float t = (i - hit) / (float)SampleRate;
            buf[i] += Noise(i, 19) * 0.07f * Mathf.Exp(-t * 36f);
        }
        SoftClip(buf, 1.14f);
        NormalizePeak(buf, 0.88f);
        return buf;
    }

    /// <summary>成就盖章：短促下行砸印 + 纸面啪 + 金属印记。</summary>
    static float[] BuildAchievementStamp()
    {
        float[] buf = Alloc(0.22f);
        // 印下来的空气扫
        WriteSweepFast(buf, 0, (int)(SampleRate * 0.07f), 780f, 130f, 0.36f, false);
        WriteSweepFast(buf, (int)(SampleRate * 0.01f), (int)(SampleRate * 0.05f), 520f, 90f, 0.14f, true);
        // 纸面闷击
        int hit = (int)(SampleRate * 0.048f);
        WriteTone(buf, hit, (int)(SampleRate * 0.05f), 88f, 0.55f, true, false, 36f, 0.42f);
        WriteTone(buf, hit, (int)(SampleRate * 0.036f), 168f, 0.28f, true, false, 18f, 0.28f);
        // 橡胶啪 + 金属印记叮
        WriteTone(buf, hit + (int)(SampleRate * 0.004f), (int)(SampleRate * 0.08f), 659.25f, 0.22f, true, false, 8f, 0.12f);
        WriteTone(buf, hit + (int)(SampleRate * 0.006f), (int)(SampleRate * 0.055f), 987.77f, 0.12f, true, true);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            float slap = t < 0.048f ? 0f : Mathf.Exp(-(t - 0.048f) * 48f);
            buf[i] += Noise(i, 71) * Sine(210f * t) * 0.12f * slap;
            buf[i] += Noise(i, 29) * 0.05f * slap;
        }
        SoftClip(buf, 1.2f);
        NormalizePeak(buf, 0.9f);
        return buf;
    }

    static float[] BuildCoinBurst()
    {
        float[] buf = Alloc(0.48f);
        float[] freqs = { 1318.5f, 1568f, 1760f, 1975.5f, 2349.3f };
        float[] times = { 0f, 0.038f, 0.082f, 0.14f, 0.21f };
        for (int i = 0; i < freqs.Length; i++)
        {
            int start = (int)(SampleRate * times[i]);
            float amp = 0.4f - i * 0.04f;
            WriteTone(buf, start, (int)(SampleRate * 0.16f), freqs[i], amp, true, false, 11f, 0.18f);
            WriteTone(buf, start, (int)(SampleRate * 0.07f), freqs[i] * 2f, amp * 0.32f, true, true);
        }
        WriteSweepFast(buf, 0, (int)(SampleRate * 0.07f), 420f, 1860f, 0.2f, false);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            buf[i] += Noise(i, 41) * 0.035f * Mathf.Exp(-t * 28f);
        }
        SoftClip(buf, 1.12f);
        NormalizePeak(buf, 0.9f);
        return buf;
    }

    /// <summary>
    /// 得分：赛博街机「啪！叮！」。约 0.16s。
    /// 啪=极短高频拍击；叮=更亮、更快收的电子确认。不要金币、低频、混响。
    /// </summary>
    static float[] BuildScoreHudLand()
    {
        return BuildScoreHudLandWhite();
    }

    static void WriteScoreSnap(float[] buf, int seed, float noiseAmp, float hiHz, float hiAmp)
    {
        int snapN = (int)(SampleRate * 0.009f);
        int n = buf.Length;
        for (int i = 0; i < snapN && i < n; i++)
        {
            float t = i / (float)SampleRate;
            float snap = Mathf.Exp(-t * 560f);
            buf[i] += Noise(i, seed) * noiseAmp * snap;
            buf[i] += Sine(hiHz * t) * hiAmp * snap;
        }
    }

    static float[] FinishScoreHudBuf(float[] buf, float startFade, float fade, float peak)
    {
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            if (t > startFade)
                buf[i] *= Mathf.Clamp01(1f - (t - startFade) / fade);
        }
        SoftClip(buf, 1.08f);
        NormalizePeak(buf, peak);
        return buf;
    }

    /// <summary>第二章小节升级：demo NO.3 爬升琶音。C-E-G-C 往上走，垫一点低音。</summary>
    static float[] BuildChapter2Upgrade()
    {
        float[] buf = Alloc(0.42f);
        int s = SampleRate;
        WriteChirp(buf, 0, (int)(s * 0.14f), 523.25f, 523.25f, 0.34f, 0.004f, 10f);
        WriteChirp(buf, (int)(s * 0.09f), (int)(s * 0.16f), 659.25f, 659.25f, 0.32f, 0.004f, 10f);
        WriteChirp(buf, (int)(s * 0.18f), (int)(s * 0.2f), 783.99f, 783.99f, 0.34f, 0.004f, 9f);
        WriteChirp(buf, (int)(s * 0.26f), (int)(s * 0.16f), 1046.5f, 1046.5f, 0.22f, 0.004f, 12f);
        WriteChirp(buf, (int)(s * 0.02f), (int)(s * 0.1f), 130.8f, 130.8f, 0.14f, 0.004f, 14f);
        SoftClip(buf, 1.08f);
        NormalizePeak(buf, 0.88f);
        return buf;
    }

    /// <summary>仓库不足：demo NO.8 轻提示。两下闷音 + 低垫，0.70s，循环不刺耳。</summary>
    static float[] BuildChapter2WarehouseLow()
    {
        float[] buf = Alloc(0.7f);
        int s = SampleRate;
        WriteChirp(buf, 0, (int)(s * 0.16f), 392f, 392f, 0.28f, 0.004f, 10f);
        WriteChirp(buf, (int)(s * 0.12f), (int)(s * 0.22f), 329.63f, 329.63f, 0.24f, 0.004f, 8f);
        WriteChirp(buf, 0, (int)(s * 0.1f), 196f, 196f, 0.1f, 0.004f, 12f);
        SoftClip(buf, 1.02f);
        NormalizePeak(buf, 0.8f);
        return buf;
    }

    /// <summary>达过关分：popup-sfx demo NO.2 过关展开。三个音往上走。</summary>
    static float[] BuildChapter2GoalClear()
    {
        float[] buf = Alloc(0.46f);
        int s = SampleRate;
        WriteToneExp(buf, 0, (int)(s * 0.16f), 392f, 0.26f, 9f);
        WriteToneExp(buf, (int)(s * 0.08f), (int)(s * 0.18f), 523.25f, 0.3f, 9f);
        WriteToneExp(buf, (int)(s * 0.18f), (int)(s * 0.22f), 659.25f, 0.32f, 8f);
        WriteToneExp(buf, (int)(s * 0.28f), (int)(s * 0.16f), 1046.5f, 0.18f, 12f);
        WriteChirpLin(buf, 0, (int)(s * 0.14f), 140f, 480f, 0.16f, 10f);
        SoftClip(buf, 1.06f);
        NormalizePeak(buf, 0.87f);
        return buf;
    }

    /// <summary>升级弹窗出现：popup-sfx demo NO.3 赛博开窗。数字扫开 + 卡位。</summary>
    static float[] BuildChapter2UpgradePopup()
    {
        float[] buf = Alloc(0.36f);
        int s = SampleRate;
        WriteChirpLin(buf, 0, (int)(s * 0.14f), 420f, 2400f, 0.36f, 11f);
        WriteChirpLin(buf, (int)(s * 0.02f), (int)(s * 0.1f), 900f, 3200f, 0.12f, 16f);
        WriteToneExp(buf, (int)(s * 0.1f), (int)(s * 0.08f), 1760f, 0.22f, 22f, true);
        WriteToneExp(buf, (int)(s * 0.16f), (int)(s * 0.14f), 1318f, 0.2f, 14f);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)s;
            buf[i] += Noise(i, 17) * 0.045f * Mathf.Exp(-t * 14f) * Sine(80f * t);
        }
        SoftClip(buf, 1.1f);
        NormalizePeak(buf, 0.86f);
        return buf;
    }

    /// <summary>征途失败：defeat-sfx demo NO.5 心跳停住。四拍越来越慢，再轻轻一叮。</summary>
    static float[] BuildChapter2Defeat()
    {
        float[] buf = Alloc(5f);
        int s = SampleRate;
        WriteHeartBeat(buf, 0.00f, 82f, 0.52f, 7);
        WriteHeartBeat(buf, 0.78f, 76f, 0.46f, 8);
        WriteHeartBeat(buf, 1.72f, 68f, 0.40f, 9);
        WriteHeartBeat(buf, 2.90f, 58f, 0.28f, 10);
        WriteSweepAdsr(buf, 0, buf.Length, 55f, 40f, 0.12f, 0.2f, 1.8f);
        WriteAdsr(buf, (int)(s * 3.55f), (int)(s * 1.3f), 523.25f, 0.12f, 0.01f, 1.1f);
        WriteAdsr(buf, (int)(s * 3.72f), (int)(s * 1.1f), 392f, 0.07f, 0.02f, 0.9f, true);
        int fade = Mathf.Max(1, (int)(s * 0.08f));
        for (int i = 0; i < fade && i < buf.Length; i++)
            buf[buf.Length - 1 - i] *= i / (float)fade;
        SoftClip(buf, 1.08f);
        NormalizePeak(buf, 0.86f);
        return buf;
    }

    static void WriteHeartBeat(float[] buf, float startSec, float freq, float amp, int seed)
    {
        int s = SampleRate;
        int start = (int)(s * startSec);
        WriteAdsr(buf, start, (int)(s * 0.22f), freq, amp, 0.004f, 0.16f);
        WriteNoiseBurst(buf, start, (int)(s * 0.08f), 0.14f - (seed - 7) * 0.02f, 0.002f, 0.06f, seed);
    }

    /// <summary>扣分：demo NO.5 回声否。一声不行，空房间里再弱弱回一下。</summary>
    static float[] BuildScoreDeduct()
    {
        float[] buf = Alloc(0.46f);
        int s = SampleRate;
        WriteHeld(buf, 0, (int)(s * 0.16f), 277f, 262f, 0.55f, 0.008f, 10f);
        WriteHeld(buf, (int)(s * 0.02f), (int)(s * 0.14f), 138f, 131f, 0.16f, 0.01f, 11f);
        WriteHeld(buf, (int)(s * 0.2f), (int)(s * 0.24f), 208f, 174f, 0.32f, 0.012f, 6.5f);
        WriteHeld(buf, (int)(s * 0.22f), (int)(s * 0.22f), 104f, 87f, 0.12f, 0.014f, 7f);
        SoftClip(buf, 1.04f);
        NormalizePeak(buf, 0.78f);
        return buf;
    }

    /// <summary>
    /// 飞分起飞：跟落地轻啪同族的短促上滑（约 0.09s）。
    /// 不要用回收 Carry 那种 0.62s 上扫，否则会盖住消除/落地/回收。
    /// </summary>
    static float[] BuildScoreHudHop()
    {
        float[] buf = Alloc(0.09f);
        WriteScoreSnap(buf, 11, 0.16f, 7200f, 0.22f);
        int ding = (int)(SampleRate * 0.006f);
        WriteChirp(buf, ding, (int)(SampleRate * 0.055f), 1760f, 2794f, 0.52f, 0.0005f, 90f);
        WriteChirp(buf, ding, (int)(SampleRate * 0.022f), 3520f, 4186f, 0.12f, 0.0004f, 110f);
        return FinishScoreHudBuf(buf, 0.05f, 0.03f, 0.7f);
    }

    /// <summary>飞分白档：短薄偏高轻啪，对齐第一版。</summary>
    static float[] BuildScoreHudLandWhite()
    {
        float[] buf = Alloc(0.11f);
        WriteScoreSnap(buf, 11, 0.28f, 7200f, 0.42f);
        int ding = (int)(SampleRate * 0.01f);
        WriteChirp(buf, ding, (int)(SampleRate * 0.07f), 2794f, 2960f, 0.7f, 0.0007f, 72f);
        WriteChirp(buf, ding, (int)(SampleRate * 0.028f), 5588f, 5900f, 0.16f, 0.0005f, 90f);
        return FinishScoreHudBuf(buf, 0.07f, 0.04f, 0.78f);
    }

    /// <summary>飞分绿档：主音 + 大三度，比白档满。</summary>
    static float[] BuildScoreHudLandGreen()
    {
        float[] buf = Alloc(0.16f);
        WriteScoreSnap(buf, 23, 0.34f, 5400f, 0.38f);
        int ding = (int)(SampleRate * 0.014f);
        WriteChirp(buf, ding, (int)(SampleRate * 0.11f), 1760f, 1865f, 0.72f, 0.0009f, 38f);
        WriteChirp(buf, ding, (int)(SampleRate * 0.09f), 2217f, 2349f, 0.48f, 0.0008f, 44f);
        WriteChirp(buf, ding, (int)(SampleRate * 0.04f), 3520f, 3730f, 0.2f, 0.0006f, 62f);
        return FinishScoreHudBuf(buf, 0.11f, 0.05f, 0.88f);
    }

    /// <summary>飞分紫档：根音 + 五度 + 八度。</summary>
    static float[] BuildScoreHudLandPurple()
    {
        float[] buf = Alloc(0.22f);
        WriteScoreSnap(buf, 41, 0.4f, 4200f, 0.32f);
        int ding = (int)(SampleRate * 0.012f);
        WriteChirp(buf, ding, (int)(SampleRate * 0.16f), 1319f, 1397f, 0.7f, 0.001f, 26f);
        WriteChirp(buf, ding, (int)(SampleRate * 0.14f), 1976f, 2093f, 0.52f, 0.0009f, 30f);
        WriteChirp(buf, ding, (int)(SampleRate * 0.12f), 2637f, 2794f, 0.38f, 0.0008f, 34f);
        int bling = (int)(SampleRate * 0.028f);
        WriteChirp(buf, bling, (int)(SampleRate * 0.1f), 3951f, 4186f, 0.28f, 0.0007f, 40f);
        return FinishScoreHudBuf(buf, 0.16f, 0.06f, 0.92f);
    }

    /// <summary>
    /// 金币落地：demo 金闪叮。主音 + 延迟五度亮片，基准 哆 = C6。
    /// </summary>
    static float[] BuildCoinHudLand()
    {
        const float hz = 1046.5f;
        const float dur = 0.18f;
        float[] buf = Alloc(dur);
        int n = buf.Length;

        int clickN = (int)(SampleRate * 0.004f);
        for (int i = 0; i < clickN && i < n; i++)
        {
            float t = i / (float)SampleRate;
            float snap = Mathf.Exp(-t * 900f);
            buf[i] += (Noise(i, 21) * 0.38f + Sine(hz * 3.1f * t) * 0.4f) * snap;
        }

        AddCoinSparkle(buf, 0, hz, 0.58f, 18f, true);
        AddCoinSparkle(buf, 0, hz * 1.004f, 0.42f, 19f, false);
        AddCoinSparkle(buf, 0, hz * 2f, 0.14f, 32f, false);

        int bling = (int)(SampleRate * 0.024f);
        AddCoinSparkle(buf, bling, hz * 1.4983f, 0.46f, 28f, false);
        AddCoinSparkle(buf, bling, hz * 2f, 0.18f, 40f, false);
        AddCoinSparkle(buf, (int)(SampleRate * 0.046f), hz * 2.9966f, 0.1f, 55f, false);

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            if (t > 0.13f)
                buf[i] *= Mathf.Clamp01(1f - (t - 0.13f) / 0.05f);
        }

        SoftClip(buf, 1.12f);
        NormalizePeak(buf, 0.88f);
        return buf;
    }

    /// <summary>gold-burst.html：三角波 1046.5Hz，0.04s 滑到 1.5×，0.16s 指数衰减。</summary>
    static float[] BuildCoinBurstDing()
    {
        float[] buf = Alloc(0.18f);
        int n = buf.Length;
        float phase = 0f;
        const float hz0 = 1046.5f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float u = Mathf.Clamp01(t / 0.04f);
            float hz = hz0 * Mathf.Pow(1.5f, u);
            phase += hz / SampleRate;
            float env;
            if (t < 0.008f)
                env = 0.0001f * Mathf.Pow(1600f, t / 0.008f);
            else
                env = 0.16f * Mathf.Pow(0.0001f / 0.16f, (t - 0.008f) / 0.152f);
            buf[i] = Tri(phase) * env * 2.4f;
        }
        return buf;
    }

    static void AddCoinSparkle(float[] buf, int start, float freq, float amp, float decay, bool mixTri)
    {
        float phase = 0f;
        float fm = 0f;
        float attack = SampleRate * 0.001f;
        for (int i = 0; i < buf.Length - start; i++)
        {
            float t = i / (float)SampleRate;
            float env = Mathf.Min(1f, i / Mathf.Max(1f, attack)) * Mathf.Exp(-t * decay);
            phase += freq / SampleRate;
            fm += (freq * 3.2f) / SampleRate;
            float tone = mixTri ? Tri(phase) * 0.55f + Sine(phase) * 0.45f : Sine(phase);
            float spark = Sine(phase + 0.18f * Sine(fm)) * 0.22f;
            buf[start + i] += (tone + spark) * amp * env;
        }
    }

    /// <summary>范围爆炸下落蓄力：0.28s 无缝循环，中间最响（对齐放大变亮）。</summary>
    static float[] BuildRangeBlastLoop()
    {
        const float loopSec = 0.28f;
        float[] buf = Alloc(loopSec);
        int n = buf.Length;
        float f1 = 22f / loopSec;
        float f2 = 44f / loopSec;
        float f3 = 66f / loopSec;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float u = i / (float)n;
            float swell = 0.5f - 0.5f * Mathf.Cos(u * Mathf.PI * 2f);
            buf[i] += Sine(f1 * t) * (0.16f + 0.28f * swell);
            buf[i] += Sine(f2 * t) * (0.07f + 0.16f * swell);
            buf[i] += Sine(f3 * t) * 0.08f * swell;
            float peak = Mathf.Exp(-Mathf.Pow((u - 0.5f) * 16f, 2f));
            buf[i] += Sine((99f / loopSec) * t) * 0.14f * peak;
            buf[i] += Noise(i, 73) * Sine(f1 * t) * 0.035f * swell;
        }
        SoftClip(buf, 1.08f);
        NormalizePeak(buf, 0.68f);
        return buf;
    }

    /// <summary>电磁铁通电：50Hz 线圈嗡鸣 + 静电嘶声，约 0.42s 对齐吸合缓动。</summary>
    static float[] BuildMagnetPull()
    {
        float[] buf = Alloc(0.42f);
        int n = buf.Length;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float env;
            if (t < 0.03f)
                env = t / 0.03f;
            else if (t < 0.30f)
                env = 1f;
            else
                env = Mathf.Max(0f, 1f - (t - 0.30f) / 0.12f);

            buf[i] += Sine(50f * t) * 0.40f * env;
            buf[i] += Sine(100f * t) * 0.18f * env;
            buf[i] += Sine(150f * t) * 0.08f * env;
            buf[i] += Sine(60f * t) * 0.10f * env;
            buf[i] += Sine(240f * t) * 0.04f * env;

            float crackle = Noise(i / 36, 11) > 0.42f ? 1f : 0.12f;
            buf[i] += Noise(i, 53) * 0.08f * env * crackle;
            buf[i] += Noise(i, 91) * 0.035f * env;

            if (t < 0.022f)
                buf[i] += Noise(i, 3) * 0.28f * (1f - t / 0.022f);
        }
        SoftClip(buf, 1.12f);
        NormalizePeak(buf, 0.78f);
        return buf;
    }

    /// <summary>下落循环：0.4s 整数周波电磁铁嗡鸣 + 周期静电，可无缝 loop。</summary>
    static float[] BuildMagnetLoop()
    {
        const float loopSec = 0.4f;
        float[] buf = Alloc(loopSec);
        int n = buf.Length;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            buf[i] += Sine(50f * t) * 0.36f;
            buf[i] += Sine(100f * t) * 0.16f;
            buf[i] += Sine(150f * t) * 0.07f;
            buf[i] += Sine(60f * t) * 0.09f;
            int cycle = i % Mathf.Max(1, SampleRate / 50);
            float hiss = cycle < 48 ? 1f : 0.12f;
            buf[i] += Noise(i, 53) * 0.045f * hiss;
        }
        SoftClip(buf, 1.08f);
        NormalizePeak(buf, 0.7f);
        return buf;
    }

    /// <summary>单块被吸过来：500ms，包络对齐 InExpo（先几乎静、后半段加速冲入）。</summary>
    static float[] BuildMagnetSnap()
    {
        const float sec = 0.5f;
        float[] buf = Alloc(sec);
        int n = buf.Length;
        float phase = 0f;
        float phase2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float u = i / (float)Mathf.Max(1, n - 1);
            float expo = u <= 0f ? 0f : Mathf.Pow(2f, 10f * (u - 1f));
            float env = 0.06f + 0.94f * expo;
            if (u > 0.86f)
                env *= 1f - (u - 0.86f) / 0.14f;

            float freq = Mathf.Lerp(150f, 980f, expo);
            phase += freq / SampleRate;
            phase2 += (freq * 0.5f) / SampleRate;
            buf[i] += Sine(phase) * 0.46f * env;
            buf[i] += Sine(phase2) * 0.16f * env;
            buf[i] += Sine(phase * 2f) * 0.08f * env;
            buf[i] += Noise(i, 47) * Sine(freq * 0.35f * u) * 0.04f * env;
        }
        WriteTone(buf, (int)(SampleRate * 0.42f), (int)(SampleRate * 0.07f), 196f, 0.22f, true, false, 16f, 0.2f);
        SoftClip(buf, 1.08f);
        NormalizePeak(buf, 0.72f);
        return buf;
    }

    /// <summary>多方位消除：三轴先后扫开，再一声脆裂，区别于消行和范围爆炸。</summary>
    static float[] BuildOmniClear()
    {
        float[] buf = Alloc(0.42f);
        int s = SampleRate;
        WriteSweepFast(buf, 0, (int)(s * 0.11f), 280f, 1680f, 0.34f, false);
        WriteSweepFast(buf, (int)(s * 0.08f), (int)(s * 0.11f), 220f, 1420f, 0.28f, true);
        WriteSweepFast(buf, (int)(s * 0.16f), (int)(s * 0.12f), 360f, 2100f, 0.3f, false);
        WriteTone(buf, (int)(s * 0.22f), (int)(s * 0.09f), 1180f, 0.28f, true, false, 12f, 0.25f);
        WriteTone(buf, (int)(s * 0.24f), (int)(s * 0.07f), 1760f, 0.16f, true, true, 0f, 0f);
        WriteTone(buf, (int)(s * 0.02f), (int)(s * 0.05f), 90f, 0.22f, true, false, 0f, 0f);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)s;
            float crack = Mathf.Exp(-Mathf.Abs(t - 0.23f) * 42f);
            float band = Sine(2100f * t) * 0.45f + Sine(3100f * t) * 0.25f;
            buf[i] += Noise(i, 71) * band * 0.12f * crack;
        }

        SoftClip(buf, 1.12f);
        NormalizePeak(buf, 0.82f);
        return buf;
    }

    /// <summary>提示框铺开：短扫描 + 亮一下，盖住 500ms 亮框的前半段。</summary>
    static float[] BuildOmniClearPreview()
    {
        float[] buf = Alloc(0.28f);
        int s = SampleRate;
        WriteSweepFast(buf, 0, (int)(s * 0.16f), 420f, 1860f, 0.36f, false);
        WriteSweepFast(buf, (int)(s * 0.04f), (int)(s * 0.14f), 280f, 1320f, 0.22f, true);
        WriteTone(buf, (int)(s * 0.02f), (int)(s * 0.12f), 880f, 0.2f, true, false, 8f, 0.2f);
        WriteTone(buf, (int)(s * 0.1f), (int)(s * 0.1f), 1320f, 0.14f, true, true, 0f, 0f);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)s;
            float env = Mathf.Exp(-t * 9f);
            buf[i] += Noise(i, 83) * 0.06f * env;
        }
        SoftClip(buf, 1.08f);
        NormalizePeak(buf, 0.78f);
        return buf;
    }

    /// <summary>第二章小节完成：约 1.05s，电子确认「目标达成 → 继续」，不是胜利号角。</summary>
    static float[] BuildSectionComplete()
    {
        const float dur = 1.05f;
        float[] buf = Alloc(dur);
        int s = SampleRate;
        WriteSweepFast(buf, 0, (int)(s * 0.12f), 620f, 1480f, 0.38f, false);
        WriteTone(buf, (int)(s * 0.04f), (int)(s * 0.18f), 880f, 0.28f, true, false, 7f, 0.18f);
        WriteTone(buf, (int)(s * 0.14f), (int)(s * 0.22f), 1174f, 0.22f, true, false, 5f, 0.12f);
        WriteTone(buf, (int)(s * 0.22f), (int)(s * 0.38f), 523.25f, 0.2f, true, false, 4f, 0.1f);
        WriteTone(buf, (int)(s * 0.28f), (int)(s * 0.32f), 784f, 0.16f, true, true, 0f, 0f);
        WriteTone(buf, (int)(s * 0.48f), (int)(s * 0.28f), 1568f, 0.12f, true, false, 9f, 0.14f);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)s;
            float air = Mathf.Exp(-t * 3.2f) * (1f - Mathf.Clamp01((t - 0.7f) / 0.35f));
            buf[i] += Noise(i, 47) * 0.045f * air;
        }
        SoftClip(buf, 1.08f);
        NormalizePeak(buf, 0.82f);
        return buf;
    }

    /// <summary>房子补给弹窗：前半空气上扫贴放大，后半闷击 + 轻叮贴回弹。</summary>
    static float[] BuildHouseSupplyPop()
    {
        const float dur = 0.34f;
        float[] buf = Alloc(dur);
        int s = SampleRate;
        WriteSweepFast(buf, 0, (int)(s * 0.2f), 160f, 880f, 0.34f, false);
        WriteSweepFast(buf, (int)(s * 0.03f), (int)(s * 0.16f), 90f, 620f, 0.16f, true);
        WriteTone(buf, 0, (int)(s * 0.16f), 196f, 0.16f, true, false, 6f, 0.12f);
        WriteTone(buf, (int)(s * 0.06f), (int)(s * 0.12f), 392f, 0.1f, true, false, 5f, 0.1f);

        int hit = (int)(s * 0.2f);
        WriteTone(buf, hit, (int)(s * 0.07f), 98f, 0.46f, true, false, 20f, 0.3f);
        WriteTone(buf, hit, (int)(s * 0.05f), 220f, 0.2f, true, false, 12f, 0.18f);
        WriteTone(buf, hit + (int)(s * 0.004f), (int)(s * 0.08f), 659.25f, 0.18f, true, false, 7f, 0.12f);
        WriteTone(buf, hit + (int)(s * 0.008f), (int)(s * 0.055f), 987.77f, 0.1f, true, true);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)s;
            float air = Mathf.Exp(-t * 6.5f) * (1f - Mathf.Clamp01((t - 0.18f) / 0.16f));
            buf[i] += Noise(i, 53) * 0.05f * air;
            if (t >= 0.2f)
            {
                float slap = Mathf.Exp(-(t - 0.2f) * 48f);
                buf[i] += Noise(i, 19) * 0.07f * slap;
            }
        }
        SoftClip(buf, 1.12f);
        NormalizePeak(buf, 0.86f);
        return buf;
    }

    /// <summary>大批消除总分在右侧放大：低击 + 亮叮，贴 200ms 弹出。</summary>
    static float[] BuildBigClearScore()
    {
        const float dur = 0.22f;
        float[] buf = Alloc(dur);
        int s = SampleRate;
        WriteTone(buf, 0, (int)(s * 0.08f), 98f, 0.4f, true, false, 28f, 0.22f);
        WriteTone(buf, 0, (int)(s * 0.06f), 196f, 0.24f, true, false, 32f, 0.18f);
        WriteTone(buf, (int)(s * 0.012f), (int)(s * 0.09f), 784f, 0.34f, true, false, 18f, 0.12f);
        WriteTone(buf, (int)(s * 0.02f), (int)(s * 0.1f), 1175f, 0.24f, true, false, 16f, 0.1f);
        WriteTone(buf, (int)(s * 0.028f), (int)(s * 0.12f), 1568f, 0.16f, true, true, 14f, 0.08f);
        for (int i = 0; i < (int)(s * 0.03f) && i < buf.Length; i++)
        {
            float t = i / (float)s;
            buf[i] += Noise(i, 11) * 0.1f * Mathf.Exp(-t * 70f);
        }
        SoftClip(buf, 1.12f);
        NormalizePeak(buf, 0.9f);
        return buf;
    }

    /// <summary>局内买技能成功：C-E-G-C 上行亮音 + 闪光尾，像换上新装备。</summary>
    static float[] BuildSkillUpgrade()
    {
        const float dur = 0.72f;
        float[] buf = Alloc(dur);
        int s = SampleRate;
        WriteSweepFast(buf, 0, (int)(s * 0.16f), 320f, 1480f, 0.28f, false);
        WriteTone(buf, (int)(s * 0.02f), (int)(s * 0.18f), 523.25f, 0.34f, true, false, 5f, 0.12f);
        WriteTone(buf, (int)(s * 0.1f), (int)(s * 0.2f), 659.25f, 0.3f, true, false, 5f, 0.1f);
        WriteTone(buf, (int)(s * 0.18f), (int)(s * 0.22f), 783.99f, 0.28f, true, false, 4f, 0.1f);
        WriteTone(buf, (int)(s * 0.28f), (int)(s * 0.28f), 1046.5f, 0.32f, true, false, 6f, 0.12f);
        WriteTone(buf, (int)(s * 0.32f), (int)(s * 0.22f), 1568f, 0.14f, true, true);
        WriteTone(buf, (int)(s * 0.36f), (int)(s * 0.2f), 2093f, 0.08f, true, true);
        WriteTone(buf, (int)(s * 0.04f), (int)(s * 0.12f), 130.81f, 0.16f, true, false, 10f, 0.18f);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)s;
            float spark = Mathf.Exp(-t * 4.2f);
            buf[i] += Noise(i, 71) * 0.04f * spark;
            if (t >= 0.28f)
                buf[i] += Noise(i, 17) * 0.035f * Mathf.Exp(-(t - 0.28f) * 9f);
        }
        SoftClip(buf, 1.1f);
        NormalizePeak(buf, 0.88f);
        return buf;
    }

    /// <summary>技能槽满：低闷击 + 短拒绝叮，盖住 toast 弹出。</summary>
    static float[] BuildSkillDenied()
    {
        float[] buf = Alloc(0.24f);
        int s = SampleRate;
        WriteTone(buf, 0, (int)(s * 0.09f), 92f, 0.5f, true, false, 22f, 0.32f);
        WriteTone(buf, 0, (int)(s * 0.06f), 164f, 0.22f, true, false, 12f, 0.2f);
        WriteSweepFast(buf, (int)(s * 0.01f), (int)(s * 0.07f), 520f, 180f, 0.22f, false);
        WriteTone(buf, (int)(s * 0.04f), (int)(s * 0.08f), 311f, 0.16f, true, true);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)s;
            buf[i] += Noise(i, 41) * 0.08f * Mathf.Exp(-t * 36f);
        }
        SoftClip(buf, 1.16f);
        NormalizePeak(buf, 0.86f);
        return buf;
    }

    /// <summary>房子飞向中心：空气上扫越来越亮，贴 0.5s 飞行。</summary>
    static float[] BuildHouseSupplyFly()
    {
        const float dur = 0.52f;
        float[] buf = Alloc(dur);
        int s = SampleRate;
        WriteSweepFast(buf, 0, (int)(s * 0.5f), 150f, 1180f, 0.3f, false);
        WriteSweepFast(buf, (int)(s * 0.04f), (int)(s * 0.44f), 280f, 1760f, 0.16f, true);
        WriteTone(buf, 0, (int)(s * 0.18f), 196f, 0.14f, true, false, 8f, 0.14f);
        WriteTone(buf, (int)(s * 0.22f), (int)(s * 0.28f), 784f, 0.08f, true, false, 4f, 0.08f);
        WriteTone(buf, (int)(s * 0.34f), (int)(s * 0.18f), 1568f, 0.07f, true, true);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)s;
            float u = Mathf.Clamp01(t / dur);
            float air = Mathf.Sin(Mathf.PI * u) * (0.35f + 0.65f * u);
            buf[i] += Noise(i, 61) * Sine(210f * t) * 0.055f * air;
        }
        SoftClip(buf, 1.08f);
        NormalizePeak(buf, 0.84f);
        return buf;
    }

    /// <summary>落到中心：高频一闪 + 晶亮和弦，像眼前忽然亮起来。</summary>
    static float[] BuildHouseSupplySpark()
    {
        const float dur = 0.36f;
        float[] buf = Alloc(dur);
        int s = SampleRate;
        WriteSweepFast(buf, 0, (int)(s * 0.09f), 720f, 2480f, 0.42f, false);
        WriteSweepFast(buf, (int)(s * 0.004f), (int)(s * 0.07f), 480f, 1860f, 0.18f, true);
        WriteTone(buf, 0, (int)(s * 0.12f), 523.25f, 0.2f, true, false, 6f, 0.1f);
        WriteTone(buf, 0, (int)(s * 0.22f), 1318.51f, 0.34f, true, false, 7f, 0.12f);
        WriteTone(buf, (int)(s * 0.006f), (int)(s * 0.18f), 1975.53f, 0.22f, true, false, 5f, 0.1f);
        WriteTone(buf, (int)(s * 0.012f), (int)(s * 0.14f), 2637.02f, 0.12f, true, true);
        WriteTone(buf, (int)(s * 0.02f), (int)(s * 0.1f), 3135.96f, 0.06f, true, true);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)s;
            buf[i] += Noise(i, 23) * 0.05f * Mathf.Exp(-t * 28f);
            if (t < 0.08f)
                buf[i] += Noise(i, 11) * 0.04f * Mathf.Exp(-t * 70f);
        }
        SoftClip(buf, 1.12f);
        NormalizePeak(buf, 0.9f);
        return buf;
    }

    /// <summary>智能填充闪烁：0.36s 无缝循环，中间最亮对齐自发光 yoyo。</summary>
    static float[] BuildSmartFillPulse()
    {
        const float loopSec = 0.36f;
        float[] buf = Alloc(loopSec);
        int n = buf.Length;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float u = i / (float)n;
            float swell = 0.5f - 0.5f * Mathf.Cos(u * Mathf.PI * 2f);
            buf[i] += Sine(660f * t) * (0.08f + 0.18f * swell);
            buf[i] += Sine(990f * t) * (0.06f + 0.16f * swell);
            buf[i] += Sine(1320f * t) * 0.10f * swell;
            buf[i] += Sine(1980f * t) * 0.05f * swell;
            float spark = Mathf.Exp(-Mathf.Pow((u - 0.5f) * 14f, 2f));
            buf[i] += Sine(2640f * t) * 0.08f * spark;
            buf[i] += Noise(i, 67) * 0.025f * swell;
        }
        SoftClip(buf, 1.08f);
        NormalizePeak(buf, 0.62f);
        return buf;
    }

    /// <summary>选中锁定：短扫描 + 晶叮。</summary>
    static float[] BuildSmartFillArm()
    {
        float[] buf = Alloc(0.22f);
        int s = SampleRate;
        WriteSweepFast(buf, 0, (int)(s * 0.12f), 480f, 1480f, 0.32f, false);
        WriteTone(buf, (int)(s * 0.04f), (int)(s * 0.14f), 880f, 0.22f, true, false, 8f, 0.16f);
        WriteTone(buf, (int)(s * 0.07f), (int)(s * 0.12f), 1320f, 0.18f, true, false, 6f, 0.12f);
        WriteTone(buf, (int)(s * 0.09f), (int)(s * 0.08f), 1980f, 0.1f, true, true, 0f, 0f);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)s;
            buf[i] += Noise(i, 41) * 0.04f * Mathf.Exp(-t * 22f);
        }
        SoftClip(buf, 1.08f);
        NormalizePeak(buf, 0.8f);
        return buf;
    }

    /// <summary>拆开飞出：空气上扫，约 0.36s 贴飞行动画前半。</summary>
    static float[] BuildSmartFillFly()
    {
        float[] buf = Alloc(0.36f);
        int s = SampleRate;
        WriteSweepFast(buf, 0, (int)(s * 0.28f), 180f, 1680f, 0.42f, false);
        WriteSweepFast(buf, (int)(s * 0.02f), (int)(s * 0.22f), 320f, 2100f, 0.18f, true);
        WriteTone(buf, 0, (int)(s * 0.12f), 220f, 0.16f, true, false, 18f, 0.22f);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)s;
            float u = t / 0.36f;
            float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u)) * (1f - u * 0.2f);
            buf[i] += Noise(i, 59) * Sine(260f * t) * 0.06f * env;
        }
        SoftClip(buf, 1.1f);
        NormalizePeak(buf, 0.84f);
        return buf;
    }

    /// <summary>落到格点：轻啪 + 亮叮。</summary>
    static float[] BuildSmartFillLand()
    {
        float[] buf = Alloc(0.16f);
        int s = SampleRate;
        WriteTone(buf, 0, (int)(s * 0.05f), 140f, 0.28f, true, false, 22f, 0.28f);
        WriteTone(buf, (int)(s * 0.008f), (int)(s * 0.1f), 1760f, 0.26f, true, false, 10f, 0.18f);
        WriteTone(buf, (int)(s * 0.012f), (int)(s * 0.08f), 2349f, 0.12f, true, true, 0f, 0f);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)s;
            buf[i] += Noise(i, 17) * 0.05f * Mathf.Exp(-t * 48f);
        }
        SoftClip(buf, 1.08f);
        NormalizePeak(buf, 0.82f);
        return buf;
    }

    /// <summary>回收三角飞 1.22s：吸入感上扫，旋叮越来越密。</summary>
    static float[] BuildRecycleCollectFly()
    {
        const float dur = 1.22f;
        float[] buf = Alloc(dur);
        int s = SampleRate;
        int n = buf.Length;
        float phase = 0f;
        float phase2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float u = i / (float)Mathf.Max(1, n - 1);
            float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.05f));
            env *= 0.38f + 0.62f * u;
            if (u < 0.06f)
                env *= u / 0.06f;
            if (u > 0.86f)
                env *= 1f - (u - 0.86f) / 0.14f;

            float freq = Mathf.Lerp(140f, 1320f, u * u);
            phase += freq / SampleRate;
            phase2 += (freq * 1.48f) / SampleRate;
            buf[i] += Sine(phase) * 0.32f * env;
            buf[i] += Tri(phase2) * 0.11f * env;
            buf[i] += Noise(i, 41) * Sine(160f + 620f * u) * 0.048f * env;
        }

        WriteChirp(buf, 0, (int)(s * 0.18f), 320f, 980f, 0.2f, 0.008f, 14f);
        WriteSweepFast(buf, (int)(s * 0.34f), (int)(s * 0.12f), 540f, 1540f, 0.2f, true);
        WriteTone(buf, (int)(s * 0.34f), (int)(s * 0.1f), 880f, 0.14f, true, false, 8f, 0.12f);
        WriteSweepFast(buf, (int)(s * 0.72f), (int)(s * 0.14f), 720f, 1960f, 0.24f, true);
        WriteTone(buf, (int)(s * 0.72f), (int)(s * 0.12f), 1174.7f, 0.16f, true, false, 6f, 0.1f);
        WriteChirp(buf, (int)(s * 0.98f), (int)(s * 0.16f), 900f, 1880f, 0.18f, 0.004f, 18f);

        SoftClip(buf, 1.08f);
        NormalizePeak(buf, 0.82f);
        return buf;
    }

    /// <summary>接到本局金币：吸入后的金币叮。</summary>
    static float[] BuildRecycleCollectHud()
    {
        float[] buf = Alloc(0.3f);
        int s = SampleRate;
        WriteTone(buf, 0, (int)(s * 0.07f), 180f, 0.22f, true, false, 16f, 0.2f);
        WriteSweepFast(buf, 0, (int)(s * 0.07f), 420f, 1560f, 0.22f, false);
        WriteTone(buf, (int)(s * 0.008f), (int)(s * 0.2f), 1174.7f, 0.34f, true, false, 7f, 0.14f);
        WriteTone(buf, (int)(s * 0.014f), (int)(s * 0.16f), 1760f, 0.2f, true, false, 5f, 0.1f);
        WriteTone(buf, (int)(s * 0.02f), (int)(s * 0.11f), 2349f, 0.1f, true, true);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)s;
            buf[i] += Noise(i, 29) * 0.038f * Mathf.Exp(-t * 30f);
        }
        SoftClip(buf, 1.12f);
        NormalizePeak(buf, 0.9f);
        return buf;
    }

    /// <summary>带着数字飞向总余额：0.62s 上扫。</summary>
    static float[] BuildRecycleCollectCarry()
    {
        const float dur = 0.62f;
        float[] buf = Alloc(dur);
        int s = SampleRate;
        WriteSweepFast(buf, 0, (int)(s * 0.56f), 260f, 1860f, 0.38f, false);
        WriteSweepFast(buf, (int)(s * 0.03f), (int)(s * 0.46f), 400f, 2280f, 0.14f, true);
        WriteTone(buf, 0, (int)(s * 0.14f), 349.23f, 0.12f, true, false, 9f, 0.14f);
        WriteTone(buf, (int)(s * 0.22f), (int)(s * 0.24f), 698.46f, 0.1f, true, false, 5f, 0.1f);
        WriteTone(buf, (int)(s * 0.4f), (int)(s * 0.2f), 1396.91f, 0.09f, true, true);
        WriteChirp(buf, (int)(s * 0.46f), (int)(s * 0.14f), 880f, 1760f, 0.12f, 0.004f, 16f);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)s;
            float u = Mathf.Clamp01(t / dur);
            float air = Mathf.Sin(Mathf.PI * u) * (0.35f + 0.65f * u);
            buf[i] += Noise(i, 67) * Sine(220f * t) * 0.046f * air;
        }
        SoftClip(buf, 1.1f);
        NormalizePeak(buf, 0.84f);
        return buf;
    }

    /// <summary>落入总余额：落袋厚声 + 金币亮叮。</summary>
    static float[] BuildRecycleCollectBank()
    {
        float[] buf = Alloc(0.42f);
        int s = SampleRate;
        WriteTone(buf, 0, (int)(s * 0.09f), 148f, 0.3f, true, false, 20f, 0.26f);
        WriteTone(buf, 0, (int)(s * 0.06f), 92f, 0.16f, true, false, 12f, 0.18f);
        WriteSweepFast(buf, 0, (int)(s * 0.08f), 380f, 1480f, 0.18f, false);
        WriteTone(buf, (int)(s * 0.012f), (int)(s * 0.24f), 783.99f, 0.3f, true, false, 7f, 0.12f);
        WriteTone(buf, (int)(s * 0.02f), (int)(s * 0.2f), 1174.7f, 0.24f, true, false, 6f, 0.1f);
        WriteTone(buf, (int)(s * 0.03f), (int)(s * 0.16f), 1567.98f, 0.14f, true, false, 4f, 0.08f);
        WriteTone(buf, (int)(s * 0.08f), (int)(s * 0.14f), 1975.53f, 0.08f, true, true);
        WriteTone(buf, (int)(s * 0.11f), (int)(s * 0.18f), 987.77f, 0.12f, true, false, 5f, 0.08f);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)s;
            buf[i] += Noise(i, 13) * 0.04f * Mathf.Exp(-t * 34f);
        }
        SoftClip(buf, 1.14f);
        NormalizePeak(buf, 0.92f);
        return buf;
    }

    /// <summary>回收入账后约 3s：闪光上扬 → 大调和弦亮起 → 高音余晖，眼前一亮的成就感。</summary>
    static float[] BuildRecycleCollectShine()
    {
        const float dur = 3.05f;
        float[] buf = Alloc(dur);
        int s = SampleRate;

        WriteSweepFast(buf, 0, (int)(s * 0.42f), 240f, 2480f, 0.36f, false);
        WriteSweepFast(buf, (int)(s * 0.05f), (int)(s * 0.32f), 520f, 3120f, 0.14f, true);
        WriteChirp(buf, (int)(s * 0.08f), (int)(s * 0.18f), 1760f, 2794f, 0.16f, 0.004f, 10f);

        WriteTone(buf, (int)(s * 0.14f), (int)(s * 2.1f), 130.81f, 0.12f, true, false, 3f, 0.08f);
        WriteTone(buf, (int)(s * 0.16f), (int)(s * 2.0f), 196f, 0.07f, true, false, 2f, 0.06f);

        WriteTone(buf, (int)(s * 0.18f), (int)(s * 0.55f), 523.25f, 0.24f, true, false, 4f, 0.1f);
        WriteTone(buf, (int)(s * 0.36f), (int)(s * 0.58f), 659.25f, 0.22f, true, false, 4f, 0.1f);
        WriteTone(buf, (int)(s * 0.54f), (int)(s * 0.62f), 783.99f, 0.22f, true, false, 3f, 0.08f);
        WriteTone(buf, (int)(s * 0.74f), (int)(s * 0.85f), 1046.5f, 0.28f, true, false, 5f, 0.1f);
        WriteTone(buf, (int)(s * 0.82f), (int)(s * 0.55f), 1318.5f, 0.12f, true, true);
        WriteTone(buf, (int)(s * 0.9f), (int)(s * 0.4f), 1568f, 0.07f, true, true);

        WriteTone(buf, (int)(s * 1.08f), (int)(s * 0.48f), 739.99f, 0.09f, true, false, 3f, 0.06f);
        WriteChirp(buf, (int)(s * 1.12f), (int)(s * 0.22f), 1568f, 2217f, 0.12f, 0.004f, 12f);

        WriteTone(buf, (int)(s * 1.42f), (int)(s * 0.7f), 783.99f, 0.14f, true, false, 3f, 0.08f);
        WriteTone(buf, (int)(s * 1.58f), (int)(s * 0.85f), 659.25f, 0.12f, true, false, 3f, 0.08f);
        WriteTone(buf, (int)(s * 1.72f), (int)(s * 1.12f), 1046.5f, 0.2f, true, false, 4f, 0.1f);
        WriteTone(buf, (int)(s * 1.78f), (int)(s * 1.05f), 523.25f, 0.1f, true, false, 2f, 0.06f);
        WriteTone(buf, (int)(s * 1.88f), (int)(s * 0.7f), 1318.5f, 0.08f, true, true);

        WriteChirp(buf, (int)(s * 0.62f), (int)(s * 0.14f), 1976f, 2637f, 0.1f, 0.003f, 14f);
        WriteChirp(buf, (int)(s * 1.28f), (int)(s * 0.16f), 1568f, 2093f, 0.1f, 0.003f, 12f);
        WriteChirp(buf, (int)(s * 1.92f), (int)(s * 0.2f), 1318f, 1976f, 0.09f, 0.004f, 10f);
        WriteChirp(buf, (int)(s * 2.28f), (int)(s * 0.22f), 1046f, 1568f, 0.08f, 0.005f, 9f);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)s;
            float u = Mathf.Clamp01(t / dur);
            float bloom = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.08f));
            bloom *= 0.45f + 0.55f * Mathf.Clamp01(u * 1.6f);
            if (t < 0.08f)
                bloom *= t / 0.08f;
            if (t > 2.28f)
                bloom *= Mathf.Clamp01(1f - (t - 2.28f) / 0.77f);
            buf[i] += Noise(i, 73) * Sine(420f + 980f * u) * 0.028f * bloom;
            buf[i] += Sine((1046.5f * 2f) * t) * 0.018f * bloom * bloom;
        }

        SoftClip(buf, 1.1f);
        NormalizePeak(buf, 0.86f);
        return buf;
    }

    /// <summary>飞升 1s 加速扫 + 刹车亮一下，再 1s 轻晃辉光；不要低频落地砸。</summary>
    static float[] BuildMergeOver10FlyUp()
    {
        const float dur = 2f;
        float[] buf = Alloc(dur);
        int s = SampleRate;
        int n = buf.Length;
        float phase = 0f;
        float wobble = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)s;
            float env;
            float freq;
            if (t < 1f)
            {
                float u = Mathf.Clamp01(t);
                float accel = u * u;
                env = Mathf.Lerp(0.12f, 1f, accel);
                if (t < 0.03f)
                    env *= t / 0.03f;
                if (t > 0.72f)
                {
                    float b = (t - 0.72f) / 0.28f;
                    env *= 1f - 0.35f * b;
                    env += 0.22f * Mathf.Sin(b * Mathf.PI);
                }
                freq = Mathf.Lerp(190f, 1480f, accel);
                if (t > 0.72f)
                    freq = Mathf.Lerp(1480f, 920f, (t - 0.72f) / 0.28f);
            }
            else
            {
                float u = Mathf.Clamp01((t - 1f) / 1f);
                env = 0.42f * (1f - 0.55f * u) * (0.55f + 0.45f * Sine(6.5f * (t - 1f)));
                freq = 620f + 90f * Sine(8.2f * (t - 1f));
            }
            phase += freq / SampleRate;
            buf[i] += Sine(phase) * 0.38f * env;
            buf[i] += Tri(phase * 1.5f) * 0.1f * env;
            buf[i] += Noise(i, 71) * Sine(240f + freq * 0.35f) * 0.06f * env;
        }

        WriteSweepFast(buf, 0, (int)(s * 0.72f), 160f, 1320f, 0.22f, false);
        WriteSweepFast(buf, (int)(s * 0.08f), (int)(s * 0.64f), 280f, 1880f, 0.1f, true);
        WriteChirp(buf, (int)(s * 0.74f), (int)(s * 0.2f), 980f, 1860f, 0.18f, 0.004f, 8f);
        WriteTone(buf, (int)(s * 0.78f), (int)(s * 0.16f), 1318f, 0.12f, true, true, 7f, 0.1f);

        for (int i = (int)(s * 1f); i < n; i++)
        {
            float t = i / (float)s - 1f;
            float env = Mathf.Exp(-t * 1.15f) * (0.5f + 0.5f * Sine(7f * t));
            wobble += (740f + 110f * Sine(9f * t)) / s;
            buf[i] += Sine(wobble) * 0.16f * env;
            buf[i] += Sine(wobble * 2.02f) * 0.07f * env;
        }

        SoftClip(buf, 1.08f);
        NormalizePeak(buf, 0.86f);
        return buf;
    }

    /// <summary>弹窗关掉飞回：下行空气收束，末端轻挂，绝不用落地低频砸。</summary>
    static float[] BuildMergeOver10FlyHome()
    {
        const float dur = 0.5f;
        float[] buf = Alloc(dur);
        int s = SampleRate;
        float phase = 0f;
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)s;
            float u = Mathf.Clamp01(t / dur);
            float accel = u * u * u;
            float env = 0.2f + 0.8f * accel;
            if (t < 0.02f)
                env *= t / 0.02f;
            env *= 1f - 0.55f * u;
            float freq = Mathf.Lerp(1240f, 360f, accel);
            phase += freq / SampleRate;
            buf[i] += Sine(phase) * 0.34f * env;
            buf[i] += Tri(phase * 1.28f) * 0.1f * env;
            buf[i] += Noise(i, 83) * Sine(190f + 420f * (1f - accel)) * 0.055f * env;
        }
        WriteSweepFast(buf, 0, (int)(s * 0.42f), 1180f, 340f, 0.2f, false);
        WriteSweepFast(buf, (int)(s * 0.04f), (int)(s * 0.36f), 1680f, 520f, 0.08f, true);
        WriteTone(buf, (int)(s * 0.34f), (int)(s * 0.12f), 784f, 0.08f, true, true, 4f, 0.08f);
        SoftClip(buf, 1.08f);
        NormalizePeak(buf, 0.84f);
        return buf;
    }
}
